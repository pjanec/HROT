namespace Fdp.Core
{
    /// <summary>
    /// Central catalog of globally unique ECS component IDs, allocated in named blocks.
    ///
    /// <para>
    /// Each ID constant is used in conjunction with <see cref="ComponentIdAttribute"/> on
    /// the corresponding component struct, guaranteeing deterministic and collision-free ID
    /// assignment regardless of assembly load order.  This is a prerequisite for merging
    /// SimHost, IG, and ExCon into a single Runner process (Phase R0).
    /// </para>
    ///
    /// <para><b>ID block allocation</b></para>
    /// <list type="table">
    ///   <item><term>0â€“19</term>  <description>Fdp.Core core components</description></item>
    ///   <item><term>20â€“49</term> <description>FDP toolkit expansion: Behavior, Physics, Combat, CarKinem, Geographic</description></item>
    ///   <item><term>50â€“79</term> <description>FDP.Toolkit.Replication components</description></item>
    ///   <item><term>80â€“109</term><description>FDP.Toolkit.Vis2D components</description></item>
    ///   <item><term>110â€“139</term><description>IG components</description></item>
    ///   <item><term>140â€“159</term><description>ModuleHost network components (Cyclone)</description></item>
    ///   <item><term>160â€“199</term><description>Application-level descriptor components</description></item>
    ///   <item><term>200â€“255</term><description>Reserved â€” examples and future use</description></item>    ///   <item><term>256â€"299</term><description>Squad coordination components</description></item>    /// </list>
    ///
    /// <para><b>⭐ R-2056 (2026-10-19) — NEW ids come from the LANE's block</b> (existing ids are never renumbered):
    /// behaviors 418–433 · backend 434–449 · traffic 450–459 (reserved) · ui 460–475 · coordinator / a new lane 476–495 ·
    /// 496–511 held back (the 512-bit mask). 📄 docs/blueprints/batches/NOTE_Backend_To_All_Lanes_Component_Id_Space.md.</para>
    /// <para>⭐ R-4303 (2026-11-30, D-1) — the held-back block goes to the COORDINATOR (its 476–495 is full). ⚠ Measured that day: 496–499 were already
    /// taken (<c>LiveTerrainBakeInfo</c> 496, the radar's 497–499), so the coordinator's NEW ids are <b>500–511</b>; after that the mask must grow.</para>
    /// <para>⭐ R-4276 (2026-11-16) — the EXPERIMENTAL aggregate lanes (`exp/agg-*`, CE-4616) take the free holes 281–289 and 324–329:
    /// the contract 281 AggregateUnit · 282 UnitSlotTable · 283 UnitHoldings · 284 FireAllocation (declared below); then agg-backend 285–289,
    /// agg-behaviors ⭐ 119, 138, 139 (MOVED 2026-11-16: terrain took 324–326 for MinefieldLanes / MineClearing / MineBreadcrumbs before agg-behaviors used any), agg-ui 327–329. ⚠ 280 is a test fixture's (EditLoadClusterOpHandlerTests), 318/319/323 minefields'.</para>
    /// <para>⭐ CE-4628 (ui, 2026-11-19; docs/designs/animals/DESIGN_Animals.md §10a) — the shared creature components take <c>Group</c> 139 (⚠ the agg-behaviors note above listed 139 as reserved for it; no branch declares it — measured 2026-11-19) and <c>AnimalTasks</c> 163 (was <c>InFormationTag</c>'s).</para>
    /// <para>⭐ R-4282 (2026-11-16) — the `convoy` lane (CE-4631, the road convoy) takes 108, 109, 157, 158 (measured free on all eight branches).</para>
    /// <para>⭐ Simulated devices S1a (coordinator, 2026-11-27) — <c>DeviceInfo</c> takes 219, the toolkit hole beside 218.</para>
    /// <para>⭐ C1 (coordinator, 2026-11-27; docs/DESIGN_Capability_Components.md CC-1) — <c>Mountable</c> takes 218, a toolkit hole: the coordinator block 476–495 is full and 108 is the convoy lane's (R-4282); measured FREE by <c>ComponentIdCatalogueTests</c> the same day.</para>
    /// <para>⭐ R-10000 (2026-11-17, the `air` lane, CE-10000; docs/designs/air-attack/DESIGN_Air_Combat.md §7) — the air block is 128, 160, 277, 278, 279:
    /// measured by a full scan of every [ComponentId], every *Ids constant (int / ushort / byte) and every literal on coordinator, behaviors, backend,
    /// ui, terrain, convoy and the three exp/agg-* branches — those five were the ONLY ids nobody declares or uses. ⚠ 277–279 sit under NavFakeIds'
    /// stale "262–279" note, but NavFakeIds declares only 262–269 and 270–276 have been the squad block's production components for months; the
    /// space 0–511 is otherwise FULL (the next lane needs the mask widened — a performance decision, BitMask512 is one cache line). ⚠ CE-4670 (`2026-11-18`): that "FULL" was an OVERCOUNT — the vehicle-appearance
    /// design's re-measure (docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §3) found ≈ 112 production-free ids; 290 / 291 came from them. A test-only
    /// struct may sit on a production-free id only while its suite never registers the production type (the registry is process-wide — RegistryAuditTests
    /// moved 290 / 291 → 506 / 507). ⚠ (user, 2026-11-18) the space is NOT full — many ids are free; measure before claiming otherwise.</para>
    ///
    /// <para>⭐⭐ CE-4628 follow-up (user, 2026-11-19: "all component ids ... written at one single place"): THIS is the ONE catalogue of production
    /// component ids. The side classes (HrotComponentIds, NavigationContractsComponentIds, BehaviorApplicationComponentIds, GeographicComponentIds,
    /// UtilityApplicationComponentIds, PerceptionApplicationComponentIds, ReplayComponentIds, ScenarioComponentIds, NavFakeIds) are ALIASES of constants here;
    /// a production <c>[ComponentId(…)]</c> names a constant here — never a literal (test / benchmark / example structs exempt). Rail
    /// <c>Fdp.Core.Tests.ComponentIdCatalogueTests</c> enforces it, forbids one id on two production components, and PRINTS the free ids
    /// (<c>dotnet test FDP/Engine/Fdp.Core.Tests --filter ComponentIdCatalogueTests --logger "console;verbosity=detailed"</c>) — ⛔ never a hand count.</para>
    /// <para>
    /// When adding a new component, pick the next unused ID within the appropriate block,
    /// add a constant here, and decorate the struct with
    /// <c>[ComponentId(GlobalComponentIds.YourNewComponent)]</c>.
    /// </para>
    /// </summary>
    public static class GlobalComponentIds
    {
        // â”€â”€ Fdp.Core (0â€“19) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Core simulation components present in every FDP application.

        /// <summary><see cref="SimTransform"/> â€” world position and orientation.</summary>
        public const int SimTransform        = 0;

        /// <summary><see cref="SimVelocity"/> â€” linear and angular velocity.</summary>
        public const int SimVelocity         = 1;

        /// <summary>Reserved (was <c>HealthData</c> mirror, removed by BUG2-A001). ID preserved for serialization compatibility.</summary>
        public const int HealthData          = 2;

        /// <summary><see cref="GlobalTime"/> â€” simulation time singleton.</summary>
        public const int GlobalTime          = 3;

        /// <summary>Reserved (was <c>IsActiveTag</c>, removed). ID preserved for serialization compatibility.</summary>
        public const int IsActiveTag         = 4;

        /// <summary>Reserved (was <c>LifecycleDescriptor</c>, removed). ID preserved for serialization compatibility.</summary>
        public const int LifecycleDescriptor = 5;

        /// <summary><see cref="HierarchyNode"/> â€” parent/child linked-list node.</summary>
        public const int HierarchyNode       = 6;

        /// <summary><see cref="PartDescriptor"/> â€” bitmask of present component parts (network sync).</summary>
        public const int PartDescriptor      = 7;

        // IDs 8â€“19 are reserved for future Fdp.Core core components.

        // â”€â”€ FDP.Toolkit expansion (20â€“49) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Toolkit components added after initial release: geographic, behavior, physics.

        /// <summary><c>GeoTransform</c> â€” geodetic position and orientation (WGS-84).</summary>
        public const int GeoTransform            = 20;

        /// <summary><c>GeoVelocity</c> â€” geodetic velocity and acceleration (ENU frame).</summary>
        public const int GeoVelocity             = 21;

        /// <summary><c>BehaviorState</c> â€” active behavior (behavior tree / HSM) for an entity.</summary>
        public const int BehaviorState           = 22;

        /// <summary>
        /// ⛔⛔ <b>RESERVED — <c>BrainBlackboard</c> was retired by <c>P4</c> (2026-09-22).</b>
        /// ⚠ <b>Do NOT reuse 23.</b> A stale recording or scenario carrying this id must never bind to
        /// a different component; the same reason 74 (<c>Blackboard1024</c>) stays reserved. 📄 §30.28.
        /// </summary>
        public const int BrainBlackboard_RESERVED = 23;

        /// <summary><c>LocomotionChannel</c> â€” active locomotion action slot for behavior control.</summary>
        public const int LocomotionChannel       = 24;

        /// <summary><c>WeaponChannel</c> â€” active weapon action slot for behavior control.</summary>
        public const int WeaponChannel           = 25;

        /// <summary><c>InteractionChannel</c> â€” active interaction action slot for behavior control.</summary>
        public const int InteractionChannel      = 26;

        /// <summary><c>PreviousCapabilities</c> â€” shadow of last-frame actor capability bitmask.</summary>
        public const int PreviousCapabilities    = 27;

        /// <summary><c>ActorCapabilityState</c> â€” current actor capability bitmask.</summary>
        public const int ActorCapabilityState    = 28;

        /// ⛔⛔ <b>RESERVED — <c>BrainBTreeState</c> was retired by <c>O7c</c>-② (2026-09-22).</b>
        /// ⭐ The root tree cursor moved into an occurrence slot so a HOSTED subtree can own its own
        /// — 📄 <c>DESIGN_Occurrence_Scoped_Storage.md</c> §31.
        /// ⚠ <b>The id is BURNED, not freed</b>, as 23, 35 and 74 are.
        public const int BrainBTreeState_RESERVED = 29;

        /// <summary><c>VehicleState</c> â€” kinematic vehicle physics state (speed, steer, accel).</summary>
        public const int VehicleState            = 30;

        /// <summary><c>VehicleParams</c> â€” static vehicle configuration parameters.</summary>
        public const int VehicleParams           = 31;

        /// <summary><c>NavState</c> â€” navigation and locomotion controller state.</summary>
        public const int NavState                = 32;

        /// <summary><c>FormationController</c> â€” formation type and parameters (attached to leader).</summary>
        public const int FormationController     = 33;

        /// <summary><c>SimTier</c> â€” simulation tier level for entity brain prioritization.</summary>
        public const int SimTier                 = 34;

        /// ⛔⛔ <b>RESERVED — <c>BrainHsm64</c> was retired by <c>O7c</c>-① (2026-09-22).</b>
        /// 📐 Zero production attach sites; its tick query could never match. 📄
        /// <c>DESIGN_Occurrence_Scoped_Storage.md</c> §31.5.
        /// ⚠ <b>The id is BURNED, not freed</b> — same reason as 23 and 74: a stale recording or a
        /// replayed stream must not bind id 35 to a different component.
        /// ⭐ The 64-byte HSM TIER survives; only the ECS wrapper is gone (§9.4).
        public const int BrainHsm64_RESERVED     = 35;

        /// <summary>⛔ <b>RESERVED — was <c>BrainHsm128</c></b>, deleted by <c>O7c</c>-④d (2026-09-23).
        /// The root HSM instance is an occurrence slot keyed by the behaviour hash, sized by
        /// <c>HsmInstanceManager.SelectTier</c> at attach — 64, 128 or 256 bytes — and reached through
        /// <c>RootHsmAccess</c>. 📄 <c>DESIGN_Occurrence_Scoped_Storage.md</c> §31.19.
        /// ⚠ <b>The id is BURNED, not freed</b> — same reason as 23, 31, 35 and 74: a stale recording or
        /// a replayed stream must not bind id 36 to a different component.
        /// ⭐ The 128-byte HSM TIER survives; only the ECS wrapper is gone (§9.4).</summary>
        public const int BrainHsm128_RESERVED    = 36;

        /// <summary><c>PassengerBuffer</c> â€” fixed-capacity passenger roster on a vehicle entity.</summary>
        public const int PassengerBuffer         = 37;

        /// <summary><c>IsEmbarkedTag</c> â€” tag marking a soldier currently aboard a vehicle.</summary>
        public const int IsEmbarkedTag           = 38;

        /// <summary><c>MissionPlanQueue</c> â€” ordered queue of mission phases for the mission director.</summary>
        public const int MissionPlanQueue        = 39;

        /// <summary><c>PhysicsCollider</c> â€” bounding-circle collider for broadphase and raycast tests.</summary>
        public const int PhysicsCollider         = 40;

        /// <summary><c>RaycastBatchData</c> â€” singleton pre-allocated raycast request/result batch.</summary>
        public const int RaycastBatchData        = 41;

        /// <summary><c>WeaponState</c> â€” ammo count and cooldown state of a weapon attachment (Combat toolkit).</summary>
        public const int WeaponState             = 42;

        /// <summary><c>CombatHealth</c> â€” hit-point pool for combat entities (Combat toolkit).</summary>
        public const int CombatHealth            = 43;

        /// <summary><c>BallisticProjectile</c> â€” marks a bullet entity with shooter reference and sweep data.</summary>
        public const int BallisticProjectile     = 44;

        /// <summary><c>FormationFollower</c> â€” formation membership data for follower vehicles.</summary>
        public const int FormationFollower       = 45;

        /// <summary><c>FormationTarget</c> â€” transient scratchpad driving target written by FormationTargetSystem.</summary>
        public const int FormationTarget         = 46;

        /// <summary><c>SpatialGridData</c> â€” singleton spatial hash grid produced by SpatialHashSystem.</summary>
        public const int SpatialGridData         = 47;

        /// <summary><c>GeoPosition</c> â€” flat-earth 3-D position in the geographic module.</summary>
        public const int GeoPosition             = 48;

        /// <summary><c>GeoPositionGeodetic</c> â€” managed WGS-84 geodetic position in the geographic module.</summary>
        public const int GeoPositionGeodetic     = 49;

        // â”€â”€ FDP.Toolkit.Replication (50â€“79) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Network identity and replication state managed by the Replication toolkit.

        /// <summary><c>NetworkIdentity</c> â€” globally unique ID across the distributed system.</summary>
        public const int NetworkIdentity     = 50;

        /// <summary><c>NetworkAuthority</c> â€” ownership / authority for a networked entity.</summary>
        public const int NetworkAuthority    = 51;

        /// <summary><c>NetworkTransform</c> â€” shadow of the last-published or last-received position and orientation (no-record policy).</summary>
        public const int NetworkTransform    = 52;

        /// <summary><c>NetworkVelocity</c> â€” replicated velocity (no-record policy).</summary>
        public const int NetworkVelocity     = 53;

        /// <summary><c>NetworkSpawnRequest</c> â€” REMOVED (replaced by <c>TkbIdentity</c>). ID 54 is reserved.</summary>
        [System.Obsolete("NetworkSpawnRequest has been removed. Use TkbIdentity instead.")]
        public const int NetworkSpawnRequest = 54;

        /// <summary><c>PartMetadata</c> â€” back-reference to parent entity and descriptor ordinal.</summary>
        public const int PartMetadata        = 55;

        // IDs 56â€“79 are reserved for future Replication toolkit components.

        /// <summary><c>BinaryGhostStore</c> â€” REMOVED (ghost data now stored as real ECS components). ID 56 is reserved.</summary>
        [System.Obsolete("BinaryGhostStore has been removed. Ghost entities now accumulate real ECS components directly.")]
        public const int BinaryGhostStore        = 56;

        /// <summary><c>TkbIdentity</c> â€” permanent blueprint type identity component replacing <c>NetworkSpawnRequest</c>.</summary>
        public const int TkbIdentity             = 65;

        /// <summary><c>GhostStateTracker</c> â€” tracks the birth frame of a ghost entity for promotion and timeout logic.</summary>
        public const int GhostStateTracker       = 66;

        // 67â€“68 freed â€” moved to FDP.Toolkit.Navigation.Contracts (NavigationContractsComponentIds).

        /// <summary><c>ChildMap</c> â€” maps sub-entity instance IDs to local ECS entities.</summary>
        public const int ChildMap                = 57;

        /// <summary><c>EgressPublicationState</c> â€” smart-egress dirty-tracking state per entity.</summary>
        public const int EgressPublicationState  = 58;

        /// <summary><c>DescriptorOwnership</c> â€” per-descriptor ownership map for split-authority.</summary>
        public const int DescriptorOwnership     = 59;

        /// <summary><c>ITkbDatabase</c> â€” TKB database singleton injected into ECS world.</summary>
        public const int ITkbDatabase            = 60;

        /// <summary><c>INetworkTopology</c> â€” network topology singleton injected into ECS world.</summary>
        public const int INetworkTopology        = 61;

        /// <summary><c>BlockIdManager</c> â€” network ID block allocator service singleton.</summary>
        public const int BlockIdManager          = 62;

        /// <summary><c>ISerializationRegistry</c> â€” ghost-protocol serialization registry singleton.</summary>
        public const int ISerializationRegistry  = 63;

        /// <summary><c>NetworkEntityMap</c> â€” bidirectional map between network IDs and ECS entities.</summary>
        public const int NetworkEntityMap        = 64;

        // IDs 65â€“79 are reserved for future toolkit components.
        // 67â€“68 freed â€” moved to FDP.Toolkit.Navigation.Contracts (NavigationContractsComponentIds).

        /// <summary>
        /// <c>FrustrationTicks</c> â€” per-entity frustration counter used by
        /// <c>NavigationExecutionSystem</c> to detect stuck vehicles.  Replaces the
        /// previous dictionary-based counter to allow automatic reclamation on entity
        /// destruction.  See <c>FrustrationTicks.cs</c> in <c>FDP.Toolkit.CarKinem</c>.
        /// </summary>
        public const int FrustrationTicks = 69;

        // â”€â”€ FDP.Toolkit expansion â€” additional toolkit IDs (70â€“79) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Toolkit components added after the 20â€“49 block was exhausted.

        /// <summary><c>InFormationTag</c> â€” tag added to an entity that has successfully joined a formation slot (FDP.Toolkit.Navigation).</summary>
        public const int InFormationTag          = 70;

        /// <summary><c>Faction</c> â€” REMOVED. Entity side identifier (replaced by <see cref="EntityInfo"/> from <c>Hrot.Player.Components</c>). ID reserved for serialization compatibility.</summary>
        [System.Obsolete("Faction has been removed. Use Fdp.Core.EntityInfo.ForceId instead.")]
        public const int Faction                 = 71;

        /// <summary><c>PerceptionReceptor</c> â€” combined sensor range/FOV parameters (FDP.Toolkit.Perception).</summary>
        public const int PerceptionReceptor      = 251;   // ⭐ CE-4628 follow-up: was 72 here while the struct registered 251 (a literal) — the catalogue was wrong; 251 is what recordings carry

        /// <summary><c>TargetMemory</c> â€” fixed-size threat table for perceived targets (FDP.Toolkit.Perception).</summary>
        public const int TargetMemory            = 73;

        /// <summary>⛔⛔ <b>RESERVED — id 74 was <c>Blackboard1024</c>, retired by <c>P4</c>-①
        /// (<c>2026-09-22</c>).</b> Its three tenants all moved: AiPrimitive working state to the
        /// Blueprint tier ladder (<c>SLICE2</c>), squad state to its own component (<c>O1</c>), and the
        /// <c>HeavyDtoType</c> overflow path was never adopted.
        /// 📄 <c>DESIGN_Occurrence_Scoped_Storage.md</c> §30.13.
        /// <para>⛔ <b>DO NOT REUSE THIS ID.</b> Ids are explicit, so removing the constant drifts
        /// nothing — but a recording or scenario written before the retirement still names 74, and
        /// binding it to a different component would decode those bytes as the wrong type.</para>
        /// </summary>
        public const int Reserved_WasBlackboard1024 = 74;

        /// <summary><c>IGeographicTransform</c> â€” geographic⇄Cartesian coordinate transform service singleton (FDP.Toolkit).</summary>
        public const int IGeographicTransform    = 75;

        /// <summary><c>PathfindingBatchData</c> â€” zero-allocation singleton for batched pathfinding requests/results (FDP.Toolkit.Navigation).</summary>
        public const int PathfindingBatchData    = 76;

        // IDs 77â€“79 are defined in GeographicComponentIds (Fdp.Toolkit.Geographic).
        // GroundClampingConfig = 77, TerrainClampBaseline = 78, TerrainQueryBatchData = 79.

        // â”€â”€ FDP.Toolkit.Vis2D (80â€“109) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // 2-D visualisation and map-layer components.

        /// <summary><c>MapDisplayComponent</c> â€” layer-mask controlling map visibility.</summary>
        public const int MapDisplayComponent = 80;

        /// <summary><c>VisHierarchyNode</c> â€” parent/child relationships for ORGBAT entities.</summary>
        public const int VisHierarchyNode    = 81;

        /// <summary><c>AggregateState</c> â€” centroid and bounding box of a logical node's children.</summary>
        public const int AggregateState      = 82;

        /// <summary><c>AggregateRoot</c> â€” tag marking root entities in the Vis2D hierarchy.</summary>
        public const int AggregateRoot       = 83;

        // IDs 84â€“109 are reserved for future Vis2D toolkit components.

        // 108 — reserved for the convoy lane (R-4282); ⛔ was ConvoyMember (CE-9001), withdrawn unused before any recording or save: a convoy is a Column formation (CE-9004).

        /// <summary><c>ConvoyTrail</c> — ⭐ CE-9001 (C-4/C-6): the convoy lead's actual path (a 256-point ring) + the column's ranks and the lead's speed cap.
        /// Local to the kinematic owner, recorded, never on the wire.</summary>
        public const int ConvoyTrail = 109;

        // â”€â”€ IG (110â€“139) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Image Generator ECS components used for rendering and interaction.

        /// <summary><c>ResolvedStyle</c> â€” computed visual rendering state (texture, tint, label).</summary>
        public const int ResolvedStyle       = 110;

        /// <summary><c>CullingState</c> â€” viewport-culling and LOD state written by MapCullingSystem.</summary>
        public const int CullingState        = 111;

        /// <summary><c>SelectionState</c> â€” operator selection state written by StandardInteractionTool.</summary>
        public const int SelectionState      = 112;

        /// <summary><c>VisualEffectState</c> â€” lifecycle and colour state of a temporary visual effect entity.</summary>
        public const int VisualEffectState   = 113;

        /// <summary><c>TracerTarget</c> â€” world-space endpoint of a tracer-line effect.</summary>
        public const int TracerTarget        = 114;

        // IDs 115â€“139 are reserved for future IG components.

        /// <summary><c>HistoryTrail</c> â€” circular-buffer of recent world-space positions for trail rendering.</summary>
        public const int HistoryTrail            = 115;

        /// <summary>⛔ RETIRED (R-3067 / AQ109 X3, with ExCon's pushed context menu) — never reuse 116. Was <c>ContextMenuState</c> â€” managed component holding active context-menu actions.</summary>
        public const int ContextMenuState        = 116;

        /// <summary><c>EditablePolyline</c> â€” managed component storing vertex list of a user-editable overlay.</summary>
        public const int EditablePolyline        = 117;

        /// <summary><c>VisualData</c> â€” runtime TKB visual data (symbol, model path, colour) cached on entity.</summary>
        public const int VisualData              = 118;

        // ID 119 was IgSymbolOverride; moved to project specific IgSymbolOverride = 167 (DB-MOD1-22).

        /// <summary><c>MapOverlayStyle</c> â€” rendering style (fill colour, border colour, line thickness) for a map visual overlay.</summary>
        public const int MapOverlayStyle         = 120;

        /// <summary><c>SimCombatDef</c> â€” TKB combat definition used by SimHost.</summary>
        public const int SimCombatDef            = 121;

        /// <summary><c>TkbCompositionDef</c> â€” TKB composite unit definition.</summary>
        public const int TkbCompositionDef       = 122;

        /// <summary><c>IgMissionHolder</c> â€” managed component caching decoded EntityMission for rendering.</summary>
        public const int PlayerMissionHolder             = 123;

        /// <summary><c>EffectLifetime</c> — ⛔ RETIRED (W1, docs/DESIGN_Visual_Effects.md §7 VE-Q): the effects' timer moved onto the
        /// generic <c>Lifespan</c> (<see cref="Lifespan"/>). The struct is gone; ⛔ the id stays RESERVED — never reuse 124.</summary>
        public const int EffectLifetime          = 124;

        /// <summary><c>EffectAnchor</c> — ⭐ CE-1042 E2: the shooter and weapon a muzzle flash / tracer is attached to.</summary>
        public const int EffectAnchor            = 125;

        /// <summary><c>EffectCause</c> — ⭐ CE-11010 (RR-10, R-11004): what an effect made from a HIT struck (surface, material, target, damage, ammo); recorded,
        /// never saved. Id measured 2026-11-20: production-free on every lane, its only other use a test struct in Fdp.Core.Tests (never registers Hrot types).</summary>
        public const int EffectCause             = 72;

        /// <summary><c>CameraSuggestion</c> — ⭐ CE-11006 (RR-6, R-11000): the node's CURRENT suggested camera (a world singleton; node-local advice, never recorded,
        /// replicated or saved). Id measured 2026-11-20: production-free on every lane, its only other use a test struct in Fdp.ModuleHost.Tests (never registers Hrot types).</summary>
        public const int CameraSuggestion        = 86;

        /// <summary><c>FilmCaption</c> — ⭐ CE-11035 (R-11015): the director's subtitle text on this node (a managed singleton, node-local, never recorded or saved; set only when the
        /// suggested camera's caption serial changes). Id measured 2026-11-22: production-free, its only other use a test struct in Fdp.ModuleHost.Tests (never registers Hrot types).</summary>
        public const int FilmCaption             = 87;

        // ⭐⭐ The MALFUNCTIONS + DRONE TRAINING programme (behaviors, CE-2503 …; docs/designs/malfunctions/DESIGN_Malfunctions.md §3a, docs/designs/training/
        //   DESIGN_Drone_Operator_Training.md §9.6, §13.10). behaviors' block 418–433 is full ⇒ 88–93 taken from the measured FREE run 88–103 (ComponentIdCatalogueTests on behaviors
        //   2026-12-04: 47 free in 0–495; 88–103 named by no production constant on coordinator, backend, ui, unreal-ig, terrain, convoy, exp/agg-*, showcase-*, dynamic-terrain).
        //   Named now (R-5069: a reservation is a named constant) — the four not yet built say so.
        /// <summary>⭐ CE-2503 — <c>Malfunctions</c>: the malfunction registry on a device / brain-hosted entity (recorded, NoScenario; replicated from CE-2505).</summary>
        public const int Malfunctions            = 88;
        /// <summary>⭐ CE-2503 — <c>MalfunctionControl</c>: the request slot + ring, brain-local (the <c>RuleControl</c> twin).</summary>
        public const int MalfunctionControl      = 89;
        /// <summary>⏳ RESERVED for CE-2510 — <c>MalfunctionReactions</c> (the trainee's reaction per row). Not built yet.</summary>
        public const int MalfunctionReactions    = 90;
        /// <summary>⏳ RESERVED for CE-2509 — <c>AirframeCondition</c> (the brain's physical condition the muscle applies). Not built yet.</summary>
        public const int AirframeCondition       = 91;
        /// <summary>⏳ RESERVED for CE-2515 — <c>FlightLog</c> (the drone's current flight segment). Not built yet.</summary>
        public const int FlightLog               = 92;
        /// <summary>⏳ RESERVED for CE-2515 — <c>FlightSegment</c> (a sealed flight segment record). Not built yet.</summary>
        public const int FlightSegment           = 93;

        /// <summary><c>PlaceRequest</c> — ⭐ CE-6512 (training Data And Rules §48 LR-1): a brain's ask to PUT a live body at a point and facing (the lane reset between two courses). Unmanaged, recorded;
        /// Brain group, replicated (<c>dtPlaceRequest</c>, 267); the node that owns the body's <c>SimTransform</c> applies it once per <c>Seq</c>. Id measured FREE 2026-12-05 by
        /// <c>ComponentIdCatalogueTests</c> (94–103: only Fdp.ModuleHost.Tests fixtures use them — a project that never registers a Hrot type).</summary>
        public const int PlaceRequest            = 94;

        /// <summary><c>LethalitySettings</c> — ⭐ CE-6016 (devices §3.13h LS-1): the scenario's two LETHALITY scales on the World Environment — the drone battery's endurance and armour. Unmanaged, recorded, saved;
        /// Brain group, replicated (<c>dtLethalitySettings</c>, 268). Id measured FREE 2026-12-05 by <c>ComponentIdCatalogueTests</c> (95: only an <c>Fdp.ModuleHost.Tests</c> fixture uses it).</summary>
        public const int LethalitySettings       = 95;

        /// <summary><c>AirWatch</c> — ⭐ CE-13030 (Drone_War §6.2a, D-16): a soldier's "watching the sky" mark, written by his brain on himself and read by the perception node on the observer.
        /// Unmanaged, recorded; Brain group, replicated (<c>dtAirWatch</c>, 276). Id measured FREE 2026-12-22 by <c>ComponentIdCatalogueTests</c> (99: its only other use is an
        /// <c>Fdp.ModuleHost.Tests</c> fixture, a project that never registers a Hrot type).</summary>
        public const int AirWatch                = 99;

        /// <summary><c>StowedAboard</c> — ⭐ CE-13110 (naval §10.10): on a squad unit with no men yet, the ship that carries them until its wave is launched. Unmanaged, recorded, scenario-authored;
        /// Brain group, replicated (<c>dtStowedAboard</c>, 278). Id measured FREE 2026-12-22 by <c>ComponentIdCatalogueTests</c> and on origin/backend, ui, coordinator, unreal-ig, behaviors (97: its only other use is an
        /// <c>Fdp.ModuleHost.Tests</c> fixture; max + 1 = 500 is the test-only range).</summary>
        public const int StowedAboard            = 102;   // ⭐ moved from 97 `2026-12-22`: aero's RunwayLog took 97 first (f5a53e43ee, 15:04) — ours came an hour later
        /// <summary><c>HomeRunway</c> — ⭐ CE-13141 (Airfields §12a B2, AF-18): an aircraft's home runway, its two thresholds. Unmanaged, saved, brain-local.
        /// Id measured FREE 2026-12-22 by <c>ComponentIdCatalogueTests</c> (fresh build) and in every lane's table (backend, ui, coordinator, unreal-ig, aero).</summary>
        public const int HomeRunway              = 101;

        /// <summary><c>MuzzleSweep</c> — ⭐ CE-4810 G-4b (marksmanship §28 G4b-4): on the TRAINEE, how long (and how many times) his rifle's bore line has swept a FRIENDLY man (within 0.5 m of his torso centre, within 50 m). Unmanaged, recorded,
        /// brain-local (written by the one serial <c>EngagementFigureSystem</c>; never replicated). Id 96 measured FREE 2026-12-05 (origin/backend, ui, behaviors, coordinator).</summary>
        public const int MuzzleSweep             = 96;

        /// <summary><c>FibreOpticShare</c> — ⭐ CE-13022 (docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md §5f, D-3 / R-4403): the scenario's share of fibre-guided drones (0–1, absent = 1) on the World Environment.
        /// Unmanaged, recorded, saved; Brain group, on every node. Id 103 measured FREE 2026-12-17 by <c>ComponentIdCatalogueTests</c> (backend's block 434–449 is full; 94–103: only
        /// <c>Fdp.ModuleHost.Tests</c> fixtures use them — a project that never registers a Hrot type, the <c>PlaceRequest</c> 94 precedent).</summary>
        public const int FibreOpticShare         = 103;

        /// <summary><c>RamOrder</c> — ⭐ CE-4622 K-2 (DESIGN_Checkpoint_And_Ramming.md RM-2, §5a): a hull's "I am ramming this" (the target, or a crowd): its
        /// avoidance skips the target, its breach gate lets it break a weak barrier. Unmanaged, recorded; Brain group, replicated (<c>dtRamOrder</c>, 196).
        /// ⚠ 126 fixed by the coordinator (127 taken by CheckpointWatch; 128 RELEASED to the air lane — MissileDefenceState, R-4285).</summary>
        public const int RamOrder                = 126;

        /// <summary><c>CheckpointWatch</c> — ⭐ CE-4622 K-4 (DESIGN_Checkpoint_And_Ramming.md CP-2, §5a held 127): a checkpoint commander's watch on its approach — the
        /// vehicle that matters most, its verdict and seconds to the stand-off. Brain-local, unmanaged, never saved.</summary>
        public const int CheckpointWatch         = 127;

        // IDs 124â€“139 are reserved for future IG components.

        // â”€â”€ ModuleHost Network (140â€“159) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Network ownership and coordination components managed by CycloneNetworkModule.

        // RESERVED — id 140 held the retired NetworkOwnership component (CE-281, merged into
        // NetworkAuthority). Kept reserved so the id is never reused; no live component maps to it.
        public const int NetworkOwnership        = 140;

        /// <summary><c>PendingNetworkAck</c> â€” transient tag for entities awaiting reliable-init acknowledgment.</summary>
        public const int PendingNetworkAck       = 141;

        /// <summary><c>ForceNetworkPublish</c> â€” tag forcing immediate descriptor publication, bypassing dirty-check.</summary>
        public const int ForceNetworkPublish     = 142;

        /// <summary><c>NetworkOrientation</c> â€” replicated orientation (quaternion) for Cyclone-networked entities.</summary>
        public const int NetworkOrientation      = 143;

        /// <summary><c>PendingAuthorityGrants</c> â€” transient component caching descriptor ownership intents from a DeferredTakeOwnership message. Stripped once the entity enters Constructing.</summary>
        public const int PendingAuthorityGrants  = 144;

        /// <summary><c>NetworkAckPeerSet</c> â€” managed sibling of PendingNetworkAck carrying the immutable snapshot of peer node ids the creator must collect Active acks from (reliable-init barrier). See DESIGN_Cross_Node_Construction_Barrier.md §3a.3.</summary>
        public const int NetworkAckPeerSet       = 145;

        // ⚠ IDs 146â€“151 are NOT free despite the historical "145â€“159 reserved" note: the Behavior
        // (BehaviorApplicationComponentIds: 146 BTreeTrace, 147 HsmTrace, 148 DebugState) and Utility
        // (UtilityApplicationComponentIds: 149â€“151) subsystems allocate their own component ids from
        // this same shared space. Enumerate real [ComponentId] usage, never trust this comment's range.

        /// <summary><c>ReportLifecycleOnActive</c> â€” transient tag on a reliable remote ghost: publish its lifecycle status when it reaches Active (reliable-init barrier peer side). See DESIGN_Cross_Node_Construction_Barrier.md §3a.2.</summary>
        public const int ReportLifecycleOnActive = 152;

        /// <summary><c>ConstructionResults</c> — CE-290 (C4): the creator-local poll-store singleton (dict keyed by
        /// NetworkId, TTL + evict-on-read) the local requestor polls for a reliable spawn's Success/Failed outcome.
        /// See DESIGN_Cross_Node_Construction_Barrier.md §3b.4.</summary>
        public const int ConstructionResults = 153;

        // ⚠ IDs 154–156 are taken by BehaviorApplicationComponentIds (BehaviorStartRecord, BehaviorOwnedPart,
        // BehaviorFaultLatch). 157–158 are free. Enumerate real [ComponentId] usage before taking one.

        /// <summary><c>ConvoyProgress</c> — ⭐ CE-9001 (C-4): a convoy follower's place on its lead's trail. Local to the kinematic owner, recorded.</summary>
        public const int ConvoyProgress = 157;

        /// <summary><c>OutgoingGrantsPending</c> — creator-local: the descriptors this node granted away at creation
        /// whose takeover it has not seen confirmed yet (the F7 window). The record recompute leaves them alone.
        /// See docs/DESIGN_Ownership_Groups_And_Grants.md §5.6 S5.</summary>
        public const int OutgoingGrantsPending = 159;

        // â”€â”€ Application-level Descriptors (160â€“199) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // These IDs are now declared in project specific ComponentIds.
        // ID 161 (EntityDamage) is kept here only as a cross-reference comment.
        // All other application-level IDs (162â€“166) have been migrated to project specific Ids.
        //
        // DO NOT add new project specific component IDs here â€” use project specific ComponentIds instead.

        // IDs 160â€“199 are reserved for project specific application-level components.

        /// <summary><c>EntityInfo / IgEntityData</c> â€” IG-internal entity metadata (name, force affiliation, commander). Moved to Fdp.Core to remove the Faction component.</summary>
        public const int EntityInfo            = 164;

        // â”€â”€ Commander-Subordinate hierarchy components (AI tier, IDs 182-184 reserved in HrotComponentIds) â”€

        /// <summary><c>UnitRoster</c> â€” fixed-capacity subordinate list on the commanding entity (AI tier); NoScenario (derived from UnitSubordinate records).</summary>
        public const int UnitRoster = 182;

        /// <summary><c>UnitSubordinate</c> â€” generation-safe commander reference and tactical designation on subordinate entities (AI tier).</summary>
        public const int UnitSubordinate = 183;

        /// <summary><c>InitialUnitSubordinateIntent</c> â€” genesis intent DTO storing network commander ID at scenario load.</summary>
        public const int InitialUnitSubordinateIntent = 184;

        // â”€â”€ Zone toolkit (201+) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // NOTE: IDs 20â€“79 are fully allocated across toolkit expansion blocks.
        // ID 200 is reserved by FDP.Toolkit.Scenario (ScenarioComponentIds.ScenarioIgnoreTag).
        // Zone-environment components start at 201.

        /// <summary>
        /// <c>ZoneEnvironmentData</c> â€” ECS singleton carrying the active zone's static environment
        /// (road network blob, terrain reference).  Written by <c>ZoneManagerService</c> on scenario
        /// load; read by <c>CarKinematicsSystem</c> to obtain road-graph data without constructor
        /// injection.  Defined in <c>FDP.Toolkit.CarKinem</c>.
        /// </summary>
        public const int ZoneEnvironmentData = 201;

        /// <summary><c>AreaQueryBatchData</c> â€” ECS singleton for batched area query requests and results (EQS pipeline).</summary>
        public const int AreaQueryBatchData = 202;

        /// <summary><c>EqsTargetPool</c> â€” ECS singleton native array pool for packed entity handles returned by area queries.</summary>
        public const int EqsTargetPool = 203;

        /// <summary><c>BlueprintBlackboard1024</c> - 1024-byte tier component for Blueprint Instance state.</summary>
        public const int BlueprintBlackboard1024 = 204;

        /// <summary><c>BlueprintBlackboard4096</c> - 4096-byte tier component for Blueprint Instance state.</summary>
        public const int BlueprintBlackboard4096 = 205;

        /// <summary><c>BlueprintBlackboard16384</c> - 16384-byte tier component for Blueprint Instance state.</summary>
        public const int BlueprintBlackboard16384 = 206;

        /// <summary><c>EqsSensor</c> — standing query configuration replicated from Brain to Muscle (EQS v1.3).</summary>
        public const int EqsSensor = 207;

        /// <summary><c>EqsCognitiveBuffer</c> — Brain-side Top-K result cache written by <c>EqsResultUpdateSystem</c> (EQS v1.3).</summary>
        public const int EqsCognitiveBuffer = 208;

        /// <summary><c>EqsResultPool</c> — Muscle-side native ring-buffer pool for packed EQS results (EQS v1.3).</summary>
        public const int EqsResultPool = 209;

        /// <summary><c>IEqsTemplateRegistry</c> — managed singleton registry for compiled EQS query templates (EQS v1.3).</summary>
        public const int IEqsTemplateRegistry = 210;

        /// <summary><c>ICoverProvider</c> — managed singleton cover database for EQS positional queries (EQS v1.3).</summary>
        public const int ICoverProvider = 211;

        /// <summary><c>INavmeshProvider</c> — managed singleton for navmesh queries (EQS v1.3).</summary>
        public const int INavmeshProvider = 212;

        /// <summary>Per-sensor cross-tick evaluation state (EQS v1.3 Phase 5).</summary>
        public const int SensorEvalState = 213;
        /// <summary>Global EQS solver budget singleton (EQS v1.3 Phase 5).</summary>
        public const int EqsSolverGlobalState = 214;
        /// <summary><c>IPathRegistry</c> — managed singleton path cache (NAV-P6).</summary>
        public const int IPathRegistry = 215;

        /// <summary><c>WeaponMountInfo</c> — identifies a weapon mount child entity; carries mount index, weapon GUID, and effective range.</summary>
        public const int WeaponMountInfo = 216;

        // ── Animation subsystem (220–249) ────────────────────────────────────────
        // Animation components: replicated channels, internal executors, queues.
        // DD-Fake §11.1 allocation block.

        /// <summary><c>AnimationChannel</c> – animation playback intent channel (replicable, NoScenario).</summary>
        public const int AnimationChannel = 220;

        /// <summary><c>LookAtChannel</c> – aim/look-at targeting overlay (replicable, NoScenario).</summary>
        public const int LookAtChannel = 221;

        /// <summary><c>StanceIntent</c> – desired stance transition descriptor (replicable, NoScenario).</summary>
        public const int StanceIntent = 222;

        /// <summary><c>StanceStatus</c> – current stance and transition progress (replicable, NoScenario).</summary>
        public const int StanceStatus = 223;

        /// <summary><c>AnimationMontageQueue</c> – chained montage sequence buffer (replicable, NoScenario).</summary>
        public const int AnimationMontageQueue = 224;

        /// <summary><c>AnimationMontageQueueState</c> – queue playback progress (replicable, NoScenario).</summary>
        public const int AnimationMontageQueueState = 225;

        /// <summary><c>AnimationChannelStatus</c> – the Muscle's report on the AnimationChannel request (replicable, NoScenario). CE-513 / R-180.</summary>
        public const int AnimationChannelStatus = 226;

        /// <summary><c>LookAtChannelStatus</c> – the Muscle's report on the LookAtChannel request (replicable, NoScenario). CE-513 / R-180.</summary>
        public const int LookAtChannelStatus = 227;

        /// <summary><c>LookAtExecutorState</c> – internal look-at execution state (not replicable, NoScenario).</summary>
        public const int LookAtExecutorState = 237;

        /// <summary><c>CharacterAnimationDefRuntime</c> – baked animation definition handle (not replicable, NoScenario).</summary>
        public const int CharacterAnimationDefRuntime = 238;

        /// <summary><c>AnimationExecutorState</c> – internal animation slot table (not replicable, NoScenario).</summary>
        public const int AnimationExecutorState = 239;

        /// <summary><c>FakeAnimBackendState</c> – fake backend per-entity state (not replicable, NoScenario). Placeholder for Phase 1.</summary>
        public const int FakeAnimBackendState = 240;

        // IDs 215–219, 228–236, 241–255 are reserved for future animation/toolkit components.

        // ---- Squad coordination components (256–299) ----------------------------

        /// <summary><c>SquadStateMarker</c> — ⛔ <b>RETIRED by `O1` (2026-09-20).</b> It marked an entity
        /// whose <c>Blackboard1024</c> was PROJECTED as a <c>SquadCognitiveState</c>; the state is now a
        /// component of its own (<see cref="SquadCognitiveState"/>), so its PRESENCE is the marker.
        /// ⚠ The id stays allocated and is NOT recycled — ids are ABI (`R-44`).</summary>
        public const int SquadStateMarker = 256;

        // NOTE: IDs 257-261 are reserved by NavigationContractsComponentIds (NavAgentProfile, NavigationCorridorMuscle,
        // NavigationCorridorPreview, NavigationPathDetailsBuffer, CrowdAgent). Squad IDs begin at 262.

        /// <summary><c>DangerAreaSensor</c> — standing query config on a sensor child entity
        /// (squad danger-area pipeline, §5.1). ⭐ <c>QA-037</c> / <c>CE-3072</c> B0 (<c>2026-10-06</c>): moved 262 → 271 — 262
        /// is <c>NavFakeIds.FakeNavmeshState</c>.</summary>
        public const int DangerAreaSensor = 271;

        /// <summary><c>DangerAreaCognitiveBuffer</c> — Brain-side result cache written by
        /// <c>DangerAreaRefreshSystem</c> (squad danger-area pipeline, §5.2). ⭐ <c>QA-037</c>: moved 263 → 272 — 263 is
        /// <c>NavFakeIds.FakeCrowdGlobalState</c>.</summary>
        public const int DangerAreaCognitiveBuffer = 272;

        /// <summary><c>MovementModeIntent</c> — per-member movement mode intent broadcast by the squad (Squad toolkit).
        /// ⭐ <c>QA-037</c>: moved 264 → 273 — 264 is <c>NavFakeIds.FakeCrowdAgentState</c>.</summary>
        public const int MovementModeIntent = 273;

        /// <summary><c>UnitEntity</c> — ⭐ CE-2125 (R-272): this entity is a UNIT (an organisation with a body-less commander), not a
        /// physical actor: never seen, heard or found by an area search; placed at its live members' centroid by its owner.
        /// Derived from the TKB composite description on every node. Not saved.</summary>
        public const int UnitEntity = 274;

        /// <summary><c>SquadLeadership</c> — ⭐ CE-2125: on a squad commander (CGF): which member leads, and until when the
        /// commander is silent after its leader fell. Not saved, not sent.</summary>
        public const int SquadLeadership = 275;

        /// <summary><c>SubordinateOrders</c> (managed) — ⭐ CE-2141 (AQ90 A5): on a commander, the orders its behaviour RUN gave
        /// its members; released (each member's order cleared) when that run ends, like the run's sensors (CE-485 D4). Brain-local,
        /// not saved, not sent.</summary>
        public const int SubordinateOrders = 276;

        /// <summary><c>SquadCognitiveState</c> — ⭐ <b>the commander's squad state, as its OWN 1024-byte
        /// component</b> (`O1`, 2026-09-20). It used to be a PROJECTION over the commander's
        /// <c>Blackboard1024</c>, which made "has a blackboard" an accidental proxy for "is a commander
        /// with squad state" — the same accidental-filter shape `D1′` retired for blueprint slots.
        /// ⚠ 1024 B is exactly <c>EntityCommandBuffer.MaxComponentSize</c>: it fits, with NO headroom.</summary>
        public const int SquadCognitiveState = 270;

        // 🔴🔴 DO NOT ALLOCATE 262-269 WITHOUT READING THIS. Measured 2026-09-20 while O1 needed an id:
        //   the 256-299 block's comment says Navigation reserves only 257-261, and that is STALE —
        //   NavigationContractsComponentIds now reaches 265 (CrowdMotorIntent) and NavFakeIds occupies
        //   262-269. THREE ids are already allocated TWICE:
        //     262 = DangerAreaSensor (here)          AND FakeNavmeshState      (NavFakeIds)
        //     263 = DangerAreaCognitiveBuffer (here) AND FakeCrowdGlobalState  (NavFakeIds)
        //     264 = MovementModeIntent (here)        AND FakeCrowdAgentState   (NavFakeIds)
        //   ⚠ My first attempt took 265 and collided with CrowdMotorIntent. The tests PASSED IN
        //     ISOLATION and failed only in the full suite, because ComponentTypeRegistry is
        //     process-global — the same shape QA-008 measured. Filed for the backend lane.
        //   ⇒ 270 is clear of the whole contested band. ⛔ An id census must read EVERY *Ids.cs file,
        //     not just this one (R-44: ids are globally unique across all of them).
        //   ✅ FIXED 2026-10-06 (QA-037, CE-3072 B0 — the danger sensor needs both registered in production): the three
        //     squad ids moved to 271 / 272 / 273 (a census of every `const int` 250–349 in FDP/ and Hrot/ found them free).
        //     262–269 now belong to the navigation fakes alone.

        // ---- Terrain / zone loading (300–319) -----------------------------------
        // NOTE: starts at 300 deliberately. The "Zone toolkit (201+)" block above is full (202–216 went
        // to EQS/Blueprint), and 256–299 is the squad block with 257–261 reserved by
        // NavigationContractsComponentIds. A fresh block avoids stepping on either.

        /// <summary><c>TerrainAssetLoadState</c> — NODE-LOCAL marker recording whether this node has the
        /// terrain data for a zone entity resident, and the footprint it was loaded for.
        /// ⛔ Never replicated and never persisted: it is <c>[DataPolicy(NoScenario | NoReplay)]</c>
        /// because it describes THIS NODE's cache, not the entity. Nodes may legitimately disagree.</summary>
        public const int TerrainAssetLoadState = 300;

        /// <summary><c>TerrainDefinition</c> — ECS SINGLETON holding the parsed terrain definition asset
        /// for the terrain named in the scenario header.
        /// ⛔ <c>[DataPolicy(NoScenario | NoReplay)]</c>: it is re-derived from the named asset on every
        /// load, so persisting it would create a second place the truth can live — and singletons ARE
        /// written to a recording unless the policy excludes them.</summary>
        public const int TerrainDefinition = 301;

        /// <summary><c>TerrainWorld</c> — ECS SINGLETON holding the parsed terrain WORLD (prisms, floor slabs,
        /// ramps, surface areas) every derived query reads: navmesh build, movement surface Z, line of sight,
        /// the 2D map. ⛔ <c>[DataPolicy(NoScenario | NoReplay)]</c> for the same reason as
        /// <see cref="TerrainDefinition"/>. 304 is free by a census of every <c>*Ids*.cs</c> and every
        /// <c>[ComponentId(30x)]</c> (only a test uses 310) — <c>R-44</c>.
        /// 📄 docs/DESIGN_Terrain_World.md §3.</summary>
        public const int TerrainWorld = 304;

        /// <summary><c>SensorMount</c> — an entity's per-posture sensor EYE heights (standing / crouched / prone),
        /// projected from the TKB <c>SensorCapabilitiesDto</c>; the 3-D sight line starts there
        /// (🔒 R-182 <i>"sensor height must follow posture"</i>). 305 is free by a census of every
        /// <c>*Ids*.cs</c> and every <c>[ComponentId(30x)]</c> — <c>R-44</c>. 📄 docs/DESIGN_Terrain_World.md §7.1 W5.</summary>
        public const int SensorMount = 305;

        /// <summary><c>BrainInterrupts</c> — ⭐ <b>the entity-fact tail split out of <c>BrainBlackboard</c></b>
        /// by `O2` (2026-09-20): <c>ExpectedThreatLevel</c> and the edge-triggered interrupt registers.
        /// They are PER ENTITY and never per occurrence, so they must stop travelling inside a struct
        /// whose head is per-occurrence behaviour params.
        /// ⚠ Placed at 302 rather than beside <c>BrainBlackboard</c> (23) because the low behaviour block
        /// is dense and the block comments are measurably stale (`QA-037`). 302 is free by a census of
        /// EVERY <c>*Ids*.cs</c>, which is the only census that counts (`R-44`).</summary>
        public const int BrainInterrupts = 302;

        /// <summary><c>BlueprintBlackboard256</c> — ⭐ <b>the SMALLEST occurrence-store tier</b>, added by
        /// <c>O3b</c> / task <c>B4</c> (2026-09-20) to price the simple case: one root occurrence and at
        /// most a couple of stateful slots. 📐 25 of 30 generated behaviours (83 %) fit it.
        /// ⚠ <b>NOT beside its siblings at 204–206, and that is deliberate</b>: the 200–216 range is
        /// fully allocated, so the tier family cannot stay contiguous. 303 is free by a census of EVERY
        /// <c>*Ids*.cs</c>, which is the only census that counts (<c>R-44</c>, and <c>QA-037</c> is why).</summary>
        public const int BlueprintBlackboard256 = 303;
        /// <summary><c>SensorTag</c> — a sensor child's KIND and, for a TKB sensor, its index in the unit's sensor list
        /// (part id <c>1000 + index</c>). 306–308 are free by a census of every <c>*Ids*.cs</c> and every literal
        /// <c>[ComponentId(n)]</c>, <c>2026-10-04</c> (only a test uses 310) — <c>R-44</c>.
        /// 📄 docs/DESIGN_Sensors_And_Doctrine.md §4.</summary>
        public const int SensorTag = 306;

        /// <summary><c>SensorCapability</c> (managed) — a sensor's per-kind parameters (the TKB's own
        /// <c>SensorEntryDto</c>): the default it was built from and the one in force. The sensing tests read it.</summary>
        public const int SensorCapability = 307;

        /// <summary><c>SensorConfigPayload</c> (managed) — on the Brain, the JSON config a sensor's wire sample carries:
        /// a behaviour-made sensor's per-kind config, or an OVERRIDE of a TKB sensor (R-186 M′, R-187 N′).</summary>
        public const int SensorConfigPayload = 308;

        /// <summary><c>Roe</c> — a unit's rules of engagement (<c>CE-2074</c>, R-200). 311–313 are free by a census of every
        /// <c>*Ids*.cs</c> and every literal <c>[ComponentId(n)]</c>, <c>2026-10-04</c> (309 left free; 310 is a test's) — <c>R-44</c>.
        /// 📄 docs/DESIGN_Decision_Layer.md §4.4.</summary>
        public const int Roe = 311;

        /// <summary><c>RecentSenses</c> — the last tick of each <c>SensorChange</c> kind per unit, so a condition can ask
        /// "was hit within N s" (<c>CE-2076</c>). 📄 docs/DESIGN_Decision_Layer.md §4.3.</summary>
        public const int RecentSenses = 312;

        /// <summary><c>SopState</c> — the unit's SOP slot, beside <c>BehaviorState</c> (<c>CE-3035</c>, R-189, R-198).
        /// 📄 docs/DESIGN_Sensors_And_Doctrine.md §6.</summary>
        public const int SopState = 313;

        /// <summary><c>SopStartRecord</c> (managed) — what the SOP slot was started with, for a restart (<c>CE-3035</c>);
        /// 314 is free by the same census.</summary>
        public const int SopStartRecord = 314;

        /// <summary><c>PausedTask</c> (managed) — the task a running reaction paused, restarted when it ends (<c>CE-2078</c>,
        /// R-199); 315 is free by the same census (grep of every <c>*Ids*.cs</c> and literal <c>[ComponentId(315)]</c>, <c>2026-10-04</c>).</summary>
        public const int PausedTask = 315;

        /// <summary><c>InitialBrainIntent</c> (managed, transient) — a unit's AI as the scenario saved it, started through the
        /// ingress at load (<c>CE-3042</c>, R-192); 316 is free by the same census (<c>2026-10-04</c>).</summary>
        public const int InitialBrainIntent = 316;

        /// <summary><c>ReplicatedBrainIntent</c> (managed, transient) — the last AI intent another node published for a unit,
        /// started by the node that gains its Brain (<c>CE-3048</c>, V7); 317 is free by the same census (grep of every
        /// <c>*Ids*.cs</c> and literal <c>[ComponentId(317)]</c>, <c>2026-10-05</c>).</summary>
        public const int ReplicatedBrainIntent = 317;

        /// <summary><c>ThermalState</c> — an entity's heat and thermal signature parameters (<c>CE-3061</c>, R-205). ⚠ 330/331 leave a gap
        /// after 317 on purpose: this table has no lane blocks, and the behaviors lane allocates from 318 up.</summary>
        public const int ThermalState = 330;

        /// <summary><c>AcousticEmitter</c> — how far an entity's sounds carry (<c>CE-3062</c>, R-205).</summary>
        public const int AcousticEmitter = 331;

        /// <summary><c>WorldEpoch</c> — which world this is; bumped at every world boundary (<c>CE-2101</c>).</summary>
        public const int WorldEpoch = 332;

        /// <summary><c>UtilityDecisionLog</c> — what each utility decision of an OBSERVED unit chose, one slot per decision, for
        /// <c>GET /entities/{id}/utility</c> (<c>CE-3069</c> G2). 333 is free by a census of every <c>*Ids*.cs</c> and literal
        /// <c>[ComponentId(333)]</c>, <c>2026-10-05</c> — <c>R-44</c>.</summary>
        public const int UtilityDecisionLog = 333;

        /// <summary><c>MobilityKill</c> — a unit TYPE that a non-lethal hit immobilises, and below what fraction of its HP
        /// (<c>CE-3092</c>). Stamped from the TKB only on types that opt in; absent = only death stops the unit. 334 is free by a
        /// census of every <c>*Ids*.cs</c> and literal <c>[ComponentId(334)]</c> on backend, behaviors and ui, <c>2026-10-06</c>.</summary>
        public const int MobilityKill = 334;

        /// <summary><c>ShotOrdinal</c> — how many rounds a unit has fired, the index of the fixed deflection sequence (<c>AQ85</c> A,
        /// R-216). Muscle-local. 335/336 free by a census of backend, behaviors and ui, <c>2026-10-07</c>.</summary>
        public const int ShotOrdinal = 335;

        /// <summary><c>UnderFire</c> — when a unit was last hit or nearly missed (<c>AQ85</c> E, R-216): suppression spoils its aim.
        /// Muscle-local.</summary>
        public const int UnderFire = 336;

        /// <summary><c>DoorState</c> — a door entity's live state, replicated (buildings Stage 5b, 📄 docs/DESIGN_Building_Interiors.md
        /// §3j). 337/338 free by a census of backend, behaviors and ui, <c>2026-10-07</c> — <c>R-44</c>.</summary>
        public const int DoorState = 337;

        /// <summary><c>TerrainObjectKey</c> — the terrain-provided string key of the object an entity stands for (§3b K2).</summary>
        public const int TerrainObjectKey = 338;

        /// <summary><c>ShotTraces</c> — the last shots as the map draws them, recorded so a replay seek restores them (<c>CE-3117</c>,
        /// R-226, 📄 docs/DESIGN_Terrain_Combat_Tuning.md §5a). 339–342 free by a census of backend, behaviors and ui, <c>2026-10-08</c>
        /// — <c>R-44</c>.</summary>
        public const int ShotTraces = 339;

        /// <summary><c>DetonationTraces</c> — the last bursts with their fragment rays (<c>CE-3117</c>).</summary>
        public const int DetonationTraces = 340;

        /// <summary><c>HeardTraces</c> — a listener's last heard estimates (<c>CE-3117</c>).</summary>
        public const int HeardTraces = 341;

        /// <summary><c>PathTrace</c> — a mover's planned path as a polyline (<c>CE-3117</c>).</summary>
        public const int PathTrace = 342;

        /// <summary><c>RoadNetworkHolder</c> — the node's road graph carrier as a managed world singleton, so a background
        /// reader can LEASE the graph (<c>CE-3128</c>: the danger sensor's route and classifier).</summary>
        public const int RoadNetworkHolder = 343;

        /// <summary><c>ActionStatus</c> — why each of a brain unit's action channels is (not) acting, as its executor last saw it
        /// (<c>CE-3136</c>, 📄 docs/DESIGN_Ai_Action_Status_Gizmo.md). 344 is free by a census of backend, behaviors and ui,
        /// <c>2026-10-09</c> — <c>R-44</c>.</summary>
        public const int ActionStatus = 344;

        /// <summary><c>StaticObstacle</c> — marks an entity of a static-obstacle TKB type (a parked car, a sandbag wall …) and names its
        /// wall-library material: it is TERRAIN, baked into each node's world (<c>CE-3136</c> P-7a, R-243). 345/346 free by a census of
        /// backend, behaviors and ui, <c>2026-10-09</c> (the other lanes end at 334) — <c>R-44</c>.</summary>
        public const int StaticObstacle = 345;

        /// <summary><c>FramedBuilding</c> — this entity carries a building template in its own frame (a lift cabin, a platform, a ship, a transport
        /// aircraft; <c>CE-3605</c>, underground stage C1, docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7). 244 measured
        /// production-free on backend, behaviors, ui, coordinator, terrain and unreal-ig <c>2026-12-20</c> (the catalogue rail's FREE list + a
        /// per-branch scan); its only other use is a test struct in Fdp.Core.Tests, which never registers toolkit types.</summary>
        public const int FramedBuilding = 244;

        /// <summary><c>Aboard</c> — this body stands in a moving building (its frame link, its place in the frame; <c>CE-3607</c>, underground stage C3,
        /// docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.2). 196 measured production-free on backend, behaviors, ui, coordinator,
        /// terrain and unreal-ig <c>2026-12-20</c> (the catalogue rail's FREE list + a per-branch scan); its only other use is a test struct in
        /// Fdp.Core.Tests, which never registers toolkit types.</summary>
        public const int Aboard = 196;
        /// <summary><c>FrameMomentum</c> — ⭐ <c>CE-3763</c> ② (R-4446; docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5o): the speed a man keeps for a moment after he steps off
        /// a moving frame. 243 measured FREE <c>2026-12-26</c> by <c>ComponentIdCatalogueTests</c> (its FREE list) and on coordinator, behaviors, ui, zones and tutorial
        /// (backend's block 434–449 is full; 243 sits in the reserved 200–255 block).</summary>
        public const int FrameMomentum = 243;
        /// <summary>⭐ <c>CE-3613</c> (underground stage D1, terrain lane; docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a) — <c>Track</c> (a lift or a train car
        /// runs on a track: its kind, speed, dwell — from its type), <c>TrackState</c> (where the car is on it, its calls, its doors' phase) and <c>TrackCoupling</c> (a train's
        /// trailing car: its leader and how far behind). 15–17 measured production-free on backend, behaviors, ui, coordinator, aero, ship, unreal-ig and terrain
        /// <c>2026-12-22</c>; their only other uses are Fdp.ModuleHost.Tests fixtures (<c>DoubleBufferProviderTests</c>, <c>OnDemandProviderTests</c>), which never
        /// register terrain types. ⚠ No terrain block exists in this table: holes, as 324–326 were.</summary>
        public const int Track = 15, TrackState = 16, TrackCoupling = 17;
        /// <summary><c>RadioLink</c> — ⭐ CE-13077 (Drone_War §13.9b): a drone's radio, modelled by the MOTION node (walls, ground, range, jamming), read by the brain. Unmanaged, recorded, the
        /// Muscle group (dtRadioLink 272). 198 measured production-free on six lanes 2026-12-21 (only Fdp.Core.Tests' TestUnmanagedComponent fixture uses it).</summary>
        public const int RadioLink = 198;
        /// <summary><c>HullFlooding</c> — ⭐ CE-13096 (Water_And_Boats §9f, NV-10): a hull's water (0…1) and how far it has settled below its water line. Unmanaged, recorded,
        /// written by the naval mover on the hull's owner (the position replicates). 98 measured free on backend, behaviors, ui and coordinator 2026-12-22 (97 is a test struct's).</summary>
        public const int HullFlooding = 98;
        /// <summary><c>Moored</c> — ⭐ CE-5087 (terrain; docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R5…R7): a ship held at a berth, and its leaving. Unmanaged,
        /// recorded, written by the naval mover on the hull's owner. 255 measured free on every origin branch, 2026-12-25.</summary>
        public const int Moored = 255;
        /// <summary>⭐ CE-13136 / CE-13137 (aero; docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16c) — <c>RunwayLog</c>: what a plane did on runways (lift-offs, touchdowns, go-arounds with speed and point). 97 free on every lane, 2026-12-22.</summary>
        public const int RunwayLog = 97;
        /// <summary>⭐ CE-13135 (aero; the same section) — <c>FieldProcedure</c>: a plane's taxi / take-off / landing state on its motion node. 100 free on every lane, 2026-12-22.</summary>
        public const int FieldProcedure = 100;
        /// <summary><c>DroneStock</c> — ⭐ CE-13088 (Drone_War §14.10 DW-27): a drone HQ's live count of drones per type, like a weapon's ammunition. Unmanaged, recorded,
        /// the Brain group (dtDroneStock 274). 199 measured free on every origin branch 2026-12-21 (<c>ComponentIdCatalogueTests</c>).</summary>
        public const int DroneStock = 199;
        /// <summary><c>PendingStrikeGroups</c> — ⭐ CE-13088 (§14.10 DW-28 / DW-29): the strike groups a drone HQ asked to be created and is waiting for (brain-local,
        /// managed, not recorded). 241 measured free on every origin branch 2026-12-21.</summary>
        public const int PendingStrikeGroups = 241;

        /// <summary><c>LinkTraversal</c> — a body crossing an off-mesh link over time (a trench edge, a ladder, a low wall, a lift; <c>CE-13062</c>, DESIGN_Link_Traversal LT-1).
        /// 13 measured production-free on backend, behaviors, ui, coordinator, terrain and unreal-ig <c>2026-12-20</c> (the catalogue rail's FREE list + a per-branch
        /// scan); its only other use is a test struct in Fdp.ModuleHost.Tests, which never registers it.</summary>
        public const int LinkTraversal = 13;

        /// <summary><c>DroneHqLink</c> — the drone HQ a drone belongs to (a drone team post; the station its radio links to when no device flies it; <c>CE-13027</c>,
        /// docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §12.2). 14 measured production-free on backend, behaviors, ui, coordinator, terrain and unreal-ig
        /// <c>2026-12-21</c> (the catalogue rail's FREE list + a per-branch scan; the backend block 434–449 is full).</summary>
        public const int DroneHqLink = 14;

        /// <summary><c>ObstacleShape</c> — a static obstacle's box (length × width × height), the TKB's or a per-instance override
        /// (<c>CE-3136</c> P-7a O3).</summary>
        public const int ObstacleShape = 346;

        /// <summary><c>StaticObstacleBakery</c> — a node's terrain-residency handle for the obstacle bake, as a managed world singleton
        /// (<c>CE-3136</c> P-7a, R-243). Absent ⇒ this node holds no terrain, and an obstacle is acked at once.</summary>
        public const int StaticObstacleBakery = 347;

        /// <summary><c>CoverClaim</c> — the cover point a unit fighting from cover is going to / holds, so squad-mates pick other ones
        /// (<c>CE-3158</c> G5, 📄 docs/DESIGN_Peek_And_Fire.md §10.7). was 348 (census <c>2026-10-10</c>); ⚠ ui took 348/349 in parallel,
        /// so this moved to 350 at the ui merge <c>2026-10-11</c> — safe: <c>NoScenario</c>, never saved.</summary>
        public const int CoverClaim = 350;

        /// <summary><c>EntityAppearance</c> — an entity's body colour: the TKB's (<c>VisualData.ColorHex</c>) stamped at spawn, or a
        /// per-instance value saved in the scenario (<c>CE-1033</c> S5c, docs/DESIGN_Map_3D_Mode.md §3.7, M15).</summary>
        public const int EntityAppearance = 348;

        /// <summary>⛔ RETIRED by <c>CE-3228</c> (2026-10-17) — was <c>ScenarioEntityCreationRequestSource</c>, a node's LOCAL entity-creation
        /// request queue as a managed world singleton (<c>CE-1033</c> S5, R-260). A request is now an <c>EntityCreationRequest</c> on the
        /// FDP bus (docs/DESIGN_Entity_Creation_Unification.md §3.4d). ⛔ Never reuse this id.</summary>
        public const int EntityCreationRequestSource = 349;

        /// <summary><c>TurretPose</c> — a turret part's traverse and gun elevation (WL-1, docs/DESIGN_Weapon_Layers.md W-9). ⚠ 350 is
        /// taken by test-only components, so this skips to 351.</summary>
        public const int TurretPose = 351;

        /// <summary><c>WeaponTask</c> — the weapon brain's standing order to a turret (WL-2, DESIGN_Weapon_Layers W-2/W-11). Brain group.</summary>
        public const int WeaponTask = 352;

        /// <summary><c>WeaponTaskStatus</c> — the weapon muscle's report on that order (WL-2, W-3). MuscleGround group.</summary>
        public const int WeaponTaskStatus = 353;

        /// <summary><c>WeaponMuscleState</c> — the weapon muscle's own per-turret fire timing (WL-3), never sent.</summary>
        public const int WeaponMuscleState = 354;

        /// <summary><c>CombatTemperament</c> — a soldier's bravery and obedience (AQ89 B, R-269), read through <c>TemperamentOf</c> with
        /// defaults so it never reads zero; saved in the scenario by its own translator.</summary>
        public const int CombatTemperament = 355;

        /// <summary><c>Lifespan</c> — ⭐ W1 (docs/DESIGN_Visual_Effects.md §7 VE-Q, R-269 (ui)): when an entity was made (sim time) and how long
        /// it lives; <c>LifespanSystem</c> removes it after. ⚠ 355 is the backend lane's <c>CombatTemperament</c>, so this takes 356.</summary>
        public const int Lifespan = 356;

        /// <summary><c>LightweightRound</c> — ⭐ LR-2 (docs/DESIGN_Visual_Effects.md §8.5, R-271): a round replicated WITHOUT any lifecycle —
        /// EntityMaster (Lightweight) + WorldPos only, no ghost promotion, no ELM, no acks.</summary>
        public const int LightweightRound = 357;

        /// <summary><c>OperatorOrderOutcome</c> — ⭐ CE-3167 (docs/DESIGN_Entity_Control.md §7 S1): how the unit's last OPERATOR order
        /// ended (succeeded / failed / faulted), written on the brain node when the run finishes; read by <c>GET /entities/{id}/order</c>.
        /// Never saved, never sent. ⚠ 358 measured free on backend, ui and behaviors 2026-10-11.</summary>
        public const int OperatorOrderOutcome = 358;

        /// <summary><c>WeaponPosture</c> — ⭐ WL-6 (docs/DESIGN_Weapon_Layers.md W-13, R-272): the weapon brain's at ease / ready / aimed
        /// state of a unit's weapon, Brain-owned, replicated as <c>dtWeaponPosture</c> to every node, drawn by the 3-D figure.</summary>
        public const int WeaponPosture = 359;

        /// <summary><c>DesignatedTarget</c> — ⭐ CE-3170 (docs/DESIGN_Entity_Control.md §7 S2, C-5): the enemy an ATTACK order named,
        /// keyed to the run that carries it; the threat ranking's one reader (<c>SquadAssignment.TargetOf</c>) puts it first. Brain
        /// node only; never saved, never sent. ⚠ 360: ⚠ 359 was taken twice the same evening (ui's WeaponPosture, 5 min apart); backend's three moved up one at the merge, 2026-10-11.</summary>
        public const int DesignatedTarget = 360;

        /// <summary><c>OrdersOffered</c> — ⭐ CE-3169 (docs/DESIGN_Entity_Control.md §11): a managed world singleton the map pack sets on every
        /// LIVE map host; the unit menu offers Move Here · Engage · Stop only where it is set (never in a replay). Never saved, never sent.
        /// ⚠ 361 (moved from 360 at the ui merge).</summary>
        public const int OrdersOffered = 361;

        /// <summary><c>ManualDrive</c> — ⭐ CE-3173 (docs/DESIGN_Entity_Control.md §8b, M-1): an operator's motion axes for a body in
        /// <c>KinematicsMode.Manual</c>; Brain group (written by the possessing behaviour, read by the muscle). Never saved.
        /// ⚠ 362 (moved from 361 at the ui merge).</summary>
        public const int ManualDrive = 362;

        /// <summary><c>PossessedBy</c> — ⭐ CE-3172 (docs/DESIGN_Entity_Control.md §8b, C-3): WHICH STATION holds a unit (station node id, mode,
        /// epoch); Brain group, the one writer is <c>PossessionSystem</c>. Never saved. ⚠ 363 measured free on backend, ui and behaviors
        /// 2026-10-11 (after the ui merge).</summary>
        public const int PossessedBy = 363;

        /// <summary><c>OperatorInput</c> — ⭐ CE-3172 (§8b, M-6): the possessing station's newest control frame, on the brain only (the
        /// <c>OperatorControl</c> behaviour reads it). Never saved, never sent. ⚠ 364 measured free 2026-10-11.</summary>
        public const int OperatorInput = 364;

        /// <summary><c>WeaponAmmo</c> — ⭐ CE-3174 (docs/DESIGN_Entity_Control.md §8d, C-7): a unit's ammunition per mount, mirrored on the
        /// brain from its WeaponState(s) and replicated (dtWeaponAmmo), so a HUD on any station can show it. Never saved.
        /// ⚠ 365 measured free on backend, ui and behaviors 2026-10-11.</summary>
        public const int WeaponAmmo = 365;

        /// <summary>⭐ <c>CE-3110</c> I-2c (R-271) — <c>OpenPassengerCabin</c>: a vehicle TYPE whose passengers are seen and hit (a
        /// door-less helicopter, a pickup bed); absent = enclosed. 📄 docs/DESIGN_Entity_Interactions.md §7.2a.</summary>
        public const int OpenPassengerCabin = 366;

        /// <summary><c>IOrderForm</c> — ⭐ CE-2148 (docs/DESIGN_Orders_Params_Entity_Classes.md §13.11, P5-d): the station's order form, a
        /// managed world singleton the ui lane registers (P5b); the unit menu and the RTS tool open an order they cannot complete in it.
        /// Never saved, never sent. ⚠ 367 measured free on backend, ui and behaviors 2026-10-13.</summary>
        public const int IOrderForm = 367;

        /// <summary><c>OrderDesignations</c> — ⭐ CE-2149 (docs/DESIGN_Orders_Params_Entity_Classes.md §13.3, F7 stage 1): the station's standing
        /// target / point / route / sector per unit, a managed world singleton read only by an operator's order draft. Never saved, never
        /// sent. ⚠ 368 measured free on backend, ui and behaviors 2026-10-13.</summary>
        public const int OrderDesignations = 368;

        /// <summary><c>CarrierSeats</c> — ⭐ CE-2151 (R-274 / R-2009, docs/DESIGN_Entity_Interactions.md §7.4): the seats a carrier TYPE declares
        /// (TKB <c>Gen.Carrier</c>), stamped beside its <c>PassengerBuffer</c> on every node at spawn. ⚠ 369 measured free on backend, ui and
        /// behaviors 2026-10-13.</summary>
        public const int CarrierSeats = 369;

        /// <summary><c>InjuryThresholds</c> — ⭐ CE-2155 (R-263 D1 / R-2011, docs/DESIGN_Injury_States.md): the health fractions where a TYPE
        /// becomes wounded and incapacitated, and how fast it bleeds out (TKB <c>Gen.Injury</c>), stamped on every node at spawn. ⚠ 370
        /// measured free on backend, ui and behaviors 2026-10-13.</summary>
        public const int InjuryThresholds = 370;

        /// <summary><c>PersonCarrier</c> — ⭐ CE-2152 (R-274 C / R-2011, docs/DESIGN_Entity_Interactions.md §7.4.8): a person TYPE that carries or
        /// drags a casualty (TKB <c>Gen.Carrier.Person</c>) — its speed factors and offsets, stamped on every node at spawn. ⚠ 371 measured free
        /// on backend, ui and behaviors 2026-10-13.</summary>
        public const int PersonCarrier = 371;

        /// <summary><c>SquadDrillTrace</c> (managed) — ⭐ CE-2157 (O-a, docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §7.8.1): on a
        /// commander, what its squad drill is doing (phase, history, orders, gates, care) for the debug route. Transient. ⚠ 372 measured free
        /// on backend, ui and behaviors 2026-10-13.</summary>
        public const int SquadDrillTrace = 372;

        /// <summary><c>AmmoLoadout</c> — ⭐ M8 (D-I, docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md §2): the rounds a mount carries
        /// by type, the loaded one and the switch running; on the mount entity, Brain. ⚠ 373 measured free on backend, ui and behaviors
        /// 2026-10-14.</summary>
        public const int AmmoLoadout = 373;

        /// <summary><c>GuidedRound</c> — ⭐ M4 (D-D, DESIGN_Missiles_And_Ammo §3): a guided round's guidance, target, phase and lifetime; Muscle-local,
        /// beside its BallisticProjectile. ⚠ 374 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int GuidedRound = 374;

        /// <summary><c>Locomotion</c> — ⭐ CE-2168 (Motion Domains MD-A): how a body moves (its <c>LocomotionClass</c>), from the TKB's
        /// <c>Gen.Locomotion</c>; every node. ⚠ 375 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int Locomotion = 375;

        /// <summary><c>FlightParams</c> — ⭐ M7 (DESIGN_FPV_Drone §2): a flyer's speed, climb, turn, endurance and contact radius, from the TKB's
        /// <c>Gen.Flight</c>; every node. ⚠ 376 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int FlightParams = 376;

        /// <summary><c>FlightState</c> — ⭐ M7: a flyer's airborne flag and vertical speed, written by its motion model on the Muscle.
        /// ⚠ 377 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int FlightState = 377;

        /// <summary><c>AirPath</c> (managed) — ⭐ Air Ops slice 2 (DESIGN_Air_Operations §5): an aircraft's route, compiled on the Muscle
        /// (rounded corners, heights over the terrain, its stops) and its follow state. Muscle-local, never saved or replicated.
        /// ⚠ 378 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int AirPath = 378;

        /// <summary><c>WeaponSystemParams</c> — ⭐ Weapon systems WS-1 (DESIGN_Weapon_Systems §3): how a weapon-system entity is handled, from
        /// the TKB's <c>Gen.WeaponSystem</c>; every node, never saved or replicated. ⚠ 379 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int WeaponSystemParams = 379;

        /// <summary><c>WeaponSystemState</c> — ⭐ WS-1: a weapon system's deploy state (Stowed · Deploying · Deployed · Packing), written by
        /// its owner, replicated (<c>dtWeaponSystemState</c>), saved. ⚠ 380 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int WeaponSystemState = 380;

        /// <summary><c>Mountable</c> — ⭐ Capability components C1 (docs/DESIGN_Capability_Components.md §4.1, CC-1): the ITEM facts (what it mounts on, how many carry it,
        /// how it slows the carrier) split out of <c>WeaponSystemParams</c>; every node, never saved or replicated. ⚠ 218 is a toolkit hole, listed FREE by
        /// <c>ComponentIdCatalogueTests</c> on coordinator 2026-11-27 (the lane blocks 476–495 are full; 108 is the convoy lane's, R-4282).</summary>
        public const int Mountable = 218;

        /// <summary><c>DeviceInfo</c> — ⭐ Simulated devices S1a (docs/designs/devices/DESIGN_Simulated_Devices.md §3.1): the device marker + the behaviour it
        /// runs. ⚠ 219 is a toolkit hole listed FREE by <c>ComponentIdCatalogueTests</c> on coordinator 2026-11-27 (the lane blocks are full).</summary>
        public const int DeviceInfo = 219;

        /// <summary><c>DeviceInput</c> — ⭐ Simulated devices S1b-2: the newest frame a device took. ⚠ 228, a toolkit hole listed FREE by <c>ComponentIdCatalogueTests</c> (2026-11-27).</summary>
        public const int DeviceInput = 228;

        /// <summary><c>DevicePose</c> — ⭐ Simulated devices S1b-3: a device's orientation and offset relative to where it is carried / mounted. ⚠ 229, a toolkit hole listed FREE (2026-11-27).</summary>
        public const int DevicePose = 229;
        /// <summary><c>DeviceSensor</c> — ⭐ CE-11081: a device optic's sensor mode (eye · night vision · thermal), only on a device whose type has modes. ⚠ 107: production-free by ComponentIdCatalogueTests (2026-11-30) and unused as a production id on every lane; its only other use is a test struct in Fdp.ModuleHost.Tests (never registers toolkit or Hrot types).</summary>
        public const int DeviceSensor = 107;

        /// <summary><c>LaserPointing</c> — ⭐ Simulated devices S1c (§3.8 LS-14): whether a device's laser is on, its band, power, direction (device frame) and request seq. ⚠ 231, a toolkit hole listed FREE (2026-11-27).</summary>
        public const int LaserPointing = 231;

        /// <summary><c>LaserSpot</c> — ⭐ S1c (§3.8 LS-14): where the laser lands — up to 4 points, each with its range, strength and the entity hit; written by the muscle only. ⚠ 232, FREE (2026-11-27).</summary>
        public const int LaserSpot = 232;

        /// <summary><c>DevicePanel</c> — ⭐ S1c (§3.7 D-28): a device's generic panel outputs (lamps, blinks, 16 values, 4 text lines), written on change. ⚠ 233, FREE (2026-11-27).</summary>
        public const int DevicePanel = 233;

        /// <summary><c>DroneBattery</c> — ⭐ Simulated devices SD-S2b (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-108): a drone's ONE battery state (the
        /// fraction left), drained airborne by <c>DroneBatterySystem</c> (brain group), frozen in pause. ⚠ 234, a toolkit hole listed FREE by <c>ComponentIdCatalogueTests</c> (2026-11-28).</summary>
        public const int DroneBattery = 234;

        /// <summary><c>ControlledEntities</c> — ⭐ Simulated devices SD-S2c (DESIGN_Simulated_Devices §3.13f D-147, §3.13c D-105): what a DEVICE commands (a drone, up to four
        /// weapons) — authored on the device; the one pairing. ⚠ 327 — listed FREE by <c>ComponentIdCatalogueTests</c> AND used by no test fixture (2026-11-28; 235 was a fixture's — <c>NetworkSpawningLifecycleTests</c> collided on 241).</summary>
        public const int ControlledEntities = 327;

        /// <summary><c>RemoteControl</c> — ⭐ SD-S2c (§3.13c D-104): the drone ground station's command on ITSELF (mode, the four sticks, the gimbal, seq), read by the
        /// paired drone's own brain. ⚠ 328 — listed FREE AND used by no test fixture (2026-11-28; 236 collided with a fixture).</summary>
        public const int RemoteControl = 328;
        /// <summary><c>DriveControl</c> — ⭐ CE-4748 (training stations §21 E-63): the DRIVER DEVICE's command on ITSELF (throttle, steer, brake, clutch, gear, the dashboard,
        /// whether it is operated), read by the cabin vehicle's own brain (<c>CabinVehicle</c>). ⭐ 293 is the first of the run 293–299 the training stages 5 / 6 / 8 take
        /// (measured FREE by <c>ComponentIdCatalogueTests</c> on `exp/agg-backend` 2026-11-29; the lane blocks are full): TraineeOf · ReplicaOf · DeviceParams · CabinOf ·
        /// DeviceInputBinding follow.</summary>
        public const int DriveControl = 293;
        /// <summary><c>TraineeOf</c> — ⭐ CE-4732 (training stations §19 TST-4): whose man this is (trainee key, check-in, site, run), stamped by the deploy server at
        /// creation. 294, the second of the training run 293–299.</summary>
        public const int TraineeOf = 294;
        /// <summary><c>ReplicaOf</c> — ⭐ CE-4734 (training stations E-31): which physical replica a device serves, written at its creation. 295 (the training run).</summary>
        public const int ReplicaOf = 295;
        /// <summary><c>DeviceParams</c> — ⭐ CE-4735 (training stations §16 E-45): a device's params JSON (managed, init-only, set at creation); its behaviour starts with it. 296.</summary>
        public const int DeviceParams = 296;
        /// <summary><c>DeviceInputBinding</c> — ⭐ CE-4737 (training stations §19 TST-16): which replica feeds a replica-served device and whether its feed is heard
        /// (<i>no signal</i>), written by the device on itself, on a change only. Recorded. 297.</summary>
        public const int DeviceInputBinding = 297;
        /// <summary><c>CabinOf</c> — ⭐ CE-4750 (training stations §19 TST-9): the cabin a vehicle serves for the run; the vehicle is found by it. 298. ⚠ A test struct of
        /// <c>Fdp.Toolkits.Tests</c>' ReplayBrowser harness also sits on 298 (CE-3509) — that project must not register this type.</summary>
        public const int CabinOf = 298;
        /// <summary><c>CabinPosition</c> — ⭐ CE-4750 (TST-10, E-67): the station controlling a cabin position's seated man (control without a body). 299. ⚠ CE-3509 as for 298.</summary>
        public const int CabinPosition = 299;

        /// <summary><c>DroneLink</c> — ⭐ SD-S2c (§3.13c D-106): a remotely piloted drone's link (quality, jammed, lost) and its pilot phase, written by the drone on
        /// itself. ⚠ 329 — listed FREE AND used by no test fixture (2026-11-28; 241 collided with a fixture).</summary>
        public const int DroneLink = 329;

        /// <summary><c>DeviceView</c> — ⭐ SD-S2c (§3.13c D-109): the entity a view bound to the device films through (the drone's camera), its mode and pitch;
        /// written by the device on itself. ⚠ 398 — listed FREE AND used by no test fixture (2026-11-28; 242 collided with a fixture).</summary>
        public const int DeviceView = 398;

        /// <summary><c>FireControl</c> - Simulated devices SD-S4 (DESIGN_Simulated_Devices sec 3.13b D-76 / D-87, grown by sec 3.13f D-151 and sec 3.13g): what a fire-control device asks of
        /// its weapon (ready, launch seq, the guide line, the stick, the view request, the lay, the lock) - written by the device on ITSELF, read by the weapon's controller and the
        /// muscle. NOTE: 289 - listed FREE AND used by no test fixture (2026-11-28; 322 collided with <c>ParallelSyncTests</c>).</summary>
        public const int FireControl = 289;

        /// <summary><c>WeaponDeviceAim</c> — ⭐ SD-S7 R-1 (CE-4783; DESIGN_Simulated_Devices §3.13g D-186 / D-196): a RIFLE DEVICE's trigger state on ITSELF (the press count,
        /// the held trigger, the MODE lever, its steadiness), read by the man's brain (<c>OperatorControlBehavior</c>) which fires HIS weapon. ⭐ 108 — listed FREE by
        /// <c>ComponentIdCatalogueTests</c> AND used by no <c>[ComponentId]</c> fixture anywhere (2026-11-30). ⚠ Not 280 (first taken): 280 is a SimHost test fixture's
        /// (<c>EditLoadClusterOpHandlerTests</c>) and the rifle rails register both ⇒ "Component ID collision" by test order.</summary>
        public const int WeaponDeviceAim = 108;

        /// <summary><c>OperatorWeaponOrders</c> — ⭐ CE-3511 (training §22 RW-7, §22.6 R-3): the reload and ammo-switch ORDERS an operator's brain gives the weapon he fires
        /// (monotonic counts on HIMSELF), and the counts his weapon task has APPLIED. ⭐ 176 — FREE by <c>ComponentIdCatalogueTests</c> (2026-12-01); its one
        /// fixture (<c>EntityLifecycleTests.NetIdentity</c>) is in <c>Fdp.Core.Tests</c>, which never loads the combat code. ⚠ Not 319: <c>MinefieldStrikes</c> holds it
        /// (declared in a multi-constant line a text scan missed — ask the catalogue test, never a grep).</summary>
        public const int OperatorWeaponOrders = 176;

        /// <summary><c>GuidedFlight</c> - SD-S4 (sec 3.13b D-88): the flight of the round a fire-control device launched, written ON THE DEVICE by the MUSCLE (the launch echo, the round,
        /// whether it flies). NOTE: 459 - listed FREE AND used by no test fixture (2026-11-28; 457 / 458 are fixtures').</summary>
        public const int GuidedFlight = 459;
        /// <summary>⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16, backend, <c>2026-12-02</c>) — the marksmanship record's three components. ⚠ <b>9, 10, 11</b>: the backend block 434–449 is FULL and 457 / 458 are test fixtures'
        /// (the traffic hole); the catalogue test (<c>ComponentIdCatalogueTests</c>) printed 9 10 11 free in 0–495 and their only other users are <c>Fdp.Core.Tests</c> fixtures (<c>FlightRecorderSchemaTests</c>) that never load the combat code.
        /// <c>AimHistory</c> — a rifle device's last 8 aim samples (its own entity; recorded, never saved).</summary>
        public const int AimHistory = 9;

        /// <summary><c>ScoringTarget</c> — B-3: the tag a type with a scoring face (<c>ScoringFaceDto</c> or the archery shorthand) gets at creation: the faces <c>AimedShotSystem</c> searches.</summary>
        public const int ScoringTarget = 10;

        /// <summary><c>AimedShot</c> — B-3: one entity per round fired at or striking a scoring face (recorded, never saved into a scenario).</summary>
        public const int AimedShot = 11;

        /// <summary><c>FigureScoring</c> — E-1 (CE-4809; marksmanship §22 EF-5): the points a hit on a FIGURE scores by part class (head · torso · limb), authored in a scenario. ⚠ 106: the catalogue test
        /// (<c>ComponentIdCatalogueTests</c>, `2026-12-03`) listed it free; its only other user is a <c>Fdp.ModuleHost.Tests</c> engine fixture (<c>DynCompGamma</c>, <c>DynamicModuleTests</c>), a project that registers no production component.</summary>
        public const int FigureScoring = 106;

        /// <summary>⛔ RETIRED (§24 EO-4, CE-4809, `2026-12-03`) — never reuse 105. Was <c>FigureExposure</c> (E-2: when the trainee first saw a figure, a component ON the figure — it died with him); its value moved onto <see cref="EngagementFigure"/>.</summary>
        public const int RetiredFigureExposure = 105;

        /// <summary><c>EngagementFigure</c> — §24 EO-3 (CE-4809; marksmanship design): one row per figure of a trainee's lane on an entity of its own (name, site, no-shoot, first seen, down), so it outlives the course (recorded, never saved into a scenario). ⚠ 104: free in the catalogue test (`2026-12-03`); its only other user is the engine fixture
        /// <c>DynCompAlpha</c> (<c>Fdp.ModuleHost.Tests</c>, which registers no production component).</summary>
        public const int EngagementFigure = 104;

        /// <summary><c>TargetMechanism</c> — B-4 (CE-4802; marksmanship §17): a pop-up target's AUTHORED schedule and state (Up, Exposure, UpSince, Rise[8], Hold[8]). ⚠ 12: the catalogue test prints 9 … 19 free; its only other user is a <c>Fdp.Core.Tests</c> fixture (<c>FlightRecorderSchemaTests</c>) that never loads the combat code.</summary>
        public const int TargetMechanism = 12;

        /// <summary><c>CourseDefinition</c> — CH-2 (CE-4803; marksmanship §19 CH2-1): a COURSE's schedule, authored once on the course controller (a managed immutable record: the rows with their target, timing and group, the shuffle and its seed). ⚠ 174 — listed FREE AND used only by a Fdp.Core.Tests fixture (which loads no toolkit components), 2026-12-02.</summary>
        public const int CourseDefinition = 174;

        /// <summary><c>CourseProgress</c> — CH-2 (CE-4803; §19 CH2-1): where a course stands (the shuffled order, the active row, each row's state, Done), unmanaged and recorded. ⚠ 175 — as 174.</summary>
        public const int CourseProgress = 175;

        /// <summary><c>DeviceLinks</c> — ⭐ Simulated devices SD-S5b (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13d D-119): the devices a device SENDS to
        /// (its peers — an address, scenario-authored). ⚠ 318 — listed FREE AND used by no test fixture (2026-11-28; 235 collided with a fixture, as the drone station's did).</summary>
        public const int DeviceLinks = 235;   // NOTE: was 318 = Minefield's (the registry threw "Component ID collision" on every world): 235 as origin/coordinator took it (2026-11-28)

        /// <summary><c>DeviceInbox</c> — ⭐ SD-S5b (D-119): the newest two <c>DeviceMessageEvent</c>s addressed to a device, filed by the device tick's serial ingest.
        /// ⚠ 236, a toolkit hole listed FREE by <c>ComponentIdCatalogueTests</c> (2026-11-28).</summary>
        public const int DeviceInbox = 236;

        /// <summary><c>CarrierStations</c> — ⭐ WS-1: a host type's STATION seats (what each accepts, who operates it, its arc and place), from
        /// <c>Gen.Carrier</c>; every node, never saved or replicated. ⚠ 381 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int CarrierStations = 381;

        /// <summary><c>SeatPresetsFilled</c> — ⭐ WS-4 (W-I): a host whose seat presets (<c>SeatDto.StartWith</c>) were filled; saved, so a
        /// scenario load never fills them again. ⚠ 382 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int SeatPresetsFilled = 382;

        /// <summary><c>PresetSeatIntent</c> — ⭐ WS-4 (W-I): a preset passenger's seat on its host, until it is boarded; transient, the
        /// creating node only. ⚠ 383 measured free on backend, ui and behaviors 2026-10-14.</summary>
        public const int PresetSeatIntent = 383;

        /// <summary><c>IsAssistingTag</c> — ⭐ team carry T-a (R-2017): the second man of a team carry (a stretcher, a two-man weapon), derived
        /// on every node from the carrier's <c>PassengerBuffer.Assistant</c>, like <c>IsEmbarkedTag</c>; never saved. ⚠ 384 measured free on
        /// backend, ui and behaviors 2026-10-14.</summary>
        public const int IsAssistingTag = 384;

        /// <summary><c>RecentDetonations</c> — ⭐ CE-2176 IF-3 (DESIGN_Indirect_Fire §3.8): the last bursts a node saw, a managed singleton a
        /// fire-mission observer reads (a recorded world singleton, CE-3117 style); node-local, never saved or replicated. ⚠ 385 measured free on backend, ui and behaviors 2026-10-15.</summary>
        public const int RecentDetonations = 385;

        /// <summary><c>Decoy</c> — ⭐ CE-2188 (DESIGN_Missiles_And_Ammo §3c, AD3): a flare or a chaff cloud an aircraft dispensed; a
        /// homing round may take it as its target. SimHost-local, lives seconds; never saved. ⚠ 386–388 measured free on backend, ui
        /// and behaviors 2026-10-15.</summary>
        public const int Decoy = 386;

        /// <summary>⛔ <b>RESERVED — <c>CountermeasureState</c> was retired by BS-1 §5.4c (2026-10-15)</b>: the flares and chaff are the
        /// dispenser mount's rounds, counted on the brain like every round. ⚠ Do NOT reuse 387.</summary>
        public const int CountermeasureState = 387;

        /// <summary><c>MissileWarning</c> — ⭐ CE-2189 (§3c, AD4): the last missile launched at this aircraft, as its BRAIN was warned
        /// (bearing, seeker kind, time to impact). Written on the brain node; never saved.</summary>
        public const int MissileWarning = 388;

        /// <summary><c>EffectFlight</c> — ⭐ CE-1115 (Hrot docs/DESIGN_Visual_Effects.md §9): the release a moving effect (a decoy flare, a
        /// chaff cloud) follows — origin, velocity, sink, sim time; every map host, recorded, never saved. ⚠ 389 measured free on backend,
        /// ui and behaviors 2026-10-15.</summary>
        public const int EffectFlight = 389;

        /// <summary><c>PartDamage</c> — ⭐ CE-3210 (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-6): the damage level per
        /// body part (a man's wounds, S2 a vehicle's compartments); the Health owner writes it, Brain group. ⚠ 390 measured free on backend,
        /// ui and behaviors 2026-10-16.</summary>
        public const int PartDamage = 390;

        /// <summary><c>HitMarks</c> — ⭐ CE-3210 (HL-8): a ring of where rounds struck a body (part-local), written by the Muscle, every node
        /// draws it; never saved. ⚠ 391 measured free 2026-10-16.</summary>
        public const int HitMarks = 391;

        /// <summary><c>Descent</c> — ⭐ airborne insertion B-1 (docs/designs/airborne/DESIGN_Airborne_Insertion.md D-1): a body coming down a
        /// rope or under a canopy — present ⇒ its class is Rope / Parachute on every node; Muscle group (it moves with the position). ⚠ 392
        /// measured free on backend, ui and behaviors 2026-10-16.</summary>
        public const int Descent = 392;

        /// <summary>⛔ <b>RESERVED — the <c>Wind</c> world singleton (airborne insertion D-6) was RETIRED by CE-3216 W-5 (2026-10-16)</b>:
        /// the wind is <c>Fdp.Toolkit.Weather.WeatherField.WindAt</c> (regional, a profile with height). ⚠ Do NOT reuse 393.</summary>
        public const int Wind = 393;

        /// <summary><c>ScenarioClock</c> — ⭐ CE-3216 S1-0 (docs/designs/weather/DESIGN_Weather_And_Time.md W-4, W-8): the scenario's
        /// authored start time (UTC ticks at sim time 0), on the positionless World Environment entity; saved as authored, replicated
        /// (<c>dtScenarioClock</c>, Brain group). ⚠ 394 measured free on backend, ui and behaviors 2026-10-16.</summary>
        public const int ScenarioClock = 394;

        /// <summary><c>WeatherConditions</c> — ⭐ CE-3216 S1 (DESIGN_Weather_And_Time.md §1, W-0…W-3): AUTHORED weather — the global weather on
        /// the World Environment, a regional one on a Weather Region; saved as authored, replicated (<c>dtWeather</c>, Brain group).
        /// ⚠ 395 measured free on backend, ui and behaviors 2026-10-16.</summary>
        public const int WeatherConditions = 395;

        /// <summary><c>OperatorUseStatus</c> — ⭐ CE-1153 (docs/DESIGN_Entity_Control.md §8h.6): the brain's verdict on the operator's last USE
        /// press {UseSeq, ActionId, Outcome, Reason}, on the possessed unit, Brain group, replicated as <c>dtOperatorUseStatus</c> (141) so the
        /// station's HUD on another node reads it.</summary>
        public const int OperatorUseStatus = 396;

        /// <summary><c>EffectState</c> — ⭐ CE-3219 (civilians B-1, CV-6; docs/DESIGN_Civilians_And_Crowd_Control.md §7.3): a person's stored
        /// non-lethal effects (stunned / irritated / knocked down until), Brain group beside Health, replicated as <c>dtEffectState</c> (142).</summary>
        public const int EffectState = 397;

        // ⛔ 398 BURNED (CE-4628 §10c): the <c>Gesture</c> component (CE-3224) was folded into <c>Demeanour</c> (435) — its <c>Kind</c>; a stale recording skips it. Never reuse.

        /// <summary><c>CivilianState</c> — ⭐ CE-2235 (civilians CIV-1, CV-3; docs/DESIGN_Civilians_And_Crowd_Control.md §5d): a civilian's
        /// fear, anger, hidden attitude and current mode, BRAIN-LOCAL on the node that runs his <c>CivilianHsm</c> (never replicated, never
        /// saved). ⚠ 399 measured free on backend, ui and behaviors 2026-10-17.</summary>
        public const int CivilianState = 399;

        /// <summary><c>Crowd</c> — ⭐ CE-2237 (civilians CIV-3, CV-5; docs/DESIGN_Civilians_And_Crowd_Control.md §5f): one crowd of civilians
        /// (members, mean fear and anger, focus), a bodiless BRAIN-LOCAL entity on the node that runs its members' brains (never replicated,
        /// never saved). ⚠ 400 measured free on backend, ui and behaviors 2026-10-17.</summary>
        public const int Crowd = 400;

        /// <summary><c>AreaEffectCloud</c> — ⭐ CE-3219 part 3 (civilians B-1, R-3014; docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b): a
        /// tear-gas or smoke cloud — a replicated entity its creator owns, drifting on the wind; replicated as <c>dtAreaEffectCloud</c> (144).
        /// ⚠ 401, not 399: behaviors' <c>CivilianState</c> took 399 first (pushed), and 400 is behaviors' <c>Crowd</c> (test-only components in Fdp.Core.Tests also use 400 — their own registry).</summary>
        public const int AreaEffectCloud = 401;

        /// <summary><c>HeldFuze</c> — ⭐ CE-3235 (civilians B-13, AW-9; docs/DESIGN_Civilians_And_Crowd_Control.md §7.10 PU-6): a LIVE round in a
        /// man's hands and the fuze it has left — on the man, on his brain's node (never replicated, never saved). ⚠ 402 measured free on
        /// backend, ui and behaviors 2026-10-17.</summary>
        public const int HeldFuze = 402;

        /// <summary><c>LaidDownWeapons</c> — ⭐ CE-3232 (civilians B-10, AW-5; docs/DESIGN_Civilians_And_Crowd_Control.md §7.11 LD-1): which of a
        /// man's built-in mounts he has LAID DOWN (bit i = mount i) — on the man, on his brain's node; every other node reads the bit from
        /// <c>WeaponAmmo</c>. ⚠ 403 measured free on backend, ui, behaviors and coordinator 2026-10-17.</summary>
        public const int LaidDownWeapons = 403;

        /// <summary><c>HostileAct</c> — ⭐ CE-3238 (civilians B-16, AW-22; docs/DESIGN_Civilians_And_Crowd_Control.md §7.16 HA-1): a man's hostile
        /// act — when he first committed one and the gravest kind so far; Brain group, replicated as <c>dtHostileAct</c> (145). ⚠ 404 measured
        /// free on backend, ui, behaviors and coordinator 2026-10-17.</summary>
        public const int HostileAct = 404;

        /// <summary><c>FightingPositionOccupant</c> — ⭐ CE-13010 (MF-1 B-3, FP-3; docs/designs/modern-front/DESIGN_Fighting_Position.md): the man is IN a fighting position —
        /// its point, the lip he faces, its depth, its kind; written by the muscle, replicated, recorded (R-4405: the brain's only view of a hole). ⚠ 195 measured
        /// production-free on backend, behaviors, ui, coordinator, unreal-ig, terrain, convoy, main, missile-training and dynamic-terrain `2026-12-17` (only
        /// <c>Fdp.Core.Tests</c>' own <c>SingletonTests</c> struct sits on it — test-exempt: that suite never loads the toolkit type); the backend block 434–449 is full.</summary>
        public const int FightingPositionOccupant = 195;
        /// <summary><c>KnownCombatantList</c> — ⭐ CE-2238 part 4 (AW-22; docs/DESIGN_Civilians_And_Crowd_Control.md §5h.6 KC-1, as revised): the
        /// civilians a unit SAW commit a lethal act — brain-local, never saved, its own component so the memory's copy-and-write-back cannot
        /// erase it. ⚠ 405 measured free on backend, ui and behaviors 2026-10-17.</summary>
        public const int KnownCombatantList = 405;
        /// <summary><c>WarningLog</c> — ⭐ CE-2239 part 3 (B2; docs/DESIGN_Civilians_And_Crowd_Control.md §5k EL-3): the men a police unit has
        /// WARNED and when — brain-local on the warner, never saved. ⚠ 406 measured free on backend, ui and behaviors 2026-10-17.</summary>
        public const int WarningLog = 406;
        /// <summary><c>CommandPicture</c> — ⭐ CE-2291 CC-A (R-2043; docs/designs/group-maneuvers/DESIGN_Command_Chain_Example.md §6): what a
        /// commander's subordinates REPORTED — elements, each subordinate's row, open requests; brain-local, never saved. ⚠ 407–409 measured
        /// free on backend, ui, coordinator and behaviors 2026-10-19.</summary>
        public const int CommandPicture = 407;
        /// <summary><c>ReportingRequirements</c> — ⭐ CE-2291 CC-A (CC-2): the EXTRA reporting a superior asked of this commander (the ROE twin).</summary>
        public const int ReportingRequirements = 408;
        /// <summary><c>ReportOutbox</c> — ⭐ CE-2291 CC-A: the reports this commander has queued to send up, its sequence and posture.</summary>
        public const int ReportOutbox = 409;
        /// <summary>⭐ <c>CE-3249</c> (backend) — <c>WorldSurveyRequest</c> (managed): what a WorldSurvey sensor asks (the brain's child and the
        /// solver's carrier). 📄 docs/DESIGN_World_Survey_Sensor.md. ⚠ Moved from 407–409 (taken by
        /// behaviors' CE-2291 at the merge); 410–413 measured free on backend, ui, coordinator and behaviors 2026-10-18.</summary>
        public const int WorldSurveyRequest = 410;
        /// <summary>⭐ <c>CE-3249</c> (backend) — <c>WorldSurveyStatus</c>: when a survey was last answered, its content version and hash.</summary>
        public const int WorldSurveyStatus = 411;
        /// <summary>⭐ <c>CE-3249</c> (backend) — <c>WorldSurveyAnswer</c> (managed): the survey's latest answer on the brain.</summary>
        public const int WorldSurveyAnswer = 412;
        /// <summary>⭐ <c>CE-3252</c> (backend, LD-1 / LD-2) — <c>LookState</c>: where a person looks (the wanted look, the head turn),
        /// Muscle group, replicated as <c>dtLookState</c> (147). 📄 docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md §3.2a.
        /// ⚠ 413 measured free on backend, ui, coordinator and behaviors 2026-10-18.</summary>
        public const int LookState = 413;
        /// <summary>⭐ <c>CE-3256</c> (backend, BR-4) — <c>Custody</c>: a man detained / restrained / searched, Brain group, replicated as
        /// <c>dtCustody</c> (148). 📄 docs/DESIGN_Entity_Interactions.md §7.6. ⚠ 414 measured free on backend, ui, coordinator, behaviors 2026-10-19.</summary>
        public const int Custody = 414;
        /// <summary>⭐ <c>CE-2273</c> (behaviors, DA-A) — <c>CombatProficiency</c>: what a soldier CAN do (authored · unit · type default),
        /// read through <c>ProficiencyOf</c> only. 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §8a.
        /// ⚠ 415: 414 was taken in parallel by backend's Custody (CE-3256) — 415 measured free on every lane 2026-10-19.</summary>
        public const int CombatProficiency = 415;

        /// <summary>⭐ <c>CE-3257</c> (backend, BR-5) — <c>Lean</c>: a man leaning round a corner (left / right), Brain group, replicated as
        /// <c>dtLean</c> (149). 📄 docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md §13. ⚠ 416: backend first took 415 the
        /// same day behaviors' CombatProficiency (CE-2273) did; backend merged second and moved (a runtime id, NoScenario — nothing persisted).
        /// 416 measured free on backend, ui, coordinator, behaviors 2026-10-19. ⚠ FINAL: behaviors' EngagementArea also took 416 and both
        /// lanes then moved at once (backend Lean → 417, behaviors EngagementArea → 417); backend adopted behaviors' resolution — Lean 416.
        /// ⛔⛔ CONVERGED (2026-10-19, backend merging behaviors a43b4bd3c): Lean = 416, EngagementArea = 417 on BOTH lanes — the values
        /// behaviors declared final. KEEP them; a later id goes in a lane block (NOTE_Backend_To_All_Lanes_Component_Id_Space.md).</summary>
        public const int Lean = 416;
        /// <summary>⭐ <c>CE-2282</c> (behaviors, DA-L) — <c>EngagementArea</c>: a man's or a commander's sector (Allow, NoFire), read
        /// through <c>EngagementAreas</c> only. 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §13c.
        /// ⚠ 417: 416 was taken in parallel by backend's Lean (CE-3257); behaviors merged second and moved (runtime id, NoScenario) — 417 measured free on every lane 2026-10-19.</summary>
        public const int EngagementArea = 417;

        /// <summary>⭐ <c>CE-2319</c> / <c>CE-2320</c> (behaviors, AQ96) — <c>UnderFireMove</c>: a soldier's move under fire, kept honest after it
        /// is issued (the gait re-picked, the rush speed, the drop and the rise); brain-local, NoScenario. ⭐ The first id of behaviors' block
        /// 418–433 (R-2056), measured free on backend, ui and coordinator 2026-10-20. 📄 docs/blueprints/Architect_Question_96_Movement_Under_Fire.md.</summary>
        public const int UnderFireMove = 418;

        /// <summary>⭐ <c>CE-2324</c> (behaviors) — <c>MapGraphic</c>: a map graphic (a route, an area, a fire line, a weather region, a stone
        /// source) is not a body — never sensed, found, targeted or hit (<c>PhysicalPresence</c>). Stamped from the TKB on every node, like
        /// <c>UnitEntity</c>; NoScenario, never sent. Behaviors' block 418–433 (R-2056). 📄 docs/DESIGN_Entity_Interactions.md §7.2c.</summary>
        public const int MapGraphic = 419;

        /// <summary>⭐ <c>CE-2368</c> (behaviors, AQ103, R-2074) — <c>Restless</c>: a stationary person's idle life (where he settled, when he
        /// next shifts, the move it wrote); brain-local, NoScenario. Behaviors' block 418–433 (R-2056), measured free on backend, ui and
        /// coordinator 2026-10-24. 📄 docs/blueprints/Architect_Question_103_Idle_Life.md.</summary>
        public const int Restless = 420;
        /// <summary><c>Stress</c> — <c>CE-2270</c> TS-B (R-2034, behaviors): a combatant's live stress 0–1 and his break, kept by
        /// <c>StressSystem</c> on the brain node; brain-local (NoScenario, never sent).</summary>
        public const int Stress = 421;
        /// <summary>⭐ <c>CE-2371</c> (behaviors, AQ104 D, R-2079) — <c>Alerted</c>: the enemies a man must not forget until they are down
        /// (short leases his task renews); brain-local, NoScenario. Behaviors' block 418–433 (R-2056), measured free on backend, ui and
        /// coordinator 2026-10-25. 📄 docs/blueprints/Architect_Question_104_Area_And_Building_Combat.md §4 D.</summary>
        public const int Alerted = 422;

        /// <summary>⭐ <c>CE-2375</c> (behaviors, AQ104 A-1, R-2081) — <c>PendingUnitCommand</c>: a lone man waiting for the squad his area order
        /// asked to be created; brain-local, managed, NoScenario. Behaviors' block 418–433 (R-2056).</summary>
        public const int PendingUnitCommand = 423;

        /// <summary>⭐ <c>CE-2372</c> (behaviors, AQ105 E) — <c>CalloutState</c>: a man's last call and the edges his calls watch (reload,
        /// grenades, contacts); brain-local, NoScenario. Behaviors' block 418–433 (R-2056).</summary>
        public const int CalloutState = 424;

        /// <summary>⭐ rules S1-a (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.8) — <c>ObjectiveStatus</c>: an objective / measure / trigger
        /// entity's state, progress, score and display projection; Brain group, replicated as <c>dtObjectiveStatus</c> (170), NoScenario.
        /// Behaviors' block 418–433 (R-2056).</summary>
        public const int ObjectiveStatus = 425;

        /// <summary>⭐ rules S1-a (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.8 S1-c) — <c>ObjectiveLinks</c>: an objective's subject and
        /// parent (network ids) — a copy of its params the behaviour rewrites each tick, so the tree is readable; NoScenario. 427 is kept for
        /// S2's <c>ExerciseResult</c>.</summary>
        public const int ObjectiveLinks = 426;

        /// <summary>⭐ rules S2-e (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.9) — <c>ExerciseResult</c>: the exercise's phase (Running / Closing /
        /// Ended) and the outcome per side, on the World Environment; Brain group, replicated as <c>dtExerciseResult</c> (172), NoScenario.
        /// Behaviors' block 418–433 (R-2056).</summary>
        public const int ExerciseResult = 427;

        /// <summary>⭐ rules S2-a (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.9) — <c>ActionArgs</c> (MANAGED, an immutable record): the JSON of the
        /// step lists / args an entity's actions run (the trigger's <c>when</c> and <c>do</c>), indexed by an <c>int</c> ref; written at assignment only.
        /// NoScenario. 427 is kept for <c>ExerciseResult</c>. Behaviors' block 418–433 (R-2056).</summary>
        public const int ActionArgs = 428;

        /// <summary>⭐ rules S2-a (CE-4165) — <c>ActionFailure</c>: the ONE reason channel of a failed shared action (the step index and a short
        /// reason; <c>NodeStatus</c> carries none). Brain-local, NoScenario. Behaviors' block 418–433 (R-2056).</summary>
        public const int ActionFailure = 429;

        /// <summary>⭐ rules V-4 (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.10) — <c>RuleControl</c>: a runtime request to a rule entity (fire · disarm · rearm · reset ·
        /// activate · deactivate), written through the attribute path (<c>Rule.Request</c> / <c>Rule.Seq</c> / <c>Rule.Origin</c>) and honoured ONCE per new Seq by the owner's
        /// <c>ObjectiveHost.Enter</c>. Brain-local, NoScenario. Behaviors' block 418–433 (R-2056).</summary>
        public const int RuleControl = 430;

        /// <summary>⭐ rules V-3 (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.10) — <c>RuleLeaves</c>: a trigger's <c>when</c> leaves with their live values (≤ 8: label, 0/1, measured number),
        /// sampled at ≤ 2 Hz by the owner while the node feature <c>ui.rules-live-values</c> is on; Brain group, replicated as <c>dtRuleLeaves</c> (174), NoScenario. Behaviors' block 418–433 (R-2056).</summary>
        public const int RuleLeaves = 431;

        /// <summary>⭐ rules ② (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.11a) — <c>RuleEdit</c> (MANAGED, an immutable record): a live edit of a rule's params
        /// (<c>Json</c> · <c>Seq</c> · <c>Origin</c>), written through the attribute path (<c>Rule.Params</c> / <c>Rule.EditSeq</c> / <c>Rule.EditOrigin</c>, each handler REPLACING the record) and applied ONCE per
        /// new Seq by the owner's <c>RuleEditSystem</c>. Brain-local, recorded (CE-4792: the review's return carries it), NoScenario. The last free id of the behaviors block 418–433 (R-2056).</summary>
        public const int RuleEdit = 433;

        /// <summary>⭐ rules S4 E-1 (behaviors; 📄 docs/DESIGN_Scenario_Rules.md §00.11) — <c>IMacroLibrary</c>: the node's macro library as a managed world SINGLETON (a service, never world state — the
        /// <c>ITkbDatabase</c> pattern), so a behaviour (<c>MemberEvaluation</c>) can ask "does macro X exist". Set by <c>MacroExpansionSystem</c> from the expander's own instance. Behaviors' block 418–433 (R-2056).</summary>
        public const int IMacroLibrary = 432;

        /// <summary>⭐ <c>CE-3264</c> (backend, G1) — <c>Utterance</c>: what a man is saying now, Brain group, replicated as <c>dtUtterance</c>
        /// (152). 📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.18. ⭐ From the TOP of backend's proposed block 434–449
        /// (NOTE_Backend_To_All_Lanes_Component_Id_Space.md), not the contested sequential top; measured free on every lane 2026-10-19.</summary>
        public const int Utterance = 434;

        /// <summary>⭐ <c>CE-3265</c> (backend, G2) — <c>Mood</c> (was <c>Demeanour</c>, CE-4628): a creature's mode, fear and anger in quarters, Brain group, replicated as
        /// <c>dtDemeanour</c> (153). §7.18. Backend's proposed block; measured free on every lane 2026-10-19.</summary>
        public const int Demeanour = 435;

        /// <summary>⭐ <c>CE-3271</c> (backend, Q94 D, R-3018) — <c>SpawnLevelRequest</c>: a spawn's birth level, resolved by the node that owns
        /// the position (Muscle group), replicated as <c>dtSpawnLevel</c> (155). 📄 docs/blueprints/Architect_Question_94_Brain_Geometry_Sites.md
        /// §5.2a. Backend's block; measured free on every lane 2026-10-19.</summary>
        public const int SpawnLevelRequest = 436;

        /// <summary>⭐ <c>CE-3272</c> (backend, Q94 B, R-3018) — <c>EqsContextPoints</c>: up to 16 points a sensor's owner hands its solver (the
        /// danger-area sensor's remembered contacts), carried on <c>EqsSensorConfig</c>. §5.3. Backend's block; measured free 2026-10-19.</summary>
        public const int EqsContextPoints = 437;

        /// <summary>⭐ <c>CE-3282</c> (backend, Q95 C) — <c>SoundEmissionRing</c>: every shot and burst, serial-numbered, a managed singleton the
        /// background solver reads (borrowed, Sync allow-list). Sensing §8.3. Backend's block; measured free on four lanes 2026-10-20.</summary>
        public const int SoundEmissionRing = 438;

        /// <summary>⭐ <c>CE-3282</c> — <c>AcousticCursor</c>: the last ring serial a hearing sensor consumed. Sensing §8.3.</summary>
        public const int AcousticCursor = 439;

        /// <summary>⭐ <c>CE-3315</c> (backend) — <c>SoundTimeline</c>: how many sounds the world's timeline has made, so a restore numbers on
        /// where it stood (restore design §1k).</summary>
        public const int SoundTimeline = 455;

        /// <summary>⭐ <c>CE-3318</c> (backend) — <c>NavigationHandleMark</c>: the world's copy of the navigation handle counter, so a restore
        /// numbers its next path where the straight run did (restore design §1m).</summary>
        public const int NavigationHandleMark = 456;

        /// <summary>⭐ gateway DD-039 P-5 (R-165; unreal-ig) — <c>TrainingSeats</c>: the node's training seats as a managed world singleton, so a node
        /// extension (the SimNetGateway's trainee seats) drives HROT's own training flows. Never saved, never replayed. Measured free on every lane
        /// branch 2026-12-03 (ComponentIdCatalogueTests).</summary>
        public const int TrainingSeats = 457;

        /// <summary>⭐ <c>CE-3337</c> (backend) — <c>RunTokenMark</c>: the world's copy of the behaviour run-token counter, so a restore (a branch
        /// from a replay included) numbers its next run where the straight run did. Backend's block; measured free 2026-10-27.</summary>
        public const int RunTokenMark = 479;

        /// <summary>⭐ <c>CE-3288</c> (backend) — <c>ScenarioDescriptionResident</c>: the loaded scenario's header description, a managed world
        /// singleton a save writes back. 📄 docs/DESIGN_Distributed_Scenario_Persistence.md §4d. Backend's block; measured free on every lane 2026-10-20.</summary>
        public const int ScenarioDescriptionResident = 440;

        // ⭐ R-3039 S1 (backend) — a system's memory on the entity it is about (docs/DESIGN_System_State_Inventory.md §6). Backend's block.
        /// <summary><c>EjectionDone</c> — this aircraft's crew has ejected (was <c>EjectionSystem._ejected</c>).</summary>
        public const int EjectionDone = 441;
        /// <summary><c>BleedOut</c> — the bleed carried between steps on an incapacitated man (was <c>BleedOutSystem._pending</c>).</summary>
        public const int BleedOut = 442;
        /// <summary><c>DoorPassage</c> — a walker's passage through a doorway (was <c>DoorPassageSystem._passages</c>).</summary>
        public const int DoorPassage = 443;
        /// <summary><c>NavigationApplied</c> — the intent and locomotion action a mover already applied (was <c>NavigationIntentBridgeSystem</c>'s latches).</summary>
        public const int NavigationApplied = 444;
        /// <summary><c>SquadMemberSense</c> — a man's fighting-position sense (was <c>SquadSenseChanges._members</c>).</summary>
        public const int SquadMemberSense = 445;
        /// <summary><c>SquadUnitSense</c> — a squad's sense on its commander (was <c>SquadSenseChanges._units</c>).</summary>
        public const int SquadUnitSense = 446;
        /// <summary><c>TrafficShadowFollow</c> — a handed-over body's follow of its SUMO shadow (was <c>TrafficShadowFollowSystem._follow</c>).
        /// Backend's block, not traffic's 450–459: the traffic owner allocates there, and a backend id can never collide with it.</summary>
        public const int TrafficShadowFollow = 447;
        /// <summary>⭐ AQ104 E ③ (backend) — <c>DoorHeard</c>: the door state this node's sound system last heard, so a change makes a
        /// sound once (R-3039: a system's memory is a component). Local, recorded. 448 free on every lane by a census, 2026-10-25.</summary>
        public const int DoorHeard = 448;
        /// <summary>⭐ CE-3565 (backend; its 434–449 is full) — <c>HeatTrack</c>: <c>HeatSourceSystem</c>'s per-entity timers, moved onto the entity (was
        /// <c>_tracks</c>, R-3039 C). Unmanaged, recorded. 322 measured 2026-12-11: no production component on backend, behaviors, ui or coordinator; its
        /// only use a private test struct in Fdp.Core.Tests (which never registers toolkit types).</summary>
        public const int HeatTrack = 322;

        /// <summary>⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-10) — <c>ProneLie</c>: how a man lies where the terrain would not let his lying body lie
        /// where he stood (push back / turn); unmanaged, recorded, muscle-owned, never sent. ⚠ 193 is a toolkit hole (measured FREE by <c>ComponentIdCatalogueTests</c> 2026-12-12):
        /// the behaviors lane's block 418–433 is full.</summary>
        public const int ProneLie = 193;
        // ── coordinator / a new lane: 476–495 (R-2056) · then 500–511 (R-4303 D-1; 496–499 were already taken) ──
        /// <summary>⭐ CE-4046 ② (backend, for the COORDINATOR's handoff "Replay Recording Fixes"; backend's 434–449 is full) —
        /// <c>AirFollower</c>: an aircraft's follower state on its <c>AirPath</c>, unmanaged, recorded. 476 free on every lane, 2026-10-26.</summary>
        public const int AirFollower = 476;
        /// <summary>⭐ CE-3329 PW (backend, DAR's wire step; backend's 434–449 is full, as for <c>AirFollower</c>) — <c>EgressHold</c>: a world
        /// singleton that holds this node's egress from a world swap (a replay seek, a checkpoint restore) until the master commits it
        /// (DESIGN_Replay_Time_Axis_And_Review §12c W2). Transient. 477 free on every lane by a census, 2026-10-26.</summary>
        public const int EgressHold = 477;
        /// <summary>⭐ CE-3329 P2 (backend) — <c>ReplayState</c>: a world singleton saying the world shows a recording; every system
        /// that writes world state returns early while it is set (DESIGN_Replay_Time_Axis_And_Review §12l). Transient. 478 free on every
        /// lane by a census, 2026-10-26.</summary>
        public const int ReplayState = 478;
        /// <summary>⭐ Macros S3b B3 (backend, SR-100 / R-4106 / P-5; backend's 434–449 is full) — <c>SkillAmplifier</c>: the per-SIDE AI skill
        /// amplifier in tiers, on the World Environment; unmanaged, recorded, saved. 480 free on every lane by a census, 2026-11-02.</summary>
        public const int SkillAmplifier = 480;
        // ── ⭐ AQ93 — SUMO traffic (450–459, a block of its own so concurrent lanes allocating past 397 never collide) ──
        /// <summary><c>TrafficNetCache</c> — the terrain's parsed SUMO net + its placement, a managed world singleton (Hrot.Traffic).</summary>
        public const int TrafficNetCache = 450;
        /// <summary><c>TrafficDemand</c> — the scenario's traffic settings entity (Hrot.Traffic, AQ93 R-4021).</summary>
        public const int TrafficDemand = 451;
        /// <summary><c>TrafficCar</c> — a SUMO car's local replica marker (Hrot.Traffic, AQ93 R-4038).</summary>
        public const int TrafficCar = 452;
        /// <summary><c>ReplicationRoute</c> — an owned entity published by a mechanism other than NED (AQ93 EM-4, R-4045).</summary>
        public const int ReplicationRoute = 453;
        /// <summary><c>TrafficFrame</c> — this frame's SUMO cars + traffic-light states, a managed world singleton the map layers read (Hrot.Traffic).</summary>
        public const int TrafficFrame = 454;
        // ── ⭐ ui's block 460–475 (R-2056) ──
        /// <summary><c>BrainJournal</c> — a brain unit's last 24 changes with their causes (CE-1249, R-1027); NoScenario, brain-only.</summary>
        public const int BrainJournal = 460;
        // 461 — taken by test-local structs (TheBrainViewTests; TheOffFrameEgressTests.OffFramePos, CE-3427 N-1); left free in production to keep the census unambiguous.
        // 492 — taken by a test-local struct (VariantFormsTests.PresetSpeed, CE-4326); left free in production for the same reason.
        /// <summary><c>CommandReportHistory</c> — a commander's last 32 reports to and from him (CE-1319, BV-57); NoScenario, brain-only.</summary>
        public const int CommandReportHistory = 462;
        /// <summary><c>CommandOrderHistory</c> — a commander's last 32 orders given and received, each with its cause (CE-1319, BV-58); NoScenario, brain-only.</summary>
        public const int CommandOrderHistory = 463;
        /// <summary><c>UnitDebugSettings</c> — the ONE store of per-unit debug switches (gizmo pins, trace, the followed unit), a managed world
        /// singleton (CE-1329, Brain View §12r); Transient.</summary>
        public const int UnitDebugSettings = 464;
        /// <summary><c>SelectionStore</c> — THE selection keyed by network id, a managed world singleton (CE-4049, the coordinator's replay-UI-state
        /// handoff ①); Transient — UI state, never recorded.</summary>
        public const int SelectionStore = 465;
        /// <summary><c>SquadDrillState</c> — the recorded headline of a commander's squad drill (active, kind, phase, since), written beside the
        /// transient SquadDrillTrace (CE-4047, the coordinator's replay-UI-state handoff ③); NoScenario — recorded, never saved.</summary>
        public const int SquadDrillState = 466;

        /// <summary><c>EntityGuid</c> — ⭐ CE-4153 (docs/DESIGN_Scenario_Entity_Keys.md S1): the entity's STABLE identity in a scenario file — the
        /// file's entity key. Optional (bullets and effects never carry one), <c>NoScenario</c> (written only AS the key, never as a component),
        /// replicated by <c>dtEntityGuid</c> (no group: the creator keeps it). ⚠ 467 measured free in this tree 2026-10-31.</summary>
        public const int EntityGuid = 467;

        /// <summary><c>RefKey</c> — ⭐ S0 (docs/DESIGN_Scenario_Rules.md SR-63…SR-66, §9.8.3 SR-126): an entity's AUTHORED name a reference
        /// may use (<c>"@BlueHQ"</c>), unique per scope. Saved with the scenario. ⚠ 468 measured free in backend, ui, behaviors and
        /// coordinator 2026-11-01.</summary>
        public const int RefKey = 468;

        /// <summary><c>ParamBindings</c> — ⭐ macros S3a ① (docs/DESIGN_Scenario_Macros.md SR-161 / SR-57): an entity's scalar-field bindings to
        /// macro / scenario params (<c>"Behavior.Params.Speed" → "speed"</c>). Managed, NoReplay (SR-165). ⚠ 469 measured free in backend,
        /// ui, behaviors and coordinator 2026-11-02.</summary>
        public const int ParamBindings = 469;

        /// <summary><c>MacroInstance</c> — ⭐ macros S3a ③ (docs/DESIGN_Scenario_Macros.md SR-170): a macro INSTANCE marker (which macro, its args).
        /// Managed immutable record; saved by <c>MacroInstanceTranslator</c>, recorded; wire <c>dtMacroInstance</c> 158. ⚠ 470 measured free on all
        /// four lanes 2026-11-02.</summary>
        public const int MacroInstance = 470;

        /// <summary><c>VariantForms</c> — ⭐ CE-3374 (docs/DESIGN_Scenario_Macros.md §17.1): the AUTHORED variant forms of an entity (Presence, Positions,
        /// a one-of-N macro list) and the variant that built the world, so an edit load followed by a save keeps them. Managed, NoReplay. ⚠ 449 (the backend
        /// block's last) measured free on backend, ui, behaviors and coordinator 2026-11-07.</summary>
        public const int VariantForms = 449;

        /// <summary><c>MacroExpansionStatus</c> — ⭐ macros S3a ③ (SR-175): the expander's state on the instance. Unmanaged, NoScenario, recorded;
        /// wire <c>dtMacroExpansionStatus</c> 159. ⚠ 471 measured free on all four lanes 2026-11-02.</summary>
        public const int MacroExpansionStatus = 471;

        /// <summary><c>MacroOrigin</c> — ⭐ macros S3a ③ (SR-178): which instance and macro-local key an expanded entity came from. Unmanaged,
        /// NoScenario, recorded; wire <c>dtMacroOrigin</c> 170. ⚠ 472 measured free on all four lanes 2026-11-02.</summary>
        public const int MacroOrigin = 472;

        /// <summary><c>MacroExpansionIntent</c> — ⭐ macros S3a ④ (docs/DESIGN_Scenario_Macros.md §15 E-5): the wait of one expansion on its
        /// instance; the load gate waits while one exists. Transient. ⚠ 473 measured free in backend, ui, behaviors and coordinator 2026-11-02.</summary>
        public const int MacroExpansionIntent = 473;

        /// <summary><c>MacroExpandedWith</c> — ⭐ macros S3a ⑥: what a done instance last expanded with (the reconcile's baseline). Transient.
        /// ⚠ 474 measured free in backend, ui, behaviors and coordinator 2026-11-02.</summary>
        public const int MacroExpandedWith = 474;

        /// <summary><c>StationMode</c> — ⭐ B-11 A3 (docs/UX/DESIGN_Action_Catalogue.md §8): the station's ONE editing mode (Edit / Preview / Live /
        /// Review), a managed world singleton the bootstrapper installs from the cluster state; read by the edit gate and the action catalogue.
        /// Never saved, never sent. (ui block, R-2056.)</summary>
        public const int StationMode = 461;

        /// <summary><c>Playable</c> — ⭐ Player Join D-9 (docs/DESIGN_Player_Join.md §9): a scenario unit a Player may deploy into (its side + slot name). Authored, recorded and saved.
        /// ⚠ 481 measured free in backend, ui, behaviors and coordinator 2026-11-05 (the highest in use was 480).</summary>
        public const int Playable = 481;

        /// <summary><c>DeployRole</c> — ⭐ Player Join S2 (D-10, docs/DESIGN_Player_Join.md §10): a role a Player may deploy into (a person type, a name, a max count), one entity per role. Authored.
        /// ⚠ 482–484 measured free in backend, ui, behaviors and coordinator 2026-11-05 (the highest in use was 481).</summary>
        public const int DeployRole = 482;

        /// <summary><c>SpawnArea</c> — ⭐ Player Join S2 (D-11): an area entity a role's man spawns inside (its side and facing). Authored.</summary>
        public const int SpawnArea = 483;

        /// <summary><c>GameplaySettings</c> — ⭐ Player Join S2 (D-14): the gameplay settings of the scenario, on the World Environment (the respawn delay). Authored, bindable by a scenario parameter.</summary>
        public const int GameplaySettings = 484;
        /// <summary><c>BuildingDamage</c> — ⭐ CE-4391 S-1 (docs/DESIGN_Terrain_Import_UTM.md §8.2 B-1): the breaches (and, S-2, the collapse) of ONE building, on a
        /// runtime entity its deciding node owns; replicated as <c>dtBuildingDamage</c> (183). NoScenario here (saved through the <c>terrainObjects</c> section, S-4).
        /// ⚠ 485 measured free in backend, ui, behaviors and coordinator 2026-11-10 (the highest in use was 484).</summary>
        public const int BuildingDamage = 485;
        /// <summary><c>WindowDamage</c> — ⭐ CE-5033 GW-2 (docs/DESIGN_Glass_Windows.md D-3): the damaged window panes of ONE building (hits, cracks, broken), on the same
        /// runtime entity as its <c>BuildingDamage</c>; replicated as <c>dtWindowDamage</c> (245). NoScenario (saved through the <c>terrainObjects</c> section).
        /// ⚠ was 487 on the terrain branch — COLLIDED with backend's <c>HeatSource</c> (487) at the coordinator merge 2026-11-18; MOVED to 310 there
        /// (production-free on every lane; only <c>Fdp.Core.Tests</c>' <c>EntityQueryHotFirstTests</c> uses 310, an assembly that never loads this type).</summary>
        public const int WindowDamage = 310;

        /// <summary><c>GroundDamage</c> — ⭐ CE-4591 (P-4, docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-7, V-7): the craters ONE deciding node made in ONE ground cell, on a
        /// runtime entity that node owns; recorded, replicated (<c>dtGroundDamage</c>, 184). NoScenario (a save section carries the craters). ⚠ 490: the `terrain` lane's ids come from the free part of the
        /// coordinator / new-lane block (486–491; 492 and 493 are held by TEST-local structs — VariantFormsTests, WorldKeyframesTests — and a process-wide registry refuses two
        /// types on one id: measured, the full toolkit suite failed "KeyframeTestPos and GroundDamage both declare 493"). 486–491 are used only by Fdp.Core.Tests' private types.</summary>
        public const int GroundDamage = 490;

        /// <summary><c>TreeDamage</c> — ⭐ CE-4603 (B-6, docs/DESIGN_Vehicle_Breaching.md §7.7): the lone trunks ONE deciding node felled in ONE ground cell (centimetre positions), on a runtime
        /// entity that node owns; recorded, replicated (<c>dtTreeDamage</c>, 185). NoScenario (the <c>TerrainObjects["#trees"]</c> entry carries them). ⚠ 489 (see GroundDamage's note: 492 / 493 are test-held).</summary>
        public const int TreeDamage = 489;

        /// <summary><c>SolidDamage</c> — ⭐ CE-11116 (R-11025, docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md P-2): the solid buildings (garages, sheds) ONE deciding node collapsed in ONE ground cell (centre key, when, cause,
        /// blast point), on a runtime entity that node owns; recorded, replicated (<c>dtSolidDamage</c>, 269). NoScenario (the <c>TerrainObjects["#solids"]</c> entry carries them). ⚠ 194: production-free on every lane (measured 2026-12-14: the
        /// 160–199 application block's hole — the only other 194 is a private struct in Fdp.Core.Tests' SingletonTests, a suite that never registers toolkit types; the 489–491 precedent).</summary>
        public const int SolidDamage = 194;

        /// <summary><c>BladeCut</c> — ⭐ CE-4601 (B-4, docs/DESIGN_Vehicle_Breaching.md §7.6): a bulldozer's "my blade is cutting HERE" marker — set by its brain's
        /// <c>ClearObstacle</c> point order, read by the Muscle's <c>DozerCutSystem</c>. Brain group, replicated (<c>dtBladeCut</c>, 186). ⚠ 491 (terrain lane, top-down).</summary>
        public const int BladeCut = 491;

        /// <summary><c>GroundHeatMarks</c> — ⭐ CE-4664 (thermal drivers TD-14, docs/designs/thermal/DESIGN_Thermal_Drivers.md §4b): the warm stands ONE moving node's vehicles left
        /// in ONE ground cell (the crater record's shape), on a runtime entity that node owns; recorded, replicated (<c>dtGroundHeatMarks</c>, 242). NoScenario (a mark cools within
        /// hours; never saved). ⚠ 493, fixed at dispatch (HANDOFF_Coordinator_To_Backend_Thermal_Drivers.md): free in production on every lane; the toolkit test struct
        /// <c>KeyframeTestPos</c> moved 493 → 502 (Fdp.Core.Tests' <c>TwClock</c> keeps 493: that suite never registers this type).</summary>
        public const int GroundHeatMarks = 493;

        /// <summary>⭐ <c>CE-4657</c> (TD-3 / TD-6; docs/designs/thermal/DESIGN_Thermal_Drivers.md §4) — <c>HeatSource</c> (an engine's or a body's state and its times; muscle group,
        /// <c>dtHeatSource</c> 240) and <c>FireState</c> (up to 8 fire spots; brain group — the Health owner, <c>dtFireState</c> 241). ⚠ 487 / 488 fixed at dispatch
        /// (HANDOFF_Coordinator_To_Backend_Thermal_Drivers.md): free in PRODUCTION on every lane; Fdp.Core.Tests (<c>Tiny2</c> / <c>Tiny3</c>) and Fdp.ModuleHost.Tests
        /// (<c>RPos</c> / <c>RVel</c>) keep private test structs on them — those suites never register these types (the 489–491 precedent).</summary>
        public const int HeatSource = 487, FireState = 488;

        /// <summary><c>Ambience</c> — ⭐ CE-11034 (R-11014; docs/designs/audio/DESIGN_Ambience.md §1): one AMBIENCE LAYER — a kind (a dotted name, never a sample), an intensity, a radius
        /// and the sim time it ends; positionless = heard everywhere. Recorded, saved (an authored layer is a scenario entity), replicated (<c>dtAmbience</c> 246; no group — its creator keeps it).
        /// ⚠ 266, the one production-free id no test holds and no comment reserves (measured 2026-11-22: every <c>[ComponentId]</c> literal in tests, every constant, the free list the
        /// catalogue rail prints); 266 was only NavFakeIds' note "formerly FakePathPoolEntry — not an ECS component". The ui block (460–475) and the new-lane block (476–495) are full.</summary>
        public const int Ambience = 266;

        /// <summary><c>TerrainBlock</c> — ⭐ O-4 (CE-4415, docs/DESIGN_Terrain_Authoring.md §18c): a placed block of terrain features (recipe, seed, heading, fit flags), one saved entity per block;
        /// the <c>OverlayCompiler</c> expands it at save. Unmanaged, authored, recorded and saved. ⚠ 494–495: the backend block (434–449) is full, so these are taken from the TOP of the coordinator / new-lane block (476–495), which allocates upward (highest in use 485, every lane, 2026-11-11) — NOTE_Backend_To_Coordinator_Component_Ids_494_495.md.</summary>
        public const int TerrainBlock = 494;

        /// <summary><c>TerrainFeature</c> — ⭐ O-4 (CE-4415, §18c): one placed terrain feature (a house in v1: template, heading, pad); its position is the entity's <c>SimTransform</c>. Authored, saved.</summary>
        public const int TerrainFeature = 495;

        /// <summary><c>EvaluationClose</c> — ⭐ CE-4742 (docs/designs/training/DESIGN_Training_Data_And_Rules.md §28 PC-1): an evaluation macro INSTANCE's own close — Closing / Ended,
        /// when, why — beside the exercise's <c>ExerciseResult</c>; absent = Running. Unmanaged, recorded, NoScenario, brain-local. ⚠ 492: the coordinator block 476–495 has no other id
        /// free; 492 is only a test-local struct's (<c>VariantFormsTests.PresetSpeed</c>, left free in production — the 487–491 / 493 precedent; that suite never registers this type).</summary>
        public const int EvaluationClose = 492;

        /// <summary><c>EpisodeRemoval</c> — ⭐ CE-4746 B-3 (docs/designs/training/DESIGN_Training_Data_And_Rules.md §46, L-5): a stopped course episode's PENDING REMOVAL (deadline, sent), on the course instance — was
        /// <c>EpisodeRemovalSystem</c>'s own list, which a restore could not see. Unmanaged, recorded, NoScenario, node-local. ⚠ 197: the coordinator block 476–495 is full and 500–511 is R-44's TEST-ONLY range;
        /// 197 is on the catalogue rail's FREE list (measured by a text scan of every production <c>[ComponentId]</c> 2026-11-30) and its only other user is a Fdp.Core.Tests fixture (<c>ComponentMaskSynchronizationTests</c>),
        /// whose world never loads Hrot.CGF — the 320 / 321 precedent. (Not 322: it collided with <c>ParallelSyncTests</c>.)</summary>
        public const int EpisodeRemoval = 197;

        /// <summary><c>LiveTerrainBakeInfo</c> — ⭐ terrain authoring U-3 / U-6 (docs/DESIGN_Terrain_Authoring.md §15a): the editor's live bake published to its views (the block outlines, the dirty rectangles). A node-local managed
        /// singleton, never saved, recorded or sent. ⚠ 496 measured free in backend, ui, behaviors and coordinator 2026-11-11 (the highest in use was 495).</summary>
        public const int LiveTerrainBakeInfo = 496;

        /// <summary><c>RadarEmission</c> — ⭐ CE-4617 (B-1; docs/designs/air-attack/DESIGN_Radar_SAM.md RS-10, R-4259): is a vehicle's radar RADIATING (on,
        /// search / track, the tracked target, its class and range). Written ONLY by the owner (the brain), replicated as <c>dtRadarEmission</c> (188);
        /// every node derives from it — the radar sensor, the warning receiver, the direction finding, the spinning mast. Recorded.
        /// ⚠ 497 measured free in backend, ui, behaviors and coordinator 2026-11-15 (the highest in use was 496).</summary>
        public const int RadarEmission = 497;

        /// <summary><c>RadarSignature</c> — ⭐ CE-4617 (B-1, RS-2): an entity's radar cross-section (m²), stamped from its TKB on every node that
        /// registers it (never on the wire — every node holds the TKB). ⚠ 498 measured free 2026-11-15.</summary>
        public const int RadarSignature = 498;

        /// <summary><c>RadarWarning</c> — ⭐ CE-4617 (B-4, RS-6 / RS-10): an aircraft's radar warning (none / searched / tracked, the emitter, its
        /// bearing), DERIVED on the aircraft's brain node from the emitters' replicated <c>RadarEmission</c> (<c>RadarWarningReceiverSystem</c>).</summary>
        public const int RadarWarning = 499;

        /// <summary><c>PlacementGroup</c> — ⭐ CE-5008 (docs/DESIGN_Terrain_Editor_UX.md §5 TE-5, R-5041): the group a placed ROW of obstacle entities belongs to (one <c>uint</c> id on every member); selecting one member selects the group.
        /// Unmanaged, authored, recorded and saved (<c>DataPolicy.Default</c>). ⚠ MOVED 500 → 309 (CE-4624, 2026-11-16): the animals' <c>Fear</c> took 500 on coordinator the same day — two types on one id. 309 is in the terrain block (300–319), free on every lane.</summary>
        public const int PlacementGroup = 309;

        /// <summary>⭐ CE-4624 (docs/designs/minefields/DESIGN_Minefields.md §3a, §6.1) — <c>Minefield</c> (on TKB 8830: the parameters and lanes; the outline is its <c>EditablePolyline</c>),
        /// <c>MinefieldStrikes</c> (the per-field record of struck / cleared mines), <c>MinefieldKnowledge</c> (one side's knowledge of one field, TKB 7206). Replicated as
        /// <c>dtMinefield</c> 191 · <c>dtMinefieldStrikes</c> 192 · <c>dtMinefieldKnowledge</c> 193. ⚠ 318 / 319 / 323: the terrain block's free ids, measured free on every lane 2026-11-16
        /// (500–511 are full: animals 500–507, test-local types 508–511). NOTE_Terrain_To_All_Minefield_Contract.md.</summary>
        public const int Minefield = 318, MinefieldStrikes = 319, MinefieldKnowledge = 323;
        /// <summary>⭐ CE-2468 (DESIGN_Minefields.md §9b, R-2140) — <c>UnderFireKnowledge</c>: one side's knowledge of a place under fire (the second place-knowledge kind, TKB 7211,
        /// <c>dtUnderFireKnowledge</c> 210). ⚠ 171: backend's block 434–449 is full; 171 measured free on every branch (the catalogue rail's FREE list + a grep), 2026-11-21.</summary>
        public const int UnderFireKnowledge = 171;
        /// <summary>⭐ CE-2468 — <c>UnderFireSightHolder</c>: the world's published under-fire sight (derived, snapshotted, never recorded) — so a background module's snapshot
        /// sees it. 158 measured free on every branch and in every test (the catalogue rail's FREE list + a grep of ComponentId(158)), 2026-11-21.</summary>
        public const int UnderFireSightHolder = 158;

        /// <summary>⭐ CE-4676 (docs/designs/llm-commander/DESIGN_LLM_Commander.md §5, L-1) — <c>CommanderSeat</c> (Hrot.CGF): a commander whose orders come from a MIND
        /// (scripted, an outside agent, a local model), not from his own play. Saved with the scenario. ⚠ 217: on the catalogue rail's FREE list (2026-11-22); the only other
        /// user is a Fdp.Core.Tests fixture (EntityQueryEnumeratorTests), whose world never loads the CGF registry.</summary>
        public const int CommanderSeat = 217;

        /// <summary>⭐ <c>CE-4680</c> B-2 (Hrot.CGF) — <c>CommanderBrief</c>: a seated commander's mission (Task · Purpose · Constraints · Time), authoring-only
        /// (unmanaged, NoReplay — auto-serialized with the scenario). ⚠ 320: on the catalogue rail's FREE list (2026-11-22; 318 / 319 are the minefields'); no branch declares it; the only other user is a Fdp.Core.Tests fixture (ParallelSyncTests), whose world never loads the CGF registry.</summary>
        public const int CommanderBrief = 320;

        /// <summary>⭐ <c>CE-4680</c> B-6 (Hrot.CGF) — <c>PlaceNote</c>: a one-line terrain note on a named place, authoring-only (unmanaged, NoReplay).
        /// ⚠ 321: on the FREE list, as 320.</summary>
        public const int PlaceNote = 321;

        /// <summary>⭐ CE-4624 MS-T4 (DESIGN_Minefields.md MR-11, MR-15, MR-18) — <c>MinefieldLanes</c> (a runtime record of the lanes a deciding node CLEARED through one field;
        /// <c>dtMinefieldLanes</c> 194, TKB 7208) and <c>MineClearing</c> (a mine-clearer's "my plough / flail / line charge is working": Brain group, <c>dtMineClearing</c> 195 — the
        /// bulldozer's <c>BladeCut</c> pattern). ⚠ 324 / 325 measured free on every lane 2026-11-16.</summary>
        public const int MinefieldLanes = 324, MineClearing = 325;

        /// <summary>⭐ <c>CE-4693</c> (bridge laying BL-S3, BL-17) — <c>BridgeCarried</c>: a bridge engineer's span (count, its brain's order: lay / recover). Brain group,
        /// replicated (<c>dtBridgeCarried</c> 247). ⚠ backend's block 434–449 is full: 292 measured free on every lane (coordinator, behaviors, ui, terrain, backend, convoy,
        /// the exp/agg-* branches, air, unreal-ig — every *Ids file and literal [ComponentId]) 2026-11-25.</summary>
        public const int BridgeCarried = 292;

        /// <summary>⭐ CE-4624 MS-T2 (MR-5, R-5049) — <c>MineBreadcrumbs</c>: a unit's own recent track near a minefield (the back-out path), written by its brain node, recorded,
        /// not replicated. ⚠ 326 measured free on every lane 2026-11-16.</summary>
        public const int MineBreadcrumbs = 326;

        /// <summary><c>SimLink</c> — ⭐ N-1 (CE-4463, docs/DESIGN_Threaded_Work_Inventory.md §8): a THREADED node's link on its presentation world A (the sim job
        /// queue + the simulation world). A node-local managed singleton, never saved, recorded or sent; excluded from the staging pull (A owns it).
        /// ⚠ 475 measured free in backend, ui, behaviors, coordinator, exp/integration and exp/perf 2026-11-12 (and in no test).</summary>
        public const int SimLink = 475;

        /// <summary><c>ChargeTimer</c> — ⭐ CE-4621 M-5 (MV-9): a charge's timer (<c>SimInstant DetonateAt</c>), recorded; ticked by <c>ChargeSystem</c>.
        /// ⚠ The backend block (434–449) is full; 486 measured free in backend, behaviors, ui and coordinator 2026-11-15.</summary>
        public const int ChargeTimer = 486;

        /// <summary><c>CargoRig</c> — ⭐ CE-13161 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.12): a vehicle rigged for an airdrop, recorded, saved, replicated (<c>dtCargoRig</c> 279).
        /// ⚠ 501 measured free on coordinator, behaviors, ui, terrain, backend, unreal-ig and aero 2026-12-23. ⛔ After it only 504, 509 and 510 are left below MAX_COMPONENT_TYPES (512).</summary>
        public const int CargoRig = 501;

        /// <summary><c>DiveOrder</c> — ⭐ CE-19010 (docs/designs/undersea/DESIGN_Undersea_Warfare.md §10): a submarine's ordered depth. Unmanaged, recorded; Brain group, replicated (<c>dtDiveOrder</c>, 282).
        /// 504 measured free on every origin branch 2026-12-26. ⛔ After it only 509 and 510 are left.</summary>
        public const int DiveOrder = 504;

        /// <summary><c>DisplaySmoke</c> — ⭐ CE-19001 (docs/designs/air-show/DESIGN_Air_Show.md): an entity's coloured display smoke, recorded, saved, replicated (<c>dtDisplaySmoke</c> 280). ⚠ 253 measured free (no constant, no [ComponentId], no test) on acro with coordinator merged, 2026-12-24.</summary>
        public const int DisplaySmoke = 253;

        /// <summary><c>DisplaySlot</c> — ⭐ CE-19004: an aircraft's place in a display formation, recorded, saved, replicated (<c>dtDisplaySlot</c> 281). ⚠ 254 measured as 253.</summary>
        public const int DisplaySlot = 254;

        // ⭐ R-4276 / CE-4616 (docs/designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md §23) — the stochastic unit's
        //   contract, fixed by coordinator 2026-11-16 for the three exp/agg lanes; measured free on every lane (no constant, no [ComponentId]).
        /// <summary><c>AggregateUnit</c> — a unit's resolution, echelon, formation and state (§22). Reserved for exp/agg-backend.</summary>
        public const int AggregateUnit = 281;
        /// <summary><c>UnitSlotTable</c> — the unit's member slots: health, ammo, stress (chunked ≤ 1024 B). Reserved for exp/agg-backend.</summary>
        public const int UnitSlotTable = 282;
        /// <summary><c>UnitHoldings</c> — the systems a unit holds, per type. Reserved for exp/agg-backend.</summary>
        public const int UnitHoldings = 283;
        /// <summary><c>FireAllocation</c> — a firer's allocation of expected hits per target (phase A → phase B). Reserved for exp/agg-backend.</summary>
        public const int FireAllocation = 284;
        // ⭐ CE-8000 (exp/agg-backend's own block 285–289, §23.1) — measured free 2026-11-16 (no constant, no [ComponentId]).
        /// <summary><c>UnitDetections</c> — an observer unit's accumulating detection levels per target (N-5). Node-local, recorded.</summary>
        public const int UnitDetections = 285;
        /// <summary><c>RunSeed</c> — the run's seed, a recorded singleton mixed into <c>SimRng</c> (C-8).</summary>
        public const int RunSeed = 286;
        /// <summary><c>UnitRoute</c> — a stochastic unit's planned route (waypoints, per-segment speed factor), managed, immutable, node-local
        /// (NoScenario | NoReplay: re-planned from the destination when missing — M-4, CE-8004).</summary>
        public const int UnitRoute = 287;
        /// <summary><c>AggregateChild</c> — a soldier / vehicle created by a stochastic unit's split: its unit, its slot, whether it is still HELD
        /// until the handover (SV-6). Node-local, recorded, NoScenario (a split's children are transient, SV-4) — ST-5, CE-8012.</summary>
        public const int AggregateChild = 288;
        /// <summary>⭐ <c>CE-4670</c> (VA-S2, VA-4; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4) — <c>VehicleOpenings</c>: per hatch / door / ramp of
        /// the type (≤ 8) its state and <c>Since</c>, written by the boarding arbiter (the passenger list's owner, brain group), replicated (<c>dtVehicleOpenings</c> 243),
        /// recorded, NoScenario. ⚠ Fixed at dispatch (HANDOFF_Coordinator_To_Backend_Vehicle_Appearance.md).</summary>
        public const int VehicleOpenings = 290;
        /// <summary>⭐ <c>CE-4670</c> (VA-S3, VA-3) — <c>VehicleLights</c> (reserved at dispatch; <c>dtVehicleLights</c> 244). ⏳ not built yet.</summary>
        public const int VehicleLights = 291;
        // ⭐ CE-8300 (exp/agg-behaviors' own block 119, 138, 139 — §23.1; moved 2026-11-16) — measured free 2026-11-16.
        /// <summary><c>ResolutionPolicy</c> — the resolution manager's bands, timings and detail areas (§16b), an unmanaged World Environment
        /// component set by <c>SetResolutionPolicy</c>; saved with the scenario, recorded. ⭐ ST-5, R-8326.</summary>
        public const int ResolutionPolicy = 119;
        /// <summary><c>PlannedPosts</c> — a stochastic squad's REAL posts (window, roof, cover), planned during its split's Planning stage by SquadDefend's
        /// own plan, read by the resolution manager's Materialise (D-P3, SV-5). Unmanaged, node-local (no wire descriptor), recorded, NoScenario.
        /// ⭐ CE-8303, R-4286 (agg-behaviors' block).</summary>
        public const int PlannedPosts = 138;

        // ⭐ CE-4623 (docs/designs/animals/DESIGN_Animals.md §6.1) — the animals' shared contract. ⚠ The backend block (434–449) is full; 500–505
        //   measured free on backend, behaviors, ui and coordinator 2026-11-16 (beyond every lane block).
        /// <summary><c>Fear</c> — the ONE shared fear (civilians and animals), written by the one fear system (AR-3). ⭐ CE-4628: namespace <c>Fdp.Toolkit.Creatures</c>, the union of the civilian's and the animal's fear fields; id kept.</summary>
        public const int Fear = 130;   // ⭐ CE-4623 AB-10 (2026-11-16): the animals' ids MOVED 500–507 → 130–137 — 500–511 is R-44's TEST-ONLY range (a test's own [ComponentId(503)] collided with HerdMember in one test process) and the terrain lane took 500 for PlacementGroup the same day; 130–137 measured free on backend, behaviors, ui and coordinator in every *ComponentIds*.cs and every literal ComponentId(n)
        /// <summary><c>AnimalState</c> — an animal's mode and flags, replicated (the presentation's pose and gait read it). ⭐ CE-4628: species is read from the TKB, the fear band is <c>Mood</c>.</summary>
        public const int AnimalState = 131;
        /// <summary><c>FlockState</c> — a bird flock's count, seed and mode, replicated (drawn as N birds).</summary>
        public const int FlockState = 132;
        /// <summary><c>GroupMember</c> (was <c>HerdMember</c>, CE-4628) — the herd or crowd entity a creature belongs to (AR-9).</summary>
        public const int GroupMember = 133;
        /// <summary><c>Home</c> (was <c>AnimalHome</c>, CE-4628) — a creature's home: centre, radius, an optional tether (AN-5, AN-16).</summary>
        public const int Home = 134;
        /// <summary><c>HerdState</c> — a herd entity's next grazing spot, mode and species (AR-9); its centre / lead / count are <c>Group</c> (CE-4628).</summary>
        public const int HerdState = 135;
        /// <summary>⭐ AB-9 — <c>AnimalArea</c>: an animal area's species, count, seed, Enclosed (authored, saved). 506–507 measured free on every lane 2026-11-16.</summary>
        public const int AnimalArea = 136;
        /// <summary>⭐ AB-9 — <c>AnimalAreaPopulated</c>: the area was populated (recorded, never saved — a restore or replay never repopulates).</summary>
        public const int AnimalAreaPopulated = 137;

        // ⭐ CE-4628 (docs/designs/animals/DESIGN_Animals.md §10a) — the components a civilian and an animal SHARE. Every reshaped component KEEPS its id
        //   (Fear 130, GroupMember 133, Home 134, Mood 435, AnimalState 131, HerdState 135, CivilianState 399, Crowd 400); only these two are new.
        /// <summary>⭐ CE-4628 — <c>Group</c>: the header every herd / crowd entity carries (kind, count, centre, lead). 139 measured free on every lane 2026-11-19 (the id space is near-full).</summary>
        public const int Group = 139;
        /// <summary>⭐ CE-4628 — <c>AnimalTasks</c>: an animal's intruder / handler / quarry, its bolt and its zone-look schedule (the non-fear fields that sat on the animals' <c>Fear</c>). 163 was <c>InFormationTag</c>'s (moved to navigation, id 70).</summary>
        public const int AnimalTasks = 163;

        // ⭐ CE-10000 (R-10000, the `air` lane — docs/designs/air-attack/DESIGN_Air_Combat.md §4a, §7) — the air-combat contract. The five ids
        //   measured free on every lane branch 2026-11-17 (see the header). ⛔ Permanent: recorded and (three of them) on the wire.
        /// <summary><c>AirCombatSteer</c> — the brain's air-combat order to its motion node (Brain group, <c>dtAirCombatSteer</c> 216).</summary>
        public const int AirCombatSteer = 277;
        /// <summary><c>FighterPilotState</c> — the motion node's g, GCAS and live threat report (Muscle group, <c>dtFighterPilotState</c> 217).</summary>
        public const int FighterPilotState = 278;
        /// <summary><c>AirCombatState</c> — the air-combat behaviour's working state (brain, recorded; skill authored).</summary>
        public const int AirCombatState = 279;
        /// <summary><c>MissileDefenceState</c> — the one missile defence's state (brain, recorded).</summary>
        public const int MissileDefenceState = 128;
        /// <summary><c>AirArena</c> — the show's stage, an authored entity (Brain group, <c>dtAirArena</c> 218).</summary>
        public const int AirArena = 160;

        // ── ⭐ CE-4628 follow-up (terrain, user 2026-11-19: "all component ids ... written at one single place") ─────────────────────────
        // Moved here from the side catalogues (HrotComponentIds, NavigationContractsComponentIds, BehaviorApplicationComponentIds, GeographicComponentIds,
        // UtilityApplicationComponentIds, PerceptionApplicationComponentIds, ReplayComponentIds, ScenarioComponentIds — now aliases of these) and from the
        // literal [ComponentId(n)] attributes. ⛔ NO value changed (recordings and the wire keep their ids). Rail: ComponentIdCatalogueTests.
        // from BehaviorApplicationComponentIds
        public const int BTreeTraceWorkingMemory = 146;
        public const int HsmTraceWorkingMemory = 147;
        public const int DebugState = 148;
        public const int BehaviorStartRecord = 154;
        public const int BehaviorOwnedPart = 155;
        public const int BehaviorFaultLatch = 156;
        // from GeographicComponentIds
        public const int GroundClampingConfig = 77;
        public const int TerrainClampBaseline = 78;
        public const int TerrainQueryBatchData = 79;
        // from HrotComponentIds
        public const int EntityDamage = 161;
        public const int ActiveMissionPlan = 162;
        public const int RetiredPlayerHealthState = 165;
        public const int ActivePerspective = 166;
        public const int MapSymbolOverride = 167;
        public const int RoutePlan = 168;
        public const int PersonalRouteRef = 169;
        public const int RouteTrajectoryCache = 170;
        public const int InitialPassengersIntent = 177;
        public const int InitialVehicleIntent = 178;
        public const int InitialHierarchyIntent = 179;
        public const int InitialRouteIntent = 180;
        public const int InitialTargetsIntent = 181;
        public const int GlobalDebugSettings = 185;
        public const int CanvasContextMenuState = 186;
        public const int InitialBlueprintsIntent = 187;
        // 241 — RETIRED (was InitialDeviceLinksIntent, SD-S5b WIP): DeviceLinks holds EntityLinks, resolved by the one load walker (R-184). Do not reuse.
        // from NavigationContractsComponentIds
        public const int NavigationIntent = 67;
        public const int NavigationStatus = 68;
        public const int NavAgentProfile = 257;
        public const int NavigationCorridorMuscle = 258;
        public const int NavigationCorridorPreview = 259;
        public const int NavigationPathDetailsBuffer = 260;
        public const int CrowdAgent = 261;
        public const int CrowdMotorIntent = 265;
        // from PerceptionApplicationComponentIds
        public const int SensorContactList = 172;
        public const int ActiveSensorTracks = 173;
        // from ReplayComponentIds
        public const int EpisodeTag = 84;
        public const int EpisodeReplayTag = 85;
        // from ScenarioComponentIds
        public const int ScenarioIgnoreTag = 200;
        // from UtilityApplicationComponentIds
        public const int UtilityDebugFlags = 149;
        public const int UtilityTraceWorkingMemory = 150;
        public const int UtilityResultBuffer = 151;
        // from NavFakeIds (the fake navigation backend, Fdp.Toolkits Navigation/Fake)
        public const int FakeNavmeshState = 262;
        public const int FakeCrowdGlobalState = 263;
        public const int FakeCrowdAgentState = 264;
        public const int FakeBrainPathCacheEntry = 267;
        public const int FakePathRegistryStats = 268;
        public const int FakeVolumetricState = 269;
        // from literal [ComponentId(n)] attributes
        public const int Velocity = 230;   // Fdp.Toolkits Geographic
        public const int MissionAdapterState = 129;   // Hrot.CGF
        public const int BpComponentDemo = 188;   // Hrot.AI.Behaviors demo
        public const int BpCollectionDemo = 189;   // Hrot.AI.Behaviors demo
        public const int BpManagedCollectionDemo = 190;   // Hrot.AI.Behaviors demo
        public const int BpFixedListDemo = 191;   // Hrot.AI.Behaviors demo
        public const int BpGenListDemo = 192;   // Hrot.AI.Behaviors demo
    }
}
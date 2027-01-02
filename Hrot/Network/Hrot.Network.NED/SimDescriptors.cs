using System;
using System.Collections.Generic;
using CycloneDDS.Schema;
using Hrot.NED.Common;
using Hrot.NED.Messages;

namespace Hrot.NED.Descriptors
{

    // The entity pose: ONE topic carrying position, orientation, velocity and angular velocity, in ONE frame.
    //
    // ⭐ AQ107 B + D (docs/blueprints/Architect_Question_107_NED_Wire_Frame_And_Names.md §3, §4 rows B / D; R-4092): every
    //   value is in the LOCAL ENU frame — X east, Y north, Z up, metres at the terrain origin (the ECS `SimTransform` frame).
    //   ⛔ Not geodetic any more, and no Euler angles: a receiver copies the fields into its ECS; a gateway (DIS / HLA) converts
    //   with one rigid transform fixed by the origin. The shape REPLACES the former lat/lon `GeoPoint`, Euler-degree
    //   `EulerOri`, azimuth/elevation `AngularVector` velocity, the always-zero acceleration and the `DateTime` stamp.
    //   Name and topic QoS are unchanged.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.BestEffort, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct WorldPos
    {
        // Primary Key: Which entity is being modified?
        [DdsKey]
        public int EntityId;

        // Cluster-synced SIMULATION time (seconds) at which the sender sampled this pose — the anchor dead reckoning ages from
        // (`simNow - SimTime`). Time of day = `EntityScenarioClock` UTC at sim 0 + SimTime (W-4).
        public double SimTime;

        // Position [m], local ENU.
        public Vec3d Position;

        // Orientation as the quaternion VECTOR part (x, y, z); w is implied: w = +sqrt(max(0, 1 - |v|^2)). The sender
        // canonicalises w >= 0 (negates q when w < 0), so an ALL-ZERO struct is the identity rotation, never NaN.
        // 📐 One encoder/decoder: Fdp.Toolkit.Replication.Components.QuaternionWireCodec.
        public OrientationQuat OrientationXyz;

        // Linear velocity [m/s], local ENU (`SimVelocity.Linear` as is).
        public Vec3f Velocity;

        // Angular velocity [rad/s] about the local ENU axes — X east, Y north, Z up (`SimVelocity.Angular` as is; AQ107 §5a).
        public Vec3f AngularVelocity;
    }



    // The authoritative node's Health for the whole entity.
    //
    // ⭐⭐⭐ CARRIES Current AND Max — NOT A PRECALCULATED PERCENTAGE.
    //    🔒 User ruling, 2026-09-05: "Max Health (== Max Damage) ... is usually selectable in scenario
    //    and TKB should be just a fallback if not set in scenario, so having both Max and Current makes
    //    sense as ECS component AND network descriptor, no precalculated percentages."
    //
    // ⛔ WHY Max MUST TRAVEL, and it is the whole reason this descriptor changed.
    //    `Health` is seeded per-node by CombatTkbTranslator:40 from the TKB platform definition, and a
    //    scenario-authored override (hill-attack sets {50,50}) exists ONLY on the node that loaded the
    //    scenario. 📐 Measured 2026-09-05 on a live --mode all: entity 1006 read Health 50/50 on CGF
    //    (the Brain, which applies damage) and 3000/3000 on SimHost and IG. ⇒ a percentage computed
    //    against a per-node Max is meaningless across nodes; shipping the pair makes the receiver's copy
    //    identical to the authority's by construction.
    //
    // ⚠ The topic and descriptor ordinal keep the historical `EntityDamage` name so the wire identity
    //   (dtEntityDamage = 30) is unchanged. The PAYLOAD is health, not damage.
    // 📄 docs/designs/brain-split/BS-1-DESIGN.md §6.5 · Blueprint_Issues_Tracker CE-196.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDamage
    {
        // Primary Key: Which entity is being modified?
        [DdsKey]
        public int EntityId;

        /// <summary>Current hit points on the authoritative node. 0 = destroyed.</summary>
        public float Current;

        /// <summary>Maximum hit points — the scenario's value when it authored one, else the TKB default.</summary>
        public float Max;

        /// <summary>⭐ <c>CE-4661</c> (thermal TD-7) — APPENDED (R-169): the sim time the derived injury state last changed (a dead body's time of death),
        /// <c>Health.StateSince</c> as its owner stamped it. A late joiner gets it with the rest of the sample.</summary>
        public double StateSince;

        /// <summary>⭐ <c>CE-4670</c> (vehicle appearance VA-7 / VA-12) — APPENDED (R-169): HOW the vehicle was destroyed, the wire's own enum (R-4295):
        /// 0 none / not destroyed · 1 knocked out (hull intact) · 2 burnt out · 3 catastrophic (the ammunition went up, the turret thrown).</summary>
        public byte Destruction;
    }

    // ⭐ Buildings Stage 5b — a terrain DOOR's live state, published by the door's owner, applied on every other node, and mirrored
    //   into each node's TerrainWorld (sight, fire, the 5c path filter). 📄 docs/DESIGN_Building_Interiors.md §3a, §3j.
    //   ⭐ The KEY rides along: it is static, but a replica needs it to know WHICH terrain door the entity stands for (§3b K2 — a
    //   string, never a number). TransientLocal + KeepLast(1) keyed by entity: a late joiner gets every door's current state.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityDoorState
    {
        [DdsKey]
        public int EntityId;

        /// <summary><c>TerrainDoorState</c>: 0 Closed · 1 Open · 2 Locked · 3 Destroyed (CE-3290: Closed is 0, the default).</summary>
        public byte State;

        /// <summary>The terrain-object key, <c>"&lt;terrain&gt;/&lt;building&gt;/&lt;doorId&gt;"</c>.</summary>
        public string Key;
    }

    /// <summary>⭐ CE-4391 S-1 — one breach of <see cref="EntityBuildingDamage"/>: the panel's index WITHIN its building (⚠ LOCAL — <c>BuildingPanelIndex.ToLocal</c>; CE-4417 O-3: never a world's global index, which
    /// differs between two worlds that assemble the same house differently; CE-4427 R-2), the rectangle on the panel (metres along it from its A end; absolute Z) and <c>BreachKind</c> (0 Hole · 1 Passage).</summary>
    [DdsStruct]
    public partial struct DdsWallBreach
    {
        /// <summary>The panel's rank among its building's panels (LOCAL to the building named by <see cref="EntityBuildingDamage.Key"/>) — the receiver maps it with <c>BuildingPanelIndex.ToGlobal</c> in ITS world.</summary>
        public int Panel;
        public float From;
        public float To;
        public float Bottom;
        public float Top;
        public byte Kind;
        /// <summary>⭐ CE-11051 — when it was made or last widened (sim seconds; 0 = from a save) and its blast point (terrain-local metres).</summary>
        public double MadeAt;
        public float BlastX;
        public float BlastY;
        public float BlastZ;
        /// <summary>⭐ CE-11054 — what made it (<c>BreachCause</c>: 0 unknown, 1 detonation, 2 ram, 3 blade, 4 push), the explosive kg the breach rule used (0 = contact) and the acting vehicle's network id (0 = none).</summary>
        public byte Cause;
        public float ExplosiveKg;
        public int Actor;
    }

    // ⭐ CE-4391 S-1 (docs/DESIGN_Terrain_Import_UTM.md §8.2 B-11) — a building's wall breaches, published by the node that decided them (it owns the entity;
    //   no group) and applied on every other node, whose DoorStates.Damage unions every such entity. The KEY rides along (a replica needs it to know WHICH
    //   terrain building the entity stands for — the EntityDoorState shape). Reliable + TransientLocal + KeepLast(1) keyed by entity: a late joiner gets every
    //   damaged building's breaches.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityBuildingDamage
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The SENDER's index of the building (diagnostic only: a receiver resolves the building by <see cref="Key"/> — the worlds may order buildings differently, CE-4417).</summary>
        public int Building;

        /// <summary><c>BuildingDamage.Collapsed</c> (S-2): 0 standing · 1 collapsed.</summary>
        public byte Collapsed;

        /// <summary>The terrain-object key, <c>"&lt;terrain&gt;/&lt;building label&gt;"</c>.</summary>
        public string Key;

        [DdsManaged] public List<DdsWallBreach> Breaches;

        /// <summary>⭐ CE-11051 — when the building collapsed (sim seconds; 0 = not collapsed, or from a save).</summary>
        public double CollapsedAt;

        /// <summary>⭐ CE-11054 — what collapsed it (<c>BreachCause</c>), its blast point (terrain-local metres) and the explosive kg; meaningless while <see cref="Collapsed"/> is 0.</summary>
        public byte CollapseCause;
        public float CollapseBlastX;
        public float CollapseBlastY;
        public float CollapseBlastZ;
        public float CollapseKg;
    }

    /// <summary>⭐ CE-5033 (glass windows GW-2) — one damaged window of <see cref="EntityWindowDamage"/>: its panel WITHIN the building (LOCAL, as a breach's), its opening on
    /// that panel, its hits (1, 2; 3 = broken) and its two cracks (u, v on the pane, 0..255).</summary>
    [DdsStruct]
    public partial struct DdsWindow
    {
        public int Panel;
        public byte Opening;
        public byte Hits;
        public byte U0;
        public byte V0;
        public byte U1;
        public byte V1;
        /// <summary>⭐ CE-11051 — the sim time (s) of its last hit (0 = from a save).</summary>
        public double HitAt;
    }

    // ⭐ CE-5033 (docs/DESIGN_Glass_Windows.md D-3) — a building's damaged window panes, on its damage entity, published by the node that decided them and applied on every
    //   other node (DoorStates.Windows unions every such entity). The KEY rides along (the EntityBuildingDamage shape). Reliable + TransientLocal + KeepLast(1): a late
    //   joiner gets every damaged window.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityWindowDamage
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The SENDER's index of the building (diagnostic only: a receiver resolves it by <see cref="Key"/>).</summary>
        public int Building;

        /// <summary>The terrain-object key, <c>"&lt;terrain&gt;/&lt;building label&gt;"</c>.</summary>
        public string Key;

        [DdsManaged] public List<DdsWindow> Windows;
    }

    /// <summary>⭐ CE-4591 (P-4) — one crater of <see cref="EntityGroundDamage"/>: its centre (terrain-local — the same terrain on every node, no index to resolve), its bowl, rim and birth.</summary>
    [DdsStruct]
    public partial struct DdsCrater
    {
        public float X;
        public float Y;
        public float Radius;
        public float Depth;
        public float Rim;
        /// <summary>Seconds of sim time it was made (<c>Crater.BornAt</c>).</summary>
        public double BornAt;
        /// <summary><c>CraterKind</c>: 1 Small · 2 Large.</summary>
        public byte Kind;
    }

    // ⭐ CE-4591 (P-4; docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-7, V-7) — one ground cell's craters, published by the node that decided them (it owns the
    //   entity; no group) and applied on every other node, whose DoorStates.Craters unions every such entity. Reliable + TransientLocal + KeepLast(1) keyed by entity:
    //   a late joiner gets every crater.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityGroundDamage
    {
        [DdsKey]
        public int EntityId;
        public int CellX;
        public int CellY;
        [DdsManaged] public List<DdsCrater> Craters;
    }

    // ⭐ CE-4624 MS-T2 (minefields §3a, §6.1) — the minefield (authored: parameters + lanes), its ground-truth strikes and a side's knowledge of it. Reliable + TransientLocal +
    //   KeepLast(1) keyed by entity: a late joiner gets every field, strike and cell. Field / subject ids travel as the two halves of the stable Guid.
    [DdsStruct]
    public partial struct DdsMinefieldLane
    {
        public float Ax;
        public float Ay;
        public float Bx;
        public float By;
        public float Width;
        public byte ClearedBySidePlus1;
        public int KnownToSides;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityMinefield
    {
        [DdsKey]
        public int EntityId;
        /// <summary><c>MineType</c>: 1 anti-personnel · 2 anti-tank · 3 mixed.</summary>
        public byte MineKind;
        public byte AntiHandling;
        public byte LaneCount;
        public float SpacingM;
        public float OrientationDeg;
        public int Seed;
        public int KnownAtStartSides;
        [DdsManaged] public List<DdsMinefieldLane> Lanes;
    }

    /// <summary>⭐ CE-4624 — one struck / cleared mine of <see cref="EntityMinefieldStrikes"/>: its lattice (row, col) and how it went (1 struck · 2 cleared).</summary>
    [DdsStruct]
    public partial struct DdsMineGone
    {
        public int Row;
        public int Col;
        public byte How;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityMinefieldStrikes
    {
        [DdsKey]
        public int EntityId;
        public long FieldLo;
        public long FieldHi;
        public int Chunk;
        [DdsManaged] public List<DdsMineGone> Mines;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityMinefieldKnowledge
    {
        [DdsKey]
        public int EntityId;
        public byte SubjectKind;
        public byte SidePlus1;
        public byte Kind;
        public byte State;
        public byte Source;
        public byte Marked;
        public int Chunk;
        public long SubjectLo;
        public long SubjectHi;
        public int ObjectIndex;
        public double LearnedAt;
        /// <summary>The 2-bit grid (60 × 64 cells, 960 bytes) packed four bytes to an int, little-endian.</summary>
        [DdsManaged] public List<int> Cells;
    }

    /// <summary>⭐ CE-2468 (DESIGN_Minefields.md §9b) — a side's knowledge of ONE place under fire: the shared place-knowledge header + cause, the frozen point, the range and the enemy strength. Fixed size.</summary>
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityUnderFireKnowledge
    {
        [DdsKey]
        public int EntityId;
        public byte SubjectKind;
        public byte SidePlus1;
        public byte Kind;
        public byte State;
        public byte Source;
        public byte Marked;
        public int Chunk;
        public long SubjectLo;
        public long SubjectHi;
        public int ObjectIndex;
        public double LearnedAt;
        public byte Cause;
        public float PointX;
        public float PointY;
        public float PointZ;
        public float RangeM;
        public float EnemyStrength;
    }

    /// <summary>⭐ CE-4624 MS-T4 — one cleared lane of <see cref="EntityMinefieldLanes"/>: its segment, width and the clearing side + 1.</summary>
    [DdsStruct]
    public partial struct DdsClearedLane
    {
        public float Ax;
        public float Ay;
        public float Bx;
        public float By;
        public float Width;
        public byte SidePlus1;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityMinefieldLanes
    {
        [DdsKey]
        public int EntityId;
        public long FieldLo;
        public long FieldHi;
        public int Chunk;
        [DdsManaged] public List<DdsClearedLane> Lanes;
    }

    // ⭐ CE-6016 (devices §3.13h LS-5) — the scenario's LETHALITY SCALES (LethalitySettings) on the World Environment, the Brain group's, applied on every other node: the TrafficDemand shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLethalitySettings
    {
        [DdsKey]
        public int EntityId;
        public float DroneEnduranceScale;
        public float ArmourScale;
    }

    // ⭐ CE-6569 — the scenario's FIBRE-OPTIC SHARE (FibreOpticShare: the share, and the deconflicted switch of CE-13044) on the World Environment, the Brain group's, applied on every other node: the EntityLethalitySettings shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFibreOpticShare
    {
        [DdsKey]
        public int EntityId;
        public float Share;
        public byte Deconflicted;
    }

    // ⭐ CE-6677 (ui's NOTE_Ui_To_Backend_Respawn_Delay_Descriptor) — the scenario's GAMEPLAY SETTINGS (GameplaySettings: the respawn delay, Player Join D-14) on the World Environment,
    //   the Brain group's, applied on every other node: the EntityFibreOpticShare shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityGameplaySettings
    {
        [DdsKey]
        public int EntityId;
        public float RespawnDelaySeconds;
    }

    // ⭐ CE-6512 (training §48 LR-1) — a brain's ask to put a body at a point (PlaceRequest), the Brain group's, applied on every other node (the node that owns the body's SimTransform reads it): the ManualDrive shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityPlaceRequest
    {
        [DdsKey]
        public int EntityId;
        public float PosX;
        public float PosY;
        public float PosZ;
        public float Yaw;
        public uint Seq;
    }

    // ⭐ CE-13030 (Drone_War §6.2a) — a soldier's "watching the sky" mark (AirWatch), the Brain group's, applied on every other node (the perception node reads it): the PlaceRequest shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAirWatch
    {
        [DdsKey]
        public int EntityId;
        public byte On;
    }

    // ⭐ CE-13110 (naval §10.10) — the ship a squad's men are still aboard (StowedAboard), the Brain group's, applied on every other node: the DroneHqLink shape. Keyed by the squad's
    //   network id. Ordinal 278. ⚠ Removal of the component is NOT carried (CE-13111 removes it).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityStowedAboard
    {
        [DdsKey]
        public int EntityId;
        public int ShipNetworkId;   // the ship's network id, 0 = none
    }

    // ⭐ CE-19010 — a hull's water and depth (HullFlooding), the Muscle group's, applied on every other node: the brain of a submarine knows its depth from it (R-2037: it reads no world geometry).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityHullState
    {
        [DdsKey]
        public int EntityId;
        public float Flooding;
        public float SettledM;
        public float DepthM;
        public float SinkingMps;
    }

    // ⭐ CE-19010 — a submarine's ordered depth (DiveOrder), the Brain group's, applied on every other node (the node that moves it reads it): the RamOrder shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDiveOrder
    {
        [DdsKey]
        public int EntityId;
        public float DepthM;
        public byte Standing;
        public byte Quick;
    }

    // ⭐ CE-4622 K-2 — a hull's ram order (RamOrder), the Brain group's, applied on every other node (the node that moves the hull reads it): the MineClearing shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityRamOrder
    {
        [DdsKey]
        public int EntityId;
        public byte Active;
        public byte Crowd;
        public int TargetNetId;
    }

    // ⭐ CE-4624 MS-T4 — a mine clearer's tool marker (MineClearing), the Brain group's, applied on every other node (the Muscle that clears reads it): the BladeCut shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityMineClearing
    {
        [DdsKey]
        public int EntityId;
        public byte Active;
        public byte Tool;
        public float WidthM;
        public float ToX;
        public float ToY;
        public float ToZ;
    }

    // ⭐ CE-4693 (BL-S3) — a bridge engineer's span (BridgeCarried), the Brain group's, applied on every other node (the mover reads the order): the MineClearing shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityBridgeCarried
    {
        [DdsKey]
        public int EntityId;
        public byte Count;
        public byte Order;
        public long BridgeType;
        public float NearX;
        public float NearY;
        public float NearZ;
        public float FarX;
        public float FarY;
        public float FarZ;
        public int TargetNetId;
        public byte Refusal;
        public float GapM;
    }

    // ⭐ CE-4603 (B-6) — one cell's felled lone trunks (their centimetre keys), the felling node → every node. Reliable + TransientLocal + KeepLast(1).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityTreeDamage
    {
        [DdsKey]
        public int EntityId;
        public int CellX;
        public int CellY;
        /// <summary>X0, Y0, X1, Y1, … — each felled trunk's centre in centimetres.</summary>
        [DdsManaged] public List<int> Trunks;
        /// <summary>⭐ CE-11110 — per trunk, in <see cref="Trunks"/>' order: when it fell and which way its crown fell (<see cref="DdsTreeFall"/>; <c>At</c> 0 = from a save, no fall known).</summary>
        [DdsManaged] public List<DdsTreeFall> Falls;
    }

    /// <summary>⭐ CE-11110 — one felled trunk's fall of <see cref="EntityTreeDamage"/>: <c>At</c> sim seconds (0 = felled in a loaded save — <c>Yaw</c> meaningless),
    /// <c>Yaw</c> radians, ENU, counter-clockwise from east — the way the crown fell (away from a burst, along a hull's travel).</summary>
    [DdsStruct]
    public partial struct DdsTreeFall
    {
        public double At;
        public float Yaw;
    }

    /// <summary>⭐ CE-11116 — one collapsed solid building of <see cref="EntitySolidDamage"/>: its centre key (centimetres), when (sim seconds), why (<c>BreachCause</c>) and the blast point.</summary>
    [DdsStruct]
    public partial struct DdsSolidCollapse
    {
        public int X;
        public int Y;
        public float At;
        public byte Cause;
        public float BlastX;
        public float BlastY;
        public float BlastZ;
    }

    // ⭐ CE-11116 (R-11025) — one cell's collapsed SOLID buildings (garages, sheds), the node that decided them → every node. Reliable + TransientLocal + KeepLast(1), the EntityTreeDamage shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntitySolidDamage
    {
        [DdsKey]
        public int EntityId;
        public int CellX;
        public int CellY;
        [DdsManaged] public List<DdsSolidCollapse> Solids;
    }

    /// <summary>⭐ CE-4664 (thermal drivers TD-14) — one warm stand of <see cref="EntityGroundHeatMarks"/>: the footprint (terrain-local), the hot end, when it stood, the engine time, the power class.</summary>
    [DdsStruct]
    public partial struct DdsHeatMark
    {
        /// <summary><c>HeatMarkKind</c>: 1 VehicleStand · 2 BurnedArea · 3 BodyImprint.</summary>
        public byte Kind;
        public float X;
        public float Y;
        /// <summary>Radians.</summary>
        public float Heading;
        public float Length;
        public float Width;
        /// <summary><c>HeatMarkEnd</c>: 0 none · 1 front · 2 rear.</summary>
        public byte HotEnd;
        /// <summary>Seconds of sim time.</summary>
        public double StandSince;
        public double LeftAt;
        public float EngineOnSeconds;
        /// <summary><c>ThermalPowerClass</c>: 1 car · 2 truck · 3 tank · 4 aircraft.</summary>
        public byte PowerClass;
    }

    // ⭐ CE-4664 (thermal drivers TD-14; docs/designs/thermal/DESIGN_Thermal_Drivers.md §4b) — one ground cell's warm vehicle stands, the node that moves the vehicles →
    //   every node (an image generator included). Reliable + TransientLocal + KeepLast(1) keyed by entity: a late joiner gets every mark still warm. The crater shape.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityGroundHeatMarks
    {
        [DdsKey]
        public int EntityId;
        public int CellX;
        public int CellY;
        [DdsManaged] public List<DdsHeatMark> Marks;
    }

    // ⭐ CE-10000 (air lane, AC-2; DESIGN_Air_Combat §4b) — a fighter's air-combat ORDER (AirCombatSteer), its brain → the motion node; the target, the
    //   arena as network ids (0 = none). Reliable + TransientLocal + KeepLast 1, keyed by entity, sent on change (the BladeCut shape).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAirCombatSteer
    {
        [DdsKey] public int EntityId;
        public byte Manoeuvre;
        public byte Lapse;
        public int Target;
        public int Arena;
        public float PointX;
        public float PointY;
        public float PointZ;
        public float Throttle;
        public float FloorAgl;
        public float MaxG;
    }

    // ⭐ CE-10000 (air lane, AC-2 / AC-9a) — a fighter's REPORT (FighterPilotState), the motion node → every node (the brain's missile defence, the
    //   looks' afterburner and vortex trails). Sent on a change of its rounded values (0.1 g, 1 m, 1°, 0.1 s) — a few samples a second in a turn.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFighterPilotState
    {
        [DdsKey] public int EntityId;
        public float GLoad;
        public float Throttle;
        public byte GcasActive;
        public ushort GcasCount;
        public float MinAgl;
        public byte Inbound;
        public float ThreatBearingDeg;
        public byte ThreatSeeker;
        public float ThreatClosureMps;
        public float ThreatTtiS;
        public double LastDitchAt;
        public byte Defeated;
        public float SpeedMps;
    }

    // ⭐ CE-10000 (air lane, AC-10) — the air-combat ARENA (AirArena), its creator's brain → every node. Reliable + TransientLocal + KeepLast 1.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAirArena
    {
        [DdsKey] public int EntityId;
        public float CentreX;
        public float CentreY;
        public float CentreZ;
        public float RadiusM;
        public float FloorAglM;
        public float CeilingAglM;
        public float MaxShotRangeM;
        public float StalemateSeconds;
        public byte LapsesOff;
        public double LastHitAt;
    }

    // ⭐ CE-4601 (B-4) — a bulldozer's blade-cut marker (BladeCut), published by the owner of dtBladeCut (the Brain group) on change, applied on every other node.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityBladeCut
    {
        [DdsKey]
        public int EntityId;
        public byte Active;
        public byte Target;
        public float AtX;
        public float AtY;
        public float AtZ;
        public float PushSeconds;
    }

    // ⭐ Weapon systems WS-1 (W-C, R-136; docs/designs/weapons/DESIGN_Weapon_Systems.md §2) — a weapon system's deploy state (Stowed ·
    //   Deploying · Deployed · Packing), published by the node owning dtWeaponSystemState (its brain group) on change and applied on every
    //   other node (the drawing and the fire gate read it). Reliable + TransientLocal + KeepLast(1) keyed by entity, like the door: a late
    //   joiner gets every weapon's current state.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityWeaponSystemState
    {
        [DdsKey]
        public int EntityId;

        /// <summary><c>WeaponDeploy</c>: 0 Stowed · 1 Deploying · 2 Deployed · 3 Packing.</summary>
        public byte Deploy;

        /// <summary>Sim time (s) a Deploying / Packing ends.</summary>
        public double Until;
    }

    // ⭐ CE-3216 S1-0 (R-3012; docs/designs/weather/DESIGN_Weather_And_Time.md W-4, W-8) — the scenario clock (the authored START TIME)
    //   on the World Environment entity, published by its owner (the creating Brain) on change and applied on every other node. Every
    //   node then derives UTC = start + its own synced sim time (ScenarioTime.Utc) — nothing is sent per frame. Reliable +
    //   TransientLocal + KeepLast(1) keyed by entity, like the door: a late joiner gets the current start time.
    // ⭐ AQ93 §12 N4 (R-4056) — the scenario's TRAFFIC SETTINGS (TrafficDemand), published by the owner of the Traffic group (the
    //   traffic node the creating Brain granted it to; the Brain itself when no traffic node exists) on change, applied everywhere else.
    //   Reliable + TransientLocal + KeepLast(1) keyed by entity, like the scenario clock: a late joiner gets the current settings.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityTrafficDemand
    {
        [DdsKey]
        public int EntityId;

        /// <summary><c>TrafficDemand.TargetCars</c>.</summary>
        public int TargetCars;

        /// <summary><c>TrafficDemand.Seed</c>.</summary>
        public uint Seed;

        /// <summary><c>TrafficDemand.StepSeconds</c>.</summary>
        public float StepSeconds;

        /// <summary>⭐ AQ93 §15 K1 — <c>TrafficDemand.TargetPedestrians</c>.</summary>
        public int TargetPedestrians;

        /// <summary><c>TrafficDemand.ShotPanicRadius</c>.</summary>
        public float ShotPanicRadius;

        /// <summary><c>TrafficDemand.BlastPanicRadius</c>.</summary>
        public float BlastPanicRadius;

        /// <summary><c>TrafficDemand.MaxConverted</c>.</summary>
        public int MaxConverted;

        /// <summary>⭐ CE-2408 (APPENDED, R-169) — <c>TrafficDemand.CarSpawnPerStep</c>.</summary>
        public int CarSpawnPerStep;

        /// <summary>⭐ CE-13446 B-1 (APPENDED) — <c>TrafficDemand.Hourly</c>, a byte per hour in tenths (0–25.5), hours 0–7 · 8–15 · 16–23 low byte first.</summary>
        public ulong Hourly0;
        public ulong Hourly1;
        public ulong Hourly2;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityScenarioClock
    {
        [DdsKey]
        public int EntityId;

        /// <summary>UTC ticks at sim time 0 (<c>ScenarioClock.StartUtcTicks</c>).</summary>
        public long StartUtcTicks;

        /// <summary>⭐ AQ107 I — the display offset from UTC, SECONDS (the ECS <c>ScenarioClock.DisplayUtcOffsetMinutes</c> × 60; a zone is up to ±14 h =
        /// ±50 400 s, so it is an <c>int</c>).</summary>
        public int DisplayUtcOffsetSeconds;
    }

    // ⭐ rules S1-a (docs/DESIGN_Scenario_Rules.md §00.8, SR-120) — an objective / measure / trigger's STATUS (ObjectiveStatus + the subject / parent
    //   of ObjectiveLinks as net ids), published by the owner (its own Brain) on change, applied on every other node. A state change goes at once;
    //   progress-only changes at most twice a second. The display fields (Title, Kind, Required, Scored, Weight, VisibleSides) are a projection of the
    //   params, so a HUD reads one topic and never parses JSON — ⛔ never written back. Reliable + TransientLocal + KeepLast(1) keyed by entity, like
    //   the scenario clock. Managed: it carries three short strings.
    [DdsTopic]
    [DdsIdlFile("hrot-scenario-rules")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityObjectiveStatus
    {
        [DdsKey]
        public int EntityId;

        /// <summary><c>ObjectiveRole</c>: 0 Objective · 1 Measure · 2 Trigger.</summary>
        public byte Role;
        /// <summary><c>ObjectiveState</c>: 0 Pending · 1 Active · 2 Achieved · 3 Failed · 4 Inactive · 5 Skipped · 6 NotObserved (CE-4744).</summary>
        public byte State;
        /// <summary>1 = final: the exercise closed it.</summary>
        public byte Closed;
        /// <summary>The owning side (<c>ForceId</c>).</summary>
        public byte Owner;
        public int ProgressCur;
        public int ProgressNeed;
        public float Value;
        public float Target;
        /// <summary>0..1.</summary>
        public float Score;
        public float Points;
        /// <summary>Sim time (s) of the last state change.</summary>
        public double ChangedAt;
        /// <summary>A short text: "held 60 s, 5 Blue / 0 Red".</summary>
        public string Reason;
        /// <summary>The subject's network id (<c>ObjectiveLinks.Subject</c>); 0 = none.</summary>
        public int Subject;
        /// <summary>The parent objective's network id (<c>ObjectiveLinks.Parent</c>); 0 = none.</summary>
        public int Parent;
        /// <summary>Triggers: times fired.</summary>
        public int FireCount;
        /// <summary>Triggers: sim time (s) of the last firing.</summary>
        public double LastFired;
        /// <summary>⭐ rules S2-c: <c>TriggerState</c> (Disarmed 0 · Armed · Holding · Waiting · Acting · Fired · Cooldown · Done 7); a trigger only.</summary>
        public byte TriggerState;
        public string Title;
        public string Kind;
        public byte Required;
        public byte Scored;
        public float Weight;
        /// <summary>Bit mask by <c>ForceId</c> value.</summary>
        public byte VisibleSides;
        /// <summary>⭐ rules V-1 (§00.10): the network ids a trigger's <c>when</c> names (≤ 8; null = none).</summary>
        [DdsManaged] public List<int> DependsOn;
        /// <summary>⭐ rules V-1: the network ids a trigger's <c>do</c> steps target (≤ 8; null = none).</summary>
        [DdsManaged] public List<int> ActsOn;
        /// <summary>⭐ rules V-2: the authored timing (s; 0 = none) — a trigger's hold / delay / cooldown, every kind's deadline.</summary>
        public float HoldFor, Delay, Cooldown, Deadline;
        /// <summary>⭐ rules V-2: sim s of the next thing the owner knows will happen; 0 = unknown.</summary>
        public double ExpectedAt;
        /// <summary>⭐ rules S4 E-3: the evaluation group (mission · fire · reports · conduct …); "" = none. A display field, goes at once.</summary>
        public string Group;
        /// <summary>⭐ CE-4302 — the phase order of a trigger marked as an operation phase (0 = none).</summary>
        public byte Phase;
        /// <summary>⭐ rules S4 ②: the pass mark (0..1) — GO / NO-GO is <c>Score ≥ Pass</c>. A display field, goes at once.</summary>
        public float Pass;
        /// <summary>⭐ rule editor ①: a trigger's running <c>do</c> step (1-based) and the list's length; 0 / 0 when not acting. A state field, goes at once.</summary>
        public byte StepCur, StepCount;
        /// <summary>⭐ G-8 (CE-4230): a capture point's facts — 1 = a capture point; the side (<c>ForceId</c>) whose clock runs against the owner (0 = none); the area's bounding circle (centre = a <c>WorldPoint</c>, floats like every position here). Display fields, go at once.</summary>
        public byte Capture;
        public byte Challenger;
        public float AreaX, AreaY, AreaZ;
        public float AreaRadius;
        /// <summary>⭐ CE-4238 follow-up: 1 = the trigger's <c>do</c> list holds an <c>EndExercise</c> step (static; a display field, goes at once).</summary>
        public byte EndsExercise;
    }

    // ⭐ rules S2-e (docs/DESIGN_Scenario_Rules.md §00.9, SR-122) — the exercise's RESULT: the phase (Running / Closing / Ended), when it ended, why, and the
    //   outcome per side. State on the World Environment, published by the owner (its Brain) on change, applied on every other node, whose ingress raises the
    //   local ExerciseEndedEvent ONCE when the phase becomes Ended. Same QoS and shape as the scenario clock. Managed: it carries the reason.
    [DdsTopic]
    [DdsIdlFile("hrot-scenario-rules")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityExerciseResult
    {
        [DdsKey]
        public int EntityId;
        /// <summary><c>ExercisePhase</c>: 0 Running · 1 Closing · 2 Ended.</summary>
        public byte Phase;
        /// <summary>Sim time (s) it ended.</summary>
        public double EndedAt;
        public string Reason;
        /// <summary>Per side: <c>SideOutcome</c> (0 None · 1 Win · 2 Lose · 3 Draw), points, score — Friend, Hostile, Neutral.</summary>
        public byte FriendOutcome;
        public float FriendPoints;
        public float FriendScore;
        public byte HostileOutcome;
        public float HostilePoints;
        public float HostileScore;
        public byte NeutralOutcome;
        public float NeutralPoints;
        public float NeutralScore;
    }

    /// <summary>⭐ rules V-3 — one leaf of <see cref="EntityRuleLeaves"/>: its label, whether it holds (0/1) and its measured number.</summary>
    [DdsStruct]
    public partial struct DdsRuleLeaf
    {
        [DdsManaged] public string Label;
        public byte Value;
        public float Measured;
    }

    // ⭐ rules V-3 (docs/DESIGN_Scenario_Rules.md §00.10) — a trigger's `when` LEAVES with their live values (≤ 8), for the rules view. State, keyed by the trigger entity, published by its
    //   owner (the Brain that runs it) on change — the owner SAMPLES them at most twice a second and ONLY while the node feature ui.rules-live-values is on, so on a node nobody watches nothing
    //   is written and nothing flows (the last sample stays when it is switched off). Same QoS as the status topic. Managed: it carries the labels.
    [DdsTopic]
    [DdsIdlFile("hrot-scenario-rules")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityRuleLeaves
    {
        [DdsKey]
        public int EntityId;
        /// <summary>The leaves (≤ 8; null = none yet); the count is the list's.</summary>
        [DdsManaged] public List<DdsRuleLeaf> Leaves;
    }

    // ⭐ CE-3216 S1 (R-3012; docs/designs/weather/DESIGN_Weather_And_Time.md §1, W-0…W-3) — AUTHORED weather (WeatherConditions): the global
    //   weather on the World Environment, a regional one on a Weather Region. Published by the owner (the creating Brain) on change, applied
    //   on every other node; every node derives the weather at any point itself (WeatherField). Flat fields (the dtPartDamage shape): 8 wind
    //   levels, 4 cloud layers. Reliable + TransientLocal + KeepLast(1) keyed by entity: a late joiner gets the current weather.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityWeather
    {
        [DdsKey]
        public int EntityId;

        // ⭐ AQ107 I — SI on the wire (the ECS WeatherConditions keeps °C / K per km / hPa / mm per h; the translator converts):
        /// <summary>The daily mean air temperature at the ground, KELVIN.</summary>
        public float GroundTemperature;
        /// <summary>Temperature fall with height, kelvin per METRE (ICAO standard 0.0065).</summary>
        public float LapseRate;
        /// <summary>Sea-level pressure, PASCAL (standard 101 325).</summary>
        public float SeaLevelPressure;
        /// <summary>Relative humidity, 0…1.</summary>
        public float RelativeHumidity;
        public float VisibilityM;
        public float FogTopM;
        public float FogVisibilityM;
        public byte Precipitation;
        /// <summary>⭐ AQ107 I — the precipitation rate, metres per SECOND (ECS: mm per hour; 1 mm/h = 2.78e-7 m/s).</summary>
        public float PrecipitationRate;
        public float FeatherM;

        /// <summary>Wind levels used (≤ 8): altitude MSL m · from RADIANS (compass: 0 = from the north, clockwise; ⭐ AQ107 I — was degrees) · speed m/s · gust m/s.</summary>
        public byte WindCount;
        public float W0Alt; public float W0From; public float W0Speed; public float W0Gust;
        public float W1Alt; public float W1From; public float W1Speed; public float W1Gust;
        public float W2Alt; public float W2From; public float W2Speed; public float W2Gust;
        public float W3Alt; public float W3From; public float W3Speed; public float W3Gust;
        public float W4Alt; public float W4From; public float W4Speed; public float W4Gust;
        public float W5Alt; public float W5From; public float W5Speed; public float W5Gust;
        public float W6Alt; public float W6From; public float W6Speed; public float W6Gust;
        public float W7Alt; public float W7From; public float W7Speed; public float W7Gust;

        /// <summary>Cloud layers used (≤ 4): base MSL m · thickness m · octas · kind.</summary>
        public byte CloudCount;
        public float C0Base; public float C0Thick; public byte C0Octas; public byte C0Kind;
        public float C1Base; public float C1Thick; public byte C1Octas; public byte C1Kind;
        public float C2Base; public float C2Thick; public byte C2Octas; public byte C2Kind;
        public float C3Base; public float C3Thick; public byte C3Octas; public byte C3Kind;

        /// <summary>⭐ CE-4662 (thermal drivers TD-8) — the sim time the current weather began, SECONDS (APPENDED, R-169).</summary>
        public double Since;

        /// <summary>⭐ CE-13093 (DESIGN_Water_And_Boats §3a; APPENDED, R-169) — the sea state: the significant wave height, m (0 = flat).</summary>
        public float WaveHeight;
        /// <summary>⭐ CE-13093 — the waves' period, SECONDS (0 = one that suits the height).</summary>
        public float WavePeriod;
        /// <summary>⭐ CE-13093 — the direction the waves come FROM, RADIANS (compass: 0 = from the north, clockwise — AQ107 I).</summary>
        public float WaveFrom;
    }

    // ⭐ WL-1b (CE-1049) — a turret's pose (its part child's TurretPose), published by the node owning dtTurretPose (the Muscle) and
    //   applied on every other node's turret part, so a viewer — IG included — sees the turret turn. 📄 docs/DESIGN_Weapon_Layers.md
    //   §5b, W-9, W-10. Keyed (hull network id, part id = 2000 + turret index) — the EQS sensor key shape (EqsSensorConfigTopic).
    //   BestEffort + TransientLocal + KeepLast 1 like WorldPos: a lost sample is repaired by the next change or the heartbeat.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.BestEffort, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityTurretPose
    {
        /// <summary>Network id of the hull (the part's <c>PartMetadata.ParentEntity</c>).</summary>
        [DdsKey]
        public int ParentNetworkId;

        /// <summary>The turret part's <c>PartMetadata.InstanceId</c> (<c>TurretParts.FirstPartId</c> + turret index).</summary>
        [DdsKey]
        public int PartId;

        /// <summary>Traverse, radians, counter-clockwise from the hull's forward.</summary>
        public float Azimuth;

        /// <summary>Gun elevation, radians, up from the turret plane.</summary>
        public float Elevation;

        /// <summary>⭐ W-10 — traverse and elevation rates (rad/s) for receiver dead reckoning. Written 0 until W-10 is built.</summary>
        public float AzimuthRate;
        public float ElevationRate;

        /// <summary>The cluster sim time of the sample (<c>SimStampCodec</c>); 0 = unspecified.</summary>
        public DateTime Time;
    }

    // ⭐ WL-2b (CE-1049) — the weapon brain's standing order to ONE turret (W-2, W-11 / R-267), Brain → Muscle, keyed like
    //   EntityTurretPose. Reliable + TransientLocal + KeepLast 1: an order is sent once per change and must arrive.
    //   📄 docs/DESIGN_Weapon_Layers.md §5d.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityWeaponTask
    {
        [DdsKey] public int ParentNetworkId;
        [DdsKey] public int PartId;
        /// <summary><c>WeaponTaskMode</c>: 0 Idle · 1 Track · 2 Engage.</summary>
        public byte Mode;
        /// <summary>The target's network id; 0 = aim at the point.</summary>
        public int TargetNetworkId;
        public float PointX;
        public float PointY;
        public float PointZ;
        public byte MountIndex;
        public ushort RoundsGranted;
        public ulong AmmoGuid;
        /// <summary>⭐ WL-3 — seconds between rounds.</summary>
        public float CooldownSeconds;
        public uint Epoch;
        /// <summary>⭐ ui handoff P2 (DESIGN_Indirect_Fire §3.9) — <c>ArcPreference</c> the laid indirect mount's solution chose (APPENDED, R-169).</summary>
        public byte Arc;
        /// <summary>⭐ CE-4143 (DESIGN_Entity_Control §8r; APPENDED, R-169) — <c>WeaponTask.AlongBarrel</c>: 1 = fire along the barrel, no on-target gate.</summary>
        public byte AlongBarrel;
        /// <summary>SD-S4c (DESIGN_Simulated_Devices 3.13g D-175 / D-181; APPENDED, R-169) - <c>WeaponTask.AimMode</c>: 0 middle, 1 led, 2 a sight line.</summary>
        public byte AimMode;
        /// <summary>SD-S4c - <c>WeaponTask.Direction</c> (a sight line's world direction) and <c>RangeM</c> (0 = measure).</summary>
        public float DirectionX;
        public float DirectionY;
        public float DirectionZ;
        public float RangeM;
        /// <summary>SD-S4b (D-95; APPENDED, R-169) - <c>WeaponTask.DeviceNetworkId</c> (0 = none) and <c>DeviceLaunchSeq</c>: the fire-control device this order fires for, and the launch seq it acted on.</summary>
        public int DeviceNetworkId;
        public uint DeviceLaunchSeq;
    }

    // ⭐ WL-2b (CE-1049) — the weapon muscle's report on that order (W-3), Muscle → Brain, same key.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityWeaponTaskStatus
    {
        [DdsKey] public int ParentNetworkId;
        [DdsKey] public int PartId;
        public uint Epoch;
        /// <summary><c>WeaponTaskState</c>.</summary>
        public byte State;
        /// <summary><c>WeaponTaskFailure</c>.</summary>
        public byte Reason;
        public ushort RoundsFired;
        /// <summary>SD-S4c (D-175 / D-181; APPENDED, R-169) - <c>WeaponTaskStatus.AimPoint</c> (the muscle's lead / ranged point, 1 m) and <c>MeasuredRange</c>.</summary>
        public float AimPointX;
        public float AimPointY;
        public float AimPointZ;
        public float MeasuredRange;
        /// <summary>SD-S4d (D-174; APPENDED, R-169) - <c>WeaponTaskStatus.SightHit</c>: the network id of the body the sight line meets first (0 = none).</summary>
        public int SightHit;
    }

    // ⭐ WL-6 (W-13d, R-272) — the weapon brain's posture of a unit's weapon (at ease / ready / aimed), Brain → every node, keyed by the
    //   unit. Reliable + TransientLocal + KeepLast 1: it changes a few times per engagement and a late joiner must see it.
    //   📄 docs/DESIGN_Weapon_Layers.md §5h.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityWeaponPosture
    {
        [DdsKey] public int EntityId;
        /// <summary><c>WeaponPostureKind</c>: 0 AtEase · 1 Ready · 2 Aimed.</summary>
        public byte Kind;
        /// <summary>The target's network id; 0 = the point (or nothing).</summary>
        public int TargetNetworkId;
        public float PointX;
        public float PointY;
        public float PointZ;
        /// <summary>⭐ ui handoff P4 (W-13e) — the mount the weapon brain fires with (APPENDED, R-169).</summary>
        public byte ActiveMount;
        /// <summary>⭐ CE-3234 (civilians B-12, HI-1) — <c>HeldItemKind</c>: what is in his hand (APPENDED, R-169).</summary>
        public byte HeldItem;
    }

    // ⭐ CE-3173 S4e (docs/DESIGN_Entity_Control.md §8c, M-1) — an operator's motion axes for a body in Manual, Brain → the Muscle,
    //   keyed by the unit. BestEffort + TransientLocal + KeepLast 1 like WorldPos: it changes every frame while driven, only the newest
    //   matters (M-6), and a lost sample is repaired by the next one.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.BestEffort, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityManualDrive
    {
        [DdsKey] public int EntityId;
        public float Forward;
        public float Lateral;
        public float Steer;
        public float Yaw;
        public byte Gait;
        public uint Seq;
        public float Vertical;   // ⭐ CE-2168 (Motion Domains MD-D) — a flyer's climb axis; appended (the handoff's one allowed wire change)
        public float Brake;      // ⭐ CE-4747 (training stations TST-10) — a vehicle's brake pedal 0…1; APPENDED (R-42), an older sender reads 0 = none
        public sbyte Gear;       // ⭐ CE-4747 — a vehicle's gear (0 auto = as before, −1 R, −2 N, 1…n forward); APPENDED
        public byte Flags;       // ⭐ CE-2508 (drone §9.2 DR-0) — a flyer's ManualDrive.Flags (1 = ATTI); APPENDED, an older sender reads 0 = POS
    }

    // ⭐ CE-3172 S4e (§8c, C-3) — which station holds a unit, Brain → every node, keyed by the unit. Reliable + TransientLocal +
    //   KeepLast 1: a late joiner must see it; Held = 0 is the release (no revoke message exists to get lost).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityPossessedBy
    {
        [DdsKey] public int EntityId;
        /// <summary>1 = held, 0 = released.</summary>
        public byte Held;
        public int StationNodeId;
        /// <summary><c>PossessionMode</c>: 1 Fps.</summary>
        public byte Mode;
        public uint Epoch;
    }

    // ⭐ CE-3174 (§8d, C-7) — a unit's ammunition per mount, Brain → every node, keyed by the unit. Reliable + TransientLocal +
    //   KeepLast 1: it changes per round fired, and a station that possesses the unit later must see it.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityWeaponAmmo
    {
        [DdsKey] public int EntityId;
        public byte Count;
        public int Ammo0;
        public int Ammo1;
        public int Ammo2;
        public int Ammo3;
        public int Max0;
        public int Max1;
        public int Max2;
        public int Max3;
        public int Mag0;
        public int Mag1;
        public int Mag2;
        public int Mag3;
        // ⭐ CE-1079 (appended) — the breech per mount, its rounds, and the reload/switch bits (DESIGN_Entity_Control §8e)
        public long Load0;
        public long Load1;
        public long Load2;
        public long Load3;
        public int LoadRounds0;
        public int LoadRounds1;
        public int LoadRounds2;
        public int LoadRounds3;
        public byte Busy;
        // ⭐ CE-3232 (B-10, appended) — bit i: mount i is LAID DOWN (cannot fire, arms nobody)
        public byte LaidDown;
        // ⭐ CE-1358 (appended; DESIGN_Weapon_Layers §5k) — bit i: mount i's barrel is too hot; each barrel's heat as a 0…1 FRACTION of "too hot"
        //   (⭐ AQ107 I — was a byte percent 0..100; the ECS WeaponAmmo keeps the percent byte, the translator converts)
        public byte Hot;
        // ⛔ CE-4659: RETIRED — sent as 0 (kept for the layout, R-169); a reader computes the heat from the last burst below
        public float Heat0;
        public float Heat1;
        public float Heat2;
        public float Heat3;
        // ⭐ CE-4659 (appended; thermal drivers TD-5, DESIGN_Thermal_Drivers.md §3d / §4f) — each mount's LAST BURST: rounds, when it began, the last shot
        //   (seconds of sim time; −∞ = never), the heat (0…1 of too hot) just after it, and the barrel's cooling per second. Changes on a shot only.
        public int BurstRounds0;
        public int BurstRounds1;
        public int BurstRounds2;
        public int BurstRounds3;
        public double BurstStartedAt0;
        public double BurstStartedAt1;
        public double BurstStartedAt2;
        public double BurstStartedAt3;
        public double LastShotAt0;
        public double LastShotAt1;
        public double LastShotAt2;
        public double LastShotAt3;
        public float HeatAtLastShot0;
        public float HeatAtLastShot1;
        public float HeatAtLastShot2;
        public float HeatAtLastShot3;
        public float CoolPerSecond0;
        public float CoolPerSecond1;
        public float CoolPerSecond2;
        public float CoolPerSecond3;
    }

    // ⭐ CE-1153 (docs/DESIGN_Entity_Control.md §8h.6) — the brain's verdict on the operator's last use press, Brain → every node, keyed by
    //   the unit. Reliable + TransientLocal + KeepLast 1 (the dtWeaponAmmo shape): STATE, so a lost sample cannot leave the HUD stale.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityOperatorUseStatus
    {
        [DdsKey] public int EntityId;
        public byte UseSeq;
        public ushort ActionId;
        public byte Outcome;
        public byte Reason;
    }

    // ⭐ CE-3219 (civilians B-1, CV-6; docs/DESIGN_Civilians_And_Crowd_Control.md §7.3) — a person's stored non-lethal effects (sim seconds),
    //   Brain → every node, keyed by the entity. Reliable + TransientLocal + KeepLast 1: STATE, like dtOperatorUseStatus.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityEffectState
    {
        [DdsKey] public int EntityId;
        public double StunnedUntil;
        public double IrritatedUntil;
        public double KnockedDownUntil;
        public byte Cowering;   // ⭐ ui finding F-3 (civilians design §7.6) — appended: 1 while the behaviour has the person cower
        public double BurningUntil;   // ⭐ CE-4635 (R-3111, flame weapons F-4) — appended: until when the person is on fire
        public byte Stabilised;   // ⭐ CE-13328 (MD-1, Urban Incident §20.1a) — appended: 1 once a medic stabilised him (he stops bleeding out; NOT healed)
    }

    // ⭐ CE-4617 (B-1, RS-10; docs/designs/air-attack/DESIGN_Radar_SAM.md) — a radar's EMISSION, the carrier's brain owner → every node: the radar
    //   sensor, an aircraft's warning receiver and the enemy's direction finding derive from it. Reliable + TransientLocal + KeepLast 1, like
    //   EntityGesture: a late joiner must know which radars radiate. TrackedTarget is the network id (0 = none).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityRadarEmission
    {
        [DdsKey] public int EntityId;
        public byte Mode;
        public byte EmitterClass;
        public int TrackedTarget;
        public float RangeM;
        public double OnSince;
    }

    // ⭐ CE-4657 (thermal drivers TD-3, TD-4; docs/designs/thermal/DESIGN_Thermal_Drivers.md §4) — an entity's HEAT SOURCE: the decision (engine Off · Idle ·
    //   Running · Dead; body Standing · Moving) and its times — the node that moves it → every node (an image generator included), sent on a change. Reliable +
    //   TransientLocal + KeepLast 1 keyed by entity (the EntityRadarEmission shape): a late joiner knows how long every engine has run. Instants as doubles.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityHeatSource
    {
        [DdsKey] public int EntityId;
        /// <summary><c>HeatSourceState</c>: 1 Off · 2 Idle · 3 Running · 4 Dead · 5 Standing · 6 Moving.</summary>
        public byte State;
        public double Since;
        public double MotionSince;
    }

    // ⭐ CE-3909 (docs/designs/weapons/DESIGN_Flame_Weapons.md §9.8; user ruling R-3136) — a unit's LIQUID STREAM (a flamethrower's burning fuel, a hose's water): the arc and
    //   where it ENDS, as the MUSCLE traced it from the brain's intent — the muscle → every node (an image generator draws it from these numbers: P(t) = Origin + Velocity·t − ½·9.81·t² (z up),
    //   t ∈ [0, FlightSeconds]; it computes NOTHING from terrain). Sent when it changes (a moving nozzle, a new aim, on / off). Reliable + TransientLocal + KeepLast 1 keyed by entity.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLiquidStream
    {
        [DdsKey] public int EntityId;
        /// <summary>1 while it flows, 0 off.</summary>
        public byte Active;
        /// <summary>0 flame (burning fuel), 1 water.</summary>
        public byte Kind;
        /// <summary>The weapon mount (0 = primary).</summary>
        public byte Mount;
        /// <summary>Where it came down: 1 Ground · 2 Wall (outside) · 3 Inside (a building, through a window / door / breach) · 4 Aim (reached, in the open) · 5 Water.</summary>
        public byte LandedOn;
        /// <summary>The nozzle (world metres).</summary>
        public float OriginX;
        public float OriginY;
        public float OriginZ;
        /// <summary>The launch velocity (m/s).</summary>
        public float VelocityX;
        public float VelocityY;
        public float VelocityZ;
        /// <summary>Seconds from the nozzle to the landing.</summary>
        public float FlightSeconds;
        /// <summary>Where it ends (world metres) — precalculated by HROT (R-3136).</summary>
        public float LandingX;
        public float LandingY;
        public float LandingZ;
        /// <summary>The building it came down in / against (−1 none) and, inside, the room (−1 none) — the terrain's indices.</summary>
        public int Building;
        public int Room;
        /// <summary>Water: litres per second (flame 0).</summary>
        public float FlowLps;
        /// <summary>The radius it wets (water) or splashes burning fuel (flame) where it lands (m).</summary>
        public float SplashRadiusM;
        /// <summary>Flame: 0..1 how hard it burns (water 0).</summary>
        public float Intensity;
        /// <summary>Flame: how long what it lights burns (s; water 0).</summary>
        public float BurnSeconds;
        /// <summary>The stream's spread: the half-angle its width grows by along the arc (rad).</summary>
        public float HalfAngleRad;
    }

    // ⭐ CE-3611 (docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.7, C7; unreal-ig's CE-11133 rule 1) — which MOVING BUILDING a body stands in (FrameId = the frame's
    //   network id) and where (Local, LocalYaw in the frame's coordinates), the node that moves it → every node: sent when he boards, leaves (Active 0), or his place in the frame moves
    //   by 5 cm / 2° — never while he stands still. A receiver draws him at the frame's replica × Local (one smoothing, no drift on a bobbing deck). Reliable + TransientLocal + KeepLast 1.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAboard
    {
        [DdsKey] public int EntityId;
        /// <summary>1 while he stands in the frame, 0 once he has left it.</summary>
        public byte Active;
        /// <summary>The frame's network id.</summary>
        public int FrameId;
        public float LocalX;
        public float LocalY;
        public float LocalZ;
        /// <summary>His heading in the frame (rad, from the frame's +X).</summary>
        public float LocalYaw;
    }

    // ⭐ CE-3725 (docs/designs/motion-models/DESIGN_Link_Traversal.md LT-8) — a body's CROSSING of an off-mesh link (a climb over a trench's edge, a ladder): the node that moves it
    //   → every node (an image generator included), sent when it STARTS and when it ENDS (Active 0) — never per tick: a reader's progress is (now − Start) ÷ Duration along From → To,
    //   the walker's own path rule (LinkTraversals.At). Reliable + TransientLocal + KeepLast 1 keyed by entity: a late joiner sees a man already on a ladder.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLinkTraversal
    {
        [DdsKey] public int EntityId;
        /// <summary>1 while he is on it, 0 once it has ended.</summary>
        public byte Active;
        /// <summary><c>TraversalKind</c>: 2 Climb · 5 Ladder · 6 Vault · 7 Lift.</summary>
        public byte Kind;
        public float FromX;
        public float FromY;
        public float FromZ;
        public float ToX;
        public float ToY;
        public float ToZ;
        /// <summary>The sim time (s) it started; the reader's progress is (now − Start) ÷ Duration.</summary>
        public double Start;
        public float Duration;
        /// <summary>⭐ CE-13409 (APPENDED) — getting into (9) or out of (10) a vehicle: the door's opening id + 1 (0 = none), and its side: 1 = the vehicle's left, 2 = its right, 0 = none.</summary>
        public byte OpeningIdPlus1;
        /// <inheritdoc cref="OpeningIdPlus1"/>
        public byte Side;
        /// <summary>⭐ CE-13433 (APPENDED) — the vehicle whose door it is (network id; 0 = no vehicle: a climb, a ladder). Getting OUT he has left his seat from the crossing's first moment, so this is the only
        /// field that names the vehicle then.</summary>
        public int VehicleId;
    }

    /// <summary>⭐ CE-4657 (TD-6, §3c) — one fire spot of <see cref="EntityFireState"/>, in the holder's coordinates; it goes out at <c>Since + Seconds</c>.</summary>
    [DdsStruct]
    public partial struct DdsFireSpot
    {
        public float X;
        public float Y;
        public float Z;
        public float Radius;
        /// <summary>Seconds of sim time.</summary>
        public double Since;
        public float Seconds;
        public float Intensity;
    }

    // ⭐ CE-4657 (thermal drivers TD-6, TD-16; DESIGN_Thermal_Drivers.md §3c, §4) — the fire spots on a vehicle, a building's damage record or a terrain cell's record,
    //   the Health owner → every node. Reliable + TransientLocal + KeepLast(1) keyed by entity (the EntityGroundHeatMarks shape): a late joiner sees a wreck burning.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityFireState
    {
        [DdsKey]
        public int EntityId;
        [DdsManaged] public List<DdsFireSpot> Spots;
    }

    /// <summary>⭐ CE-4670 (VA-4) — one opening of <see cref="EntityVehicleOpenings"/>, in the type's opening order. The wire's OWN enum (R-4295).</summary>
    [DdsStruct]
    public partial struct DdsOpening
    {
        /// <summary>0 Closed · 1 Opening · 2 Open · 3 Closing — the animation is derived from <c>Since</c> and the type's open seconds.</summary>
        public byte State;
        /// <summary>Seconds of sim time the state began.</summary>
        public double Since;
        /// <summary>⭐ VA-4 — 1 = a crewman's head is out of this hatch (it stays open; he rides exposed). APPENDED (R-169).</summary>
        public byte CrewExposed;
        /// <summary>⭐ CE-13418 — how long this swing takes (s): a door a man opens or shuts goes at his pace. 0 = the type's open seconds. APPENDED.</summary>
        public float Seconds;
    }

    // ⭐ CE-4670 (vehicle appearance VA-S2, VA-4 / VA-12; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4) — a vehicle's hatches, doors and
    //   ramps, the boarding arbiter (the passenger list's owner, brain group) → every node (an image generator included). Reliable + TransientLocal + KeepLast(1)
    //   keyed by entity (the EntityFireState shape): a late joiner sees a ramp mid-opening right. Sent on change (a dismount writes twice).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityVehicleOpenings
    {
        [DdsKey]
        public int EntityId;
        [DdsManaged] public List<DdsOpening> Openings;
    }

    // ⭐ CE-4670 (vehicle appearance VA-S3, VA-3 / VA-12) — a vehicle's or aircraft's lights, its Brain group (the light rule) → every node. Reliable +
    //   TransientLocal + KeepLast(1) keyed by entity (the EntityHeatSource shape — blittable, compared whole): a late joiner sees a convoy blacked out. On change.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityVehicleLights
    {
        [DdsKey] public int EntityId;
        /// <summary>Bit i = the type's light group i is on (the type's light-group order).</summary>
        public uint OnMask;
        /// <summary>The wire's own enum (R-4295): 0 Normal · 1 Convoy · 2 Blackout · 3 Off.</summary>
        public byte Discipline;
        /// <summary>Seconds of sim time the mask last changed.</summary>
        public double Since;
        /// <summary>A searchlight's azimuth / elevation relative to the hull (rad).</summary>
        public float SearchAz;
        public float SearchEl;
        /// <summary>⭐ CE-13297 — an emergency vehicle: bit 0 the beacon is lit, bit 1 the siren sounds, bit 2 the crew's beacon switch. Appended.</summary>
        public byte Emergency;
    }

    // ⭐ CE-13445 Q4 (R-180) — an open-lot bay asked: the asker's Brain group → the muscle (which grants it). Blittable, compared whole; Reliable +
    //   TransientLocal + KeepLast(1) keyed by entity. On change.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityBayRequest
    {
        [DdsKey] public int EntityId;
        public uint Seq;
        /// <summary>The lot's index in the terrain's open lots (the same on every node).</summary>
        public short Lot;
        public short Bay;
        /// <summary>The wire's own enum (R-4295): 0 none · 1 reserve · 2 release.</summary>
        public byte Op;
        /// <summary>⭐ CE-13446 B-3 (APPENDED) — the asker's row the bay is for, and whose row it is (0 = the asker's own).</summary>
        public short For;
        public int OnBehalfOf;
    }

    // ⭐ CE-13445 Q1 — the switch asked: the car's Brain group → the traffic node. Same QoS, on change.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityTripLeg
    {
        [DdsKey] public int EntityId;
        /// <summary>The wire's own enum (R-4295): 0 asked (the car's brain) — the record (1) never crosses.</summary>
        public byte State;
        public float EndX;
        public float EndY;
        public float EndZ;
        /// <summary>The network id of the brain entity that takes the car back.</summary>
        public int Taker;
        /// <summary>⭐ CE-13446 B-5 (APPENDED) — the leg kind (the wire's own enum, R-4295: 0 awaiting · 1 switch · 2 garage in · 3 park hidden) and the taker's row.</summary>
        public byte Leg;
        public short Row;
        /// <summary>⭐ CE-13446 (APPENDED) — the open lot of a park-in-lot leg.</summary>
        public short Lot;
    }

    // ⭐ CE-13445 Q4 (R-180) — the bay answer: the muscle group → every node (the asker's brain reads it). Same QoS, on change.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityBayGrant
    {
        [DdsKey] public int EntityId;
        public uint Seq;
        public short Lot;
        public short Bay;
        /// <summary>The wire's own enum (R-4295): 0 none · 1 granted · 2 refused · 3 released.</summary>
        public byte Result;
        public short NextLot;
    }

    // ⭐ CE-8001 (CE-4616 ST-0 ③, RV-10; docs/designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md) — a stochastic unit's state,
    //   the unit's brain owner → every node (a display node draws the footprint, the staff reads strength). Reliable + TransientLocal +
    //   KeepLast 1, like EntityRadarEmission: a late joiner must know every unit. Sent on change. Instants as doubles (SimInstant's memory).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAggregateUnit
    {
        [DdsKey] public int EntityId;
        public byte Resolution;
        public byte Echelon;
        public byte Splitting;
        public byte Pin;
        public byte Formation;
        public byte Posture;
        public byte Activity;
        public byte Prepared;
        public byte Move;
        public float Width;
        public float Depth;
        public float HeadingDeg;
        public float DestX;
        public float DestY;
        public float DestZ;
        public float PathDistanceM;
        public float SpeedMps;
        public float SuppressedShare;
        public double RouteRequestedAt;
        public double LastFiredAt;
        public double LastContactAt;
        public double PreparedSince;
        public double SplittingSince;
    }

    /// <summary>⭐ CE-8001 — one slot of <see cref="EntityUnitSlotTable"/> (Health and Stress as the Half bits).</summary>
    [DdsStruct]
    public partial struct DdsUnitSlot
    {
        public ushort HealthBits;
        public ushort StressBits;
        public ushort Ammo;
        public byte Role;
        public byte CompositeSlot;
    }

    // ⭐ CE-8001 — a stochastic unit's slot table (SV-1), the brain owner → every node; the slots in use only. Reliable + TransientLocal + KeepLast 1.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityUnitSlotTable
    {
        [DdsKey] public int EntityId;
        public byte Chunk;
        [DdsManaged] public List<DdsUnitSlot> Slots;
    }

    /// <summary>⭐ CE-8001 — one holding of <see cref="EntityUnitHoldings"/>.</summary>
    [DdsStruct]
    public partial struct DdsUnitHolding
    {
        public long Type;
        public ushort Count;
        public ushort Operational;
        public uint Ammo;
        public byte Kind;
        public byte Mobility;
        public byte Sensor;
        public byte Immobile;
    }

    // ⭐ CE-8001 — the systems a stochastic unit holds (S-7), the brain owner → every node. Reliable + TransientLocal + KeepLast 1.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityUnitHoldings
    {
        [DdsKey] public int EntityId;
        [DdsManaged] public List<DdsUnitHolding> Items;
    }

    // ⭐ CE-3238 (civilians B-16, AW-22) — a man's hostile act, the brain owner → every node. Reliable + TransientLocal + KeepLast 1, like
    //   EntityGesture: a late joiner must know who has acted, and how gravely.
    // ⭐ CE-3252 (LD-1 / LD-2) — where a person looks, the Muscle → every node (vision on a Perception node, the map's cone, HTTP).
    //   Reliable + TransientLocal + KeepLast 1: a late joiner must know where everyone looks. Sent on change (≥ 1°, ≥ 0.25 m).
    // ⭐ CE-3256 (BR-4) — a man in custody, his brain's owner → every node. Reliable + TransientLocal + KeepLast 1: a late joiner must know
    //   who is held.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityCustody
    {
        [DdsKey] public int EntityId;
        public byte Detained;
        public byte Restrained;
        public byte Searched;
        public byte Searching;
    }

    // ⭐ CE-3257 (BR-5) — a man leaning round a corner, his brain's owner → every node (sight, fire and ui read it). Reliable +
    //   TransientLocal + KeepLast 1: a late joiner must know who leans.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLean
    {
        [DdsKey] public int EntityId;
        /// <summary><c>Fdp.Toolkit.Combat.LeanSide</c>.</summary>
        public byte Side;
        /// <summary>⭐ AQ104 G — <c>Lean.Depth</c> (0 = the default 0.4 m).</summary>
        public byte Depth;
    }

    // ⭐ CE-3259 (BR-6/BR-7) — a soldier's combat proficiency (behaviors' CombatProficiency, CE-2273), his brain's owner → every node, all
    //   three sources and the set bits (the precedence stays in ProficiencyOf, the one reader). Reliable + TransientLocal + KeepLast 1.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityCombatProficiency
    {
        [DdsKey] public int EntityId;
        public float Authored;
        public float Unit;
        public float TypeDefault;
        public byte Set;
        /// <summary>⭐ macros S3b B3 — his side's skill amplifier in tiers (SR-100); the hit model reads it here too.</summary>
        public short SideTiers;
    }

    // ⭐ CE-3261 — a man's or a commander's sector (behaviors' EngagementArea, CE-2282), his brain's owner → every node, field for field
    //   (the four NoFire network ids flattened). Reliable + TransientLocal + KeepLast 1.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityEngagementArea
    {
        [DdsKey] public int EntityId;
        public byte ArcSet;
        public float ArcOriginX;
        public float ArcOriginY;
        public float ArcOriginZ;
        /// <summary>⭐ AQ107 I — compass bearings in RADIANS (0 = north, clockwise; was degrees). The ECS <c>EngagementArea</c> keeps degrees; the
        /// translator converts, so a bearing is NOT normalised on the wire (−45° is −π/4).</summary>
        public float LeftBearing;
        public float RightBearing;
        public float MinRange;
        public float MaxRange;
        public int AllowArea;
        /// <summary>Radians, compass (see <see cref="LeftBearing"/>).</summary>
        public float WatchBearing;
        public byte WatchSet;
        public int NoFireCount;
        public int NoFire0;
        public int NoFire1;
        public int NoFire2;
        public int NoFire3;
        public byte SetBy;
    }

    // ⭐ CE-3264 (G1, §7.18) — what a man says now, his brain's owner → every node. Target = a NETWORK id (0 = everyone around).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityUtterance
    {
        [DdsKey] public int EntityId;
        /// <summary><c>Fdp.Toolkit.Civilians.UtteranceKind</c>.</summary>
        public byte Kind;
        public int TargetId;
        public double Until;
    }

    // ⭐ CE-13405 — whom a person talks or argues with, his brain's owner → every node. PartnerId = a NETWORK id (0 = nobody).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityPartner
    {
        [DdsKey] public int EntityId;
        public int PartnerId;
    }

    // ⭐ CE-3265 (G2, §7.18) — how a civilian seems: his mode, fear and anger in quarters, his brain's owner → every node.
    //   ⭐ CE-4628 §10c — and the GESTURE he makes (Kind: 1..6 acts, 7..10 idle moods, 0 none — the retired EntityGesture's byte).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDemeanour
    {
        [DdsKey] public int EntityId;
        public byte Kind;
        public byte Mode;
        public byte Fear;
        public byte Anger;
    }

    // ⭐ CE-3271 (Q94 D, §5.2a) — a spawn's birth level (mode, level) and whether the position's owner has applied it.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntitySpawnLevel
    {
        [DdsKey] public int EntityId;
        /// <summary><c>Fdp.Toolkit.NetworkSpawning.SpawnHeightMode</c>.</summary>
        public byte Mode;
        public short Level;
        public byte Resolved;
    }

    // ⭐ CE-1223 (Entity Control §8k S-2) — when a man was last hit or nearly missed (sim seconds), stamped on the Muscle, read by every node's hit model.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityUnderFire
    {
        [DdsKey] public int EntityId;
        public double LastTime;
    }

    // ⭐ CE-4623 AB-3 (docs/designs/animals/DESIGN_Animals.md §6.1) — an animal's state as every node sees it (its brain node writes it): the
    //   mode, the fear band, the species, the flags. 4 bytes of payload, sent on change. ⭐ CE-4628: the ECS component keeps only Mode and Flags (the band is the replicated
    //   Mood, the species the TKB type's) — FearBand and Species stay here as the wire's own fields (R-4295), written 0 and ignored on ingress.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAnimalState
    {
        [DdsKey] public int EntityId;
        public byte Mode;
        public byte FearBand;
        public byte Species;
        public byte Flags;
    }

    // ⭐ CE-4623 AB-3 — a bird flock's birds left, its seed and whether it flies, sits or perches (the presentation draws the N birds).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFlockState
    {
        [DdsKey] public int EntityId;
        public ushort Count;
        public ushort InitialCount;
        public uint Seed;
        public byte Mode;
    }

    // ⭐ CE-9007 (docs/designs/vehicle-tactics/DESIGN_Road_Convoy.md C-8) — a formation leader's FormationController as every node sees it (its brain node writes it):
    //   a road convoy's lead is a Column with a spacing. Sent on change.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFormationController
    {
        [DdsKey] public int EntityId;
        public int TemplateId;
        public byte Type;
        public float Spacing;
        public float WedgeAngleRad;
        public float MaxCatchUpFactor;
        public float BreakDistance;
        public float ArrivalThreshold;
        public float SpeedFilterTau;
    }

    // ⭐ CE-9007 — a follower's slot under an EXPLICIT leader (a road column's rank): the leader's network id, the slot, its state. LeaderId 0 = the slot was
    //   removed (it left the column) — every node removes its copy. Sent on change.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFormationFollower
    {
        [DdsKey] public int EntityId;
        public int LeaderId;
        public ushort SlotIndex;
        public byte State;
        public byte IsInFormation;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLookState
    {
        [DdsKey] public int EntityId;
        public float TargetX;
        public float TargetY;
        public float TargetZ;
        public byte HasTarget;
        public byte Source;
        public float HeadYaw;
    }

    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityHostileAct
    {
        [DdsKey] public int EntityId;
        public double SinceSimTime;
        public byte Kind;
    }

    // ⭐ CE-13010 (MF-1 B-3, FP-3; R-4405) — a man IN a fighting position, the Muscle → every node (the brain reads it, never the terrain). Reliable + TransientLocal +
    //   KeepLast 1: a late joiner must know who is in a hole. Kind 0 = he left it (the dtDescent shape: one "over" sample, then forgotten).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFightingPosition
    {
        [DdsKey] public int EntityId;
        public float AtX;
        public float AtY;
        public float AtZ;
        public float LipX;
        public float LipY;
        public float Depth;
        public byte Kind;
    }

    // ⭐ CE-3219 part 3 (civilians B-1, R-3014) — a gas / smoke cloud, its creator → every node. Reliable + TransientLocal + KeepLast 1:
    //   a late joiner must see a cloud still hanging there. Its position is the entity's ordinary transform.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAreaEffectCloud
    {
        [DdsKey] public int EntityId;
        public byte Kind;
        public float Radius;
        public float Height;
        public float SightTransmittance;
        public float IrritantSeconds;
        public double BornAtSimSeconds;
        public float Seconds;
        /// <summary>⭐ CE-3236 (B-14, VC-4) — the venting canister it sits on; 0 = free (APPENDED, R-169).</summary>
        public int SourceNetworkId;
        /// <summary>⭐ CE-4155 (SR-82) — the network id of who threw the round that made it; each pulse's damage names them. 0 = unknown (APPENDED, R-169).</summary>
        public int CreatorNetworkId;
        /// <summary>⭐ CE-4155 (SR-82) — the first thrower when the round was thrown back; 0 = the creator threw it first (APPENDED, R-169).</summary>
        public int OriginalCreatorNetworkId;
        /// <summary>⭐ CE-4662 (thermal drivers TD-12) — 1 when the smoke also blocks infrared, 0 = sight only (APPENDED, R-169).</summary>
        public byte BlocksInfrared;
    }

    // ⭐ CE-3210 (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-6) — the damage level per body part, the Health owner
    //   (Brain group) → every node, keyed by the entity. Reliable + TransientLocal + KeepLast 1, like EntityWeaponAmmo: it changes per hit,
    //   and a late joiner must see a man's wounds.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityPartDamage
    {
        [DdsKey] public int EntityId;
        public byte Plan;
        public byte L0; public byte L1; public byte L2; public byte L3; public byte L4; public byte L5; public byte L6; public byte L7;
        public byte L8; public byte L9; public byte L10; public byte L11; public byte L12; public byte L13; public byte L14; public byte L15;
    }

    /// <summary>⭐ CE-3210 (HL-8) — one mark of <see cref="EntityHitMarks"/>: the part, the point in it (quantised), the face, the kind and
    /// its sequence.</summary>
    [DdsStruct]
    public partial struct DdsHitMark
    {
        public ushort Seq;
        public byte Part;
        public short X;
        public short Y;
        public short Z;
        public byte Face;
        public byte Kind;
        /// <summary>⭐ CE-11113 — APPENDED: the kit part (box) entered, PLUS ONE; 0 = unknown (a person, or an older sender).</summary>
        public byte Box;
        /// <summary>⭐ CE-11119 — APPENDED: the round's travel in the struck box's axes, unit × 127 (all 0 = unknown: a fragment, a person, an older sender).</summary>
        public short DirX;
        public short DirY;
        public short DirZ;
    }

    // ⭐ CE-3210 (HL-8; user: "owned by muscle") — where rounds struck a body, the Muscle (MuscleGround group) → every node, keyed by the
    //   entity: the marks still in the ring and the next sequence. BestEffort + TransientLocal + KeepLast 1, like EntityTurretPose: a lost
    //   sample is repaired by the next hit, a late joiner gets the ring.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.BestEffort, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityHitMarks
    {
        [DdsKey] public int EntityId;
        public ushort NextSeq;
        [DdsManaged] public List<DdsHitMark> Marks;
    }

    // ⭐ CE-11088 (marksmanship §25 BR-6; the HitMarks shape) — a pop-up target's CHANGING state, the Muscle (MuscleGround group: TargetMechanismSystem is composed there) → every node, keyed by the
    //   entity. The authored schedule (Rise / Hold / Kind / FallsWhenHit / Count) stays scenario data on every node. Reliable + TransientLocal + KeepLast 1: it changes a few times per exposure and a late joiner must see the current state.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityTargetMechanism
    {
        [DdsKey] public int EntityId;
        public byte Up;
        public byte DownReason;
        public byte Armed;
        public uint Exposure;
        public double UpSince;
        public double Origin;
        // ⭐ CE-3525 (BR-6 correction) — the schedule too: the course (CH-2) writes exposures INTO a target's mechanism ON THE MUSCLE, so the brain must see them
        public byte Kind;
        public byte FallsWhenHit;
        public byte Count;
        public float Rise0, Rise1, Rise2, Rise3, Rise4, Rise5, Rise6, Rise7;
        public float Hold0, Hold1, Hold2, Hold3, Hold4, Hold5, Hold6, Hold7;
        // ⭐ CE-3533 (§26 D-8; R-169 APPENDED) — when the current exposure went down: the brain judges a fire that reaches it after the fall by the face's state AT the fire
        public double DownAt;
    }

    // ⭐ CE-3525 (marksmanship §25 BR-6 CORRECTION) — a pop-up target's AUTHORED schedule: scenario data the BRAIN loads (the creator owns it: no ownership-group entry, like dtEntityInfo's creator group,
    //   component 164) → the muscle, which ADDS the TargetMechanism from it ONCE (Up 0) and from then on owns the running state (dtTargetMechanism). Found by the first split-cluster run: SimHost's Popup had no
    //   TargetMechanism at all, so it scored every round. Reliable + TransientLocal + KeepLast 1: a late muscle still gets it.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityTargetSchedule
    {
        [DdsKey] public int EntityId;
        public byte Kind;
        public byte FallsWhenHit;
        public byte Count;
        public float Rise0, Rise1, Rise2, Rise3, Rise4, Rise5, Rise6, Rise7;
        public float Hold0, Hold1, Hold2, Hold3, Hold4, Hold5, Hold6, Hold7;
        // ⭐ CE-3533 (marksmanship §26 D-4; R-169 APPENDED) — the plan's time origin: 0 = the muscle arms the mechanism at its own first tick (an authored target); set = the brain's
        //   course started this exposure at that sim time. A CHANGED plan (any field, this one included) restarts the muscle's mechanism.
        public double Origin;
    }

    // ⭐ Airborne insertion B-1 (docs/designs/airborne/DESIGN_Airborne_Insertion.md D-1) — a body coming down a rope or under a canopy,
    //   the node that owns his position (MuscleGround group) → every node, keyed by the entity; Kind 0 = his descent is over (the
    //   component removed). Reliable + TransientLocal + KeepLast 1 (the EntityWeaponPosture QoS): it changes a few times per descent and a
    //   late joiner must see it.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDescent
    {
        [DdsKey] public int EntityId;
        /// <summary><c>DescentKind</c>: 0 none (over) · 1 FastRope · 2 StaticLine · 3 FreeFall · 4 Ejection.</summary>
        public byte Kind;
        /// <summary><c>DescentPhase</c> — the animation key (D-5).</summary>
        public byte Phase;
        /// <summary><c>CanopyKind</c>: 0 none · 1 Round · 2 RamAir.</summary>
        public byte Canopy;
        public byte AnchorIndex;
        /// <summary>The carrier he hangs from or left, network id (0 = none).</summary>
        public int AnchorNetworkId;
        public double PhaseSince;
        public float TargetX;
        public float TargetY;
        public float TargetZ;
    }

    // ⭐ CE-3110 I-2b (R-224, 📄 docs/DESIGN_Entity_Interactions.md §7.1c) — a vehicle's passengers, the vehicle's owner (Brain group) →
    //   every node, keyed by the vehicle. Twelve scalar network ids (the EntityWeaponAmmo shape; PassengerBuffer.Capacity = 12 — seats 8–11 appended, F4).
    //   Reliable + TransientLocal + KeepLast 1: a late joiner must know who is aboard.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityPassengers
    {
        [DdsKey] public int EntityId;
        public byte Count;
        public int Passenger0;
        public int Passenger1;
        public int Passenger2;
        public int Passenger3;
        public int Passenger4;
        public int Passenger5;
        public int Passenger6;
        public int Passenger7;
        /// <summary>⭐ <c>CE-2152</c> C-a (R-2011 C5) — each seat's <c>CarryMode</c>, 2 bits per seat (the list's own <c>Modes</c>).</summary>
        public ushort Modes;
        /// <summary>⭐ Team carry T-a (R-2017 T1) — a person carrier's second man (<c>PassengerBuffer.Assistant</c>), network id; 0 = none.
        /// APPENDED (R-169).</summary>
        public int Assistant;
        /// <summary>⭐ F4 (Air Ops §7a, 🔒 user `2026-10-14` "extend the wire capacity") — seats 8–11 (the list is 12 wide) and their carry
        /// modes (bits 16–23 of the list's <c>Modes</c>, as seat i at bits 2(i−8)). APPENDED (R-169).</summary>
        public int Passenger8;
        public int Passenger9;
        public int Passenger10;
        public int Passenger11;
        public ushort ModesHigh;
    }

    // ⭐ CE-3136 P-7a (O3, R-242/R-243) — a static obstacle's box (the TKB's size or a scenario's per-instance one), published by the
    //   obstacle's creator, applied on every other node BEFORE its ghost promotes ([PerInstanceValue] ObstacleShape), so every node bakes
    //   the same box into its terrain. TransientLocal + KeepLast(1) keyed by entity: a late joiner gets every obstacle.
    //   📄 docs/DESIGN_Peek_And_Fire.md §9.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityObstacleShape
    {
        [DdsKey]
        public int EntityId;

        /// <summary>Box length along the heading (m).</summary>
        public float Length;

        /// <summary>Box width (m).</summary>
        public float Width;

        /// <summary>Box height (m).</summary>
        public float Height;
    }

    // ⭐ CE-4153 (docs/DESIGN_Scenario_Entity_Keys.md S3) — an entity's STABLE scenario identity (a GUID as two longs), published by the node
    //   that owns the descriptor (the entity's creator — no ownership group, the dtObstacleShape shape) so EVERY node knows it: ownership
    //   moves (brain hand-over), and whichever node owns the entity when a scenario is saved writes the same key. TransientLocal + KeepLast(1)
    //   keyed by entity: a late joiner gets every entity's key. Never changes after creation.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityStableGuid
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The first 8 bytes of the GUID's <c>ToByteArray()</c>, little-endian.</summary>
        public long Lo;

        /// <summary>The last 8 bytes of the GUID's <c>ToByteArray()</c>, little-endian.</summary>
        public long Hi;
    }

    // ⭐ macros S3a ③ (docs/DESIGN_Scenario_Macros.md §14 SR-170, R-134) — a macro INSTANCE: which macro and its args (a JSON object text). Published by the
    //   node that owns the descriptor (the instance's creator — no group) on change; every node then knows what was instanced. TransientLocal + KeepLast(1).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityMacroInstance
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The macro's path under <c>macros/</c>.</summary>
        public string Macro;

        /// <summary>The instance's args — a JSON object, <c>"{}"</c> = none.</summary>
        public string ArgsJson;
    }

    // ⭐ CE-11034 (R-11014; docs/designs/audio/DESIGN_Ambience.md §1, §2) — one AMBIENCE LAYER: a kind (a dotted NAME, never a sample), an intensity, a radius, the sim time it ends.
    //   Published by the node that owns the layer (its creator — no group) on change, and DISPOSED when the layer ends (the expiry system's network destroy); applied on every other node.
    //   Positionless = heard everywhere; a positioned layer's position rides the ordinary entity transform. Reliable + TransientLocal + KeepLast(1) keyed by entity: a late joiner
    //   hears what is sounding. SI on the wire: seconds of sim time, metres.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityAmbience
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The kind: a dotted name from the one list (<c>alarm.airraid</c>); a reader plays its nearest known ancestor.</summary>
        public string Kind;

        /// <summary>How strong, 0…1.</summary>
        public float Intensity;

        /// <summary>Metres within which a positioned layer is heard (ignored without a position).</summary>
        public float Radius;

        /// <summary>The sim time it ends (<c>ISimClock.TotalTime</c>, seconds); 0 = until removed.</summary>
        public double Until;
    }

    // ⭐ macros S3a ③ (SR-175) — the expander's verdict on an instance: <c>MacroExpansionState</c> (0 None · 1 Expanding · 2 Done · 3 Failed) and why it failed.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityMacroExpansionStatus
    {
        [DdsKey]
        public int EntityId;

        public byte State;

        public string Reason;
    }

    // ⭐ macros S3a ③ (SR-178) — which instance (its network id) and macro-local file key (a GUID as two longs, as <c>EntityStableGuid</c>) an expanded entity came from.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityMacroOrigin
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The instance entity's network id.</summary>
        public int Instance;

        public long LocalLo;

        public long LocalHi;
    }

    // ⭐ macros wire fix — an entity's authored name (<c>RefKey</c>, "@Key"): the creator publishes it once, so a runtime-inserted entity's key reaches every node's ghost (a loaded one has it from the file everywhere).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    [DdsManaged]
    public partial struct EntityRefKey
    {
        [DdsKey]
        public int EntityId;

        /// <summary>The key text (at most 31 UTF-8 bytes, no <c>@</c>).</summary>
        public string Value;
    }

    // ── Navigation CQRS descriptors (MOD1-P1T1) ──────────────────────────────
    // These are the DDS wire representations of the engine-side NavigationIntent and
    // NavigationStatus ECS components.  The engine-side enums (NavigationMode,
    // NavigationResult) are duplicated here as byte-backed wire enums (ENavigationMode,
    // ENavigationResult) — see the Dual-Enum Pattern (MOD1-DESIGN §3.1.1a).

    /// <summary>
    /// DDS wire enum mirroring <c>FDP.Toolkit.Navigation.NavigationMode</c>.
    /// Translators in the Hrot layer map between the two representations.
    /// </summary>
    public enum ENavigationMode : byte
    {
        NAV_NONE            = 0,
        NAV_DIRECT_POINT    = 1,
        NAV_FOLLOW_ROUTE    = 2,
        NAV_JOIN_FORMATION  = 3,
        NAV_ROAD_GRAPH      = 4,
        NAV_PATH_TO_POINT   = 5,   // CE-3026 — find a path, then follow it (R-42: permanent)
        NAV_MANUAL          = 6,   // ⭐ CE-3173 — the operator drives the body (ManualDrive); entered once
        NAV_TRAFFIC         = 7,   // ⭐ AQ93 R-4023 — SUMO drives the body (a shadow car); the owner follows it
        NAV_AIR_COMBAT      = 8,   // ⭐ CE-10000 (AC-2, RV-6) — a fighter flies its brain's AirCombatSteer (the motion node's Fight)
        NAV_INDOOR          = 9,   // ⭐ CE-13076 (Drone_War §13, DW-16) — a flyer goes indoors, room to room through the open ways
        NAV_LAND            = 10,  // ⭐ CE-13137 (DESIGN_Airfields_And_Runways §16c) — a plane lands on a runway and taxis to a spot (appended)
        NAV_DROP_RUN        = 11,  // ⭐ CE-13163 (DESIGN_Airborne_Insertion §11.13) — a plane flies its drop run
    }

    /// <summary>
    /// DDS wire enum mirroring <c>FDP.Toolkit.Navigation.NavigationResult</c>.
    /// Translators in the Hrot layer map between the two representations.
    /// </summary>
    public enum ENavigationResult : byte
    {
        RES_IN_PROGRESS       = 0,
        RES_ARRIVED           = 1,
        RES_FAILED_BLOCKED    = 2,
        RES_FAILED_UNREACHABLE = 3,
        // NAV-P0-T4: nav subsystem v2 result codes.
        RES_PATH_FOUND        = 4,
        RES_NO_PATH           = 5,
        RES_FAILED_NO_LAYER   = 6,
        RES_FAILED_INVALID_HANDLE = 7,
    }

    /// <summary>
    /// DDS descriptor for the CQRS navigation command.  Owned by the Brain node.
    /// <c>FinalDestination</c> is local ENU metres (<see cref="Vec3d"/>, AQ107 B) — the ECS destination, copied.
    /// </summary>
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct NavigationIntent
    {
        /// <summary>Which entity this command targets.</summary>
        [DdsKey]
        public int EntityId;

        /// <summary>Monotonically increasing order identifier; echoed by <see cref="NavigationStatus.IntentId"/>.</summary>
        public uint IntentId;

        /// <summary>Active navigation mode wire value.</summary>
        public ENavigationMode Mode;

        /// <summary>
        /// Destination, local ENU metres (X east, Y north, Z up) — the ECS destination as is.
        /// </summary>
        public Vec3d FinalDestination;

        /// <summary>Desired travel speed (m/s).</summary>
        public float TargetSpeed;

        /// <summary>Arrival tolerance radius (metres).</summary>
        public float ArrivalRadius;

        /// <summary>Route handle allocated by the nav subsystem v2 solver; 0 = none.</summary>
        public int RouteHandle;

        // ⭐ CE-3026 — the rest of the MoveTo order, so the vehicle side plans what the Brain asked for on a cluster exactly
        //   as in the editor (before, these stayed on the Brain's node and a cluster lost them silently).
        /// <summary>Navmesh layer mask; 0 = the entity's own layer.</summary>
        public uint LayerMask;
        /// <summary>Backend force (0 Auto, 1 NavMesh, 2 RoadGraph, 3 Volumetric).</summary>
        public byte BackendForce;
        /// <summary>Behaviour flags (AllowReplan, AutoSendPathOnReplan, corridor preview …).</summary>
        public byte Flags;
        /// <summary>Max internal replans (0 = default).</summary>
        public byte MaxReplans;
        /// <summary>1 = reverse driving allowed.</summary>
        public byte ReverseAllowed;
        /// <summary>⭐⭐ CE-2171 / Air Ops B1 (R-169: APPENDED, reported) — the route ENTITY a FollowRoute follows (network id); the
        /// motion side resolves its own compiled path from it. 0 = none.</summary>
        public int RouteEntityId;
        /// <summary>⭐ CE-13136 / CE-13137 (DESIGN_Airfields_And_Runways §16c; APPENDED) — the threshold a take-off starts at or a landing crosses, local ENU metres: it names the runway and its end. (0, 0, 0) = none named.</summary>
        public Vec3d RunwayEnd;
        /// <summary>⭐ CE-3814 (APPENDED) — 1 = this move was ordered by a superior / operator: a man aboard a craft may leave its deck for the water. 0 = keep aboard.</summary>
        public byte OrderedOffDeck;
        /// <summary>⭐ CE-3824 (APPENDED) — 1 = this move MAY SWIM (DESIGN_Swimmers_On_The_Navmesh R3): an explicit swim / ford order, an embark onto a vessel in the water, or a goal in the water. 0 = the water stays closed.</summary>
        public byte MaySwim;
    }

    /// <summary>
    /// DDS descriptor for the CQRS navigation status.  Owned by the Muscle node.
    /// Updated by <c>NavigationExecutionSystem</c> each kinematics tick.
    /// </summary>
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct NavigationStatus
    {
        /// <summary>Which entity's navigation state is reported.</summary>
        [DdsKey]
        public int EntityId;

        /// <summary>Echoes <see cref="NavigationIntent.IntentId"/> of the command being executed.</summary>
        public uint IntentId;

        /// <summary>Current result of the active navigation command.</summary>
        public ENavigationResult Result;

        /// <summary>
        /// Arc-length progress along the active route (metres from start).
        /// Mirrors <c>NavState.ProgressS</c> on the Muscle node; used by Brain nodes that do
        /// not hold <c>NavState</c> directly (CQRS feedback channel, PACK-N001).
        /// </summary>
        public float ProgressS;

        // NAV-P0-T4: nav subsystem v2 extended status fields.
        /// <summary>Current execution phase (maps to <c>NavigationPhase</c>).</summary>
        public byte Phase;

        /// <summary>Number of times the path has been replanned for the current intent.</summary>
        public ushort ReplanCount;

        /// <summary>Route handle currently being followed; 0 = none.</summary>
        public int RouteHandle;

        /// <summary>Navmesh version observed when the current path was planned.</summary>
        public uint NavmeshVersionObserved;
    }

    // ── Shared coordinate helper (MOD1-P6T2) ──────────────────────────────────────────

    /// <summary>ENU relative vector used by the raycast and pathfinding pipelines.
    /// Expressed in metres relative to <c>BatchOrigin</c> to limit floating-point error over large maps.</summary>
    [DdsStruct]
    public partial struct RelativeVector3
    {
        /// <summary>Eastward component (metres).</summary>
        public float East;
        /// <summary>Northward component (metres).</summary>
        public float North;
        /// <summary>Upward component (metres).</summary>
        public float Up;
    }

    // ── Dumb Raycast pipeline (MOD1-P6T2) ──────────────────────────────────────────

    /// <summary>A single ray cast request submitted to the Navigation Solver node.</summary>
    [DdsStruct]
    public partial struct DdsRaycastRequest
    {
        public long           RayId;
        public RelativeVector3 Start;
        public RelativeVector3 End;
        public int            LayerMask;
        public int           IgnoreEntityId;
    }

    /// <summary>Batched raycast request published by a Brain node toward the Navigation Solver.</summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile)]
    public partial struct RaycastRequestBatch
    {
        [DdsKey] public int          SourceNodeId;
        public uint                   BatchCorrelationId;
        public Vec3d               BatchOrigin;   // local ENU metres (AQ107 B): the anchor the RelativeVector3 offsets are measured from
        [DdsManaged] public List<DdsRaycastRequest> Requests;
    }

    /// <summary>Hit result for one ray in a batch response.</summary>
    [DdsStruct]
    public partial struct DdsRaycastHit
    {
        public long  RayId;
        public bool  HasHit;
        public int  HitEntityId;
        public float HitT;
    }

    /// <summary>Batched raycast response sent from the Navigation Solver back to the requesting node.</summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile)]
    public partial struct RaycastResponseBatch
    {
        [DdsKey] public int          TargetNodeId;
        public uint                   BatchCorrelationId;
        [DdsManaged] public List<DdsRaycastHit> Hits;
    }

    // ── Smart Sensor pipeline (MOD1-P6T2) ─────────────────────────────────────────

    /// <summary>Sensor configuration broadcast for an observer entity. Key = EntityId.</summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct SensorConfig
    {
        [DdsKey] public int  EntityId;
        public float          VisionRange;
        public float          HearingRange;
        /// <summary>⭐ AQ107 I — the full field of view, RADIANS (was degrees).</summary>
        public float          FovRad;
    }

    /// <summary>One tracked target entry in a <see cref="SensorTargets"/> sample.</summary>
    [DdsStruct]
    public partial struct DdsTrackedTarget
    {
        public int  TargetEntityId;
        public float ThreatScore;
        public float Distance;
        /// <summary>⭐ AQ107 I — the bearing to the target, RADIANS (was degrees).</summary>
        public float BearingRad;
    }

    /// <summary>Per-observer snapshot of currently detected targets. Best-effort, volatile.</summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.BestEffort, Durability = DdsDurability.Volatile, AutodisposeUnregisteredInstances = false)]
    public partial struct SensorTargets
    {
        [DdsKey] public int ObserverEntityId;
        public uint          Tick;
        [DdsManaged] public List<DdsTrackedTarget> Targets;
    }

    /// <summary>
    /// Discrete state-change event published by the Perception Solver when a new target
    /// enters or leaves an observer's sensor coverage after debounce filtering.
    /// Uses Reliable / TransientLocal QoS so no events are dropped even under transient
    /// congestion and new Brain nodes receive the last state for each observer/target pair.
    /// </summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct SensorTrackState
    {
        /// <summary>ECS/network ID of the observer entity that holds the sensor.</summary>
        [DdsKey] public int ObserverEntityId;
        /// <summary>ECS/network ID of the detected (or lost) target entity.</summary>
        [DdsKey] public int TargetEntityId;
        /// <summary>
        /// <c>1</c> = contact Acquired (target entered sensor coverage);
        /// <c>0</c> = contact Lost (target left coverage after hysteresis hold-off).
        /// </summary>
        public byte State;
        /// <summary>Last known X position (metres, ground plane) at the time of the state change.</summary>
        public float PositionX;
        /// <summary>Last known Y position (metres, ground plane) at the time of the state change.</summary>
        public float PositionY;
        /// <summary>Simulation tick when the state change was detected.</summary>
        public uint Tick;
        /// <summary>⭐ <c>CE-3060</c> — the <c>SensorModality</c> kinds holding the target (OR); 0 = an older writer (Visual).</summary>
        public byte Modality;
    }

    // ── Pathfinding pipeline (MOD1-P6T2) ───────────────────────────────────────────

    /// <summary>A single path request submitted by a Brain node.</summary>
    [DdsStruct]
    public partial struct DdsPathRequest
    {
        public long           RequestId;
        public RelativeVector3 Start;
        public RelativeVector3 End;
        /// <summary>0=Wheeled, 1=Tracked, 2=Infantry.</summary>
        public byte           MobilityProfile;
        /// <summary>⭐ CE-3129 — the request's forced backend (<c>NavigationBackend</c>; 0 = Auto).</summary>
        public byte           BackendForce;
        /// <summary>⭐ CE-3129 — the request's navmesh layer mask (<c>NavLayerMask</c> bits; 0 = all layers).</summary>
        public int            NavLayerMask;
        /// <summary>⭐ CE-3129 — the actor's road use (<c>RoadUse</c>; 0 = Unspecified), R-230.</summary>
        public byte           RoadUse;
        /// <summary>⭐ CE-3200 — the vehicle's turn radius (m; 0 = do not round the corners), so a solver on another node rounds them
        /// as the in-process one does (CE-3029, Navigation v2 §5.2b). Appended.</summary>
        public float          TurnRadius;
        /// <summary>⭐ <c>CE-3813</c> — 1: the mover stands aboard a craft and nobody ordered this move, so the solver never takes him overboard into the water
        /// (<c>PathfindingRequestEvent.KeepAboard</c>, CE-3812), on whichever node it runs. Appended.</summary>
        public byte           KeepAboard;
        /// <summary>⭐ <c>CE-3824</c> — 1: the move MAY SWIM (<c>PathfindingRequestEvent.MaySwim</c>): the solver opens the shore band's water to it, on whichever node it runs. Appended.</summary>
        public byte           MaySwim;
    }

    /// <summary>Batched path requests published by a Brain node toward the Navigation Solver.</summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile)]
    public partial struct PathRequestBatch
    {
        [DdsKey] public int          SourceNodeId;
        public Vec3d               BatchOrigin;   // local ENU metres (AQ107 B): the anchor the RelativeVector3 offsets are measured from
        [DdsManaged] public List<DdsPathRequest> Requests;
    }

    /// <summary>Computed path result for one request.</summary>
    [DdsStruct]
    public partial struct DdsPathResult
    {
        public long   RequestId;
        public bool   IsReachable;
        public float  TotalDistanceMeters;
        public int    RouteHandle;
        [DdsManaged] public List<RelativeVector3> CoarseWaypoints;
        /// <summary>⭐ CE-3729 — per waypoint, how it is passed (<c>TraversalKind</c>: 0 Walk · 2 Climb · 5 Ladder …), parallel to <see cref="CoarseWaypoints"/>; null / empty = all Walk.
        /// ⛔ Before: positions only — on a split cluster the walker never saw a climb or a ladder on its route and never crossed one.</summary>
        [DdsManaged] public List<short> Traversals;
        /// <summary>⭐ <c>CE-3824</c> (DESIGN_Swimmers_On_The_Navmesh §9 T5) — per waypoint, the surface of its leg (<c>SurfaceType</c>: 3 Water — the leg enters or runs in water), parallel to
        /// <see cref="CoarseWaypoints"/>; null / empty = all Generic. Appended: a ford's Water mark reaches the walker on a split cluster too.</summary>
        [DdsManaged] public List<short> Surfaces;
    }

    /// <summary>Batched path results returned by the Navigation Solver to the requesting node.</summary>
    [DdsTopic]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile)]
    public partial struct PathResponseBatch
    {
        [DdsKey] public int          TargetNodeId;
        /// <summary>High-precision anchor (local ENU metres, AQ107 B) for coordinate reconstruction on the Brain node.</summary>
        public Vec3d                 BatchOrigin;
        [DdsManaged] public List<DdsPathResult> Results;
    }

    // ── Placement pipeline (macros S3a ⑤, docs/DESIGN_Scenario_Macros.md §14.2 SR-180, R-134) — the pathfinding pair's shape ──────────────

    /// <summary>One thing to place: a macro-local key, its wanted point (ENU offset from the batch origin), layer (<c>PlacementLayer</c>) and half-footprint radius.</summary>
    [DdsStruct]
    public partial struct DdsPlacementSlot
    {
        public int             Key;
        public RelativeVector3 Point;
        /// <summary>0 Infantry · 1 Vehicle · 2 Amphibious · 3 Air.</summary>
        public byte            Layer;
        public float           Radius;
        /// <summary>⭐ Macros debt A3 — the network id of the entity this slot MOVES (a reconcile re-placing a kept child); 0 = a new entity.
        /// The solver does not count it as an obstacle to its own (or a sibling's) new spot.</summary>
        public int             Self;
    }

    /// <summary>A placement request from the asking node toward the Navigation Solver (one request per sample).</summary>
    [DdsTopic]
    // ⭐ Reliable + KeepAll (the CE-3095 rule for events): 📌 measured live 2026-11-02 — two instances expanding in one frame sent TWO
    //   requests and the solver's reader (default keep-last-1) received ONE; the dropped expansion fell back to its own terrain.
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile, HistoryKind = DdsHistoryKind.KeepAll)]
    public partial struct PlacementRequestBatchWire
    {
        [DdsKey] public int SourceNodeId;
        public long         RequestId;
        public float        MaxShift;
        public Vec3d        BatchOrigin;   // local ENU metres (AQ107 B): the anchor the RelativeVector3 offsets are measured from
        [DdsManaged] public List<DdsPlacementSlot> Slots;
    }

    /// <summary>The answer for one slot: <c>PlacementOutcome</c> (0 Exact · 1 Shifted · 2 Failed), the point (offset from the batch origin) and a reason.</summary>
    [DdsStruct]
    public partial struct DdsPlacementAnswer
    {
        public int             Key;
        public byte            Outcome;
        public RelativeVector3 Point;
        [DdsManaged] public string Reason;
    }

    /// <summary>The Navigation Solver's answers, addressed to the asking node.</summary>
    [DdsTopic]
    // ⭐ Reliable + KeepAll (the CE-3095 rule for events): 📌 measured live 2026-11-02 — two instances expanding in one frame sent TWO
    //   requests and the solver's reader (default keep-last-1) received ONE; the dropped expansion fell back to its own terrain.
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile, HistoryKind = DdsHistoryKind.KeepAll)]
    public partial struct PlacementResponseBatchWire
    {
        [DdsKey] public int TargetNodeId;
        public long         RequestId;
        public Vec3d        BatchOrigin;
        [DdsManaged] public List<DdsPlacementAnswer> Answers;
    }

    // ── Ground Clamping IG contract (MOD1-P7T1) ──────────────────────────────

    /// <summary>
    /// Wire-format enumeration controlling per-entity terrain clamping on IG nodes.
    /// Mirrors the engine-side <c>Fdp.Modules.Geographic.EClampingMode</c> enum;
    /// kept separate per the Dual-Enum Pattern (MOD1-DESIGN §2.5) so the DDS layer
    /// never takes a compile dependency on the FDP geographic toolkit.
    /// </summary>
    public enum EClampingMode : byte
    {
        /// <summary>Engine decides: grounded vehicle = clamped, airborne = unclamped.</summary>
        CLAMP_DEFAULT   = 0,
        /// <summary>Explicitly clamped — e.g. taxiing aircraft, editor drag-and-drop on terrain.</summary>
        CLAMP_FORCE_ON  = 1,
        /// <summary>Explicitly unclamped — e.g. in-flight, editor aerial drag.</summary>
        CLAMP_FORCE_OFF = 2,
    }

    /// <summary>
    /// Dynamic per-entity clamping override published by SimHost flight-dynamics
    /// and the ExCon editor.  <c>TransientLocal</c> durability guarantees late-joining
    /// IG nodes immediately receive the current state without a republish.
    /// </summary>
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct GroundClampingOverride
    {
        /// <summary>Network entity ID matching <see cref="WorldPos.EntityId"/>.</summary>
        [DdsKey] public int EntityId;

        /// <summary>Desired clamping mode for this entity.</summary>
        public EClampingMode Mode;
    }

    // ── Perception CQRS messages ────────────────────────────────────────────────

    /// <summary>
    /// DDS wire message carrying one thing a unit HEARD, from the node that solves its acoustic sensor to the Brain.
    /// ⭐ <c>CE-3062</c> — ANONYMOUS by design (R-205, "shot from the north"): an estimated position and an uncertainty radius,
    /// never the source's identity (the old <c>SourceEntityIndex</c> is gone). docs/DESIGN_Thermal_And_Acoustic_Sensing.md §5.1.
    /// </summary>
    // ⭐ CE-2106 — depth 1 on an UNKEYED topic is ONE instance: an acoustic solve writes one sample per heard sound for every
    //   listener in the same frame, and each overwrote the one before (measured: the rifleman's shot never reached the Brain,
    //   only the last listener's sample did). Same collapse as CE-3023's SysOpStatus. ⚠ BOUNDED, not KeepAll: Volatile and
    //   BestEffort, so the depth only has to cover one solve's burst.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-msg")]
    [DdsQos(Reliability = DdsReliability.BestEffort, Durability = DdsDurability.Volatile,
            HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 64)]
    public partial struct AudioTargetDetected
    {
        public int  ListenerEntityId;
        public float OriginX;
        public float OriginY;
        public float OriginZ;
        /// <summary>Uncertainty radius of the estimate (metres).</summary>
        public float Radius;
        /// <summary>What was heard (<c>SoundKind</c>: 1 movement, 2 shot, 3 detonation).</summary>
        public byte  Kind;
        /// <summary>⭐ CE-3063 (R-207) — what it sounded like (<c>SoundSourceClass</c>), never the source's identity.</summary>
        public byte  SourceClass;
        /// <summary>⭐ CE-3283 (Q95 A) — the weapon family the ear told (<c>SoundFamily</c>; 0 = not told).</summary>
        public byte  Family;
        /// <summary>⭐ CE-3283 — the TKB type that made it (a weapon / a munition), when the ear told it; 0 otherwise. A TYPE, never an entity.</summary>
        public long  Signature;
        /// <summary>⭐ CE-4666 (D-8) — 1 when heard FROM an opening or a corner (the point is the way in, not the source).</summary>
        public byte  Via;
        /// <summary>⭐ <c>CE-2474</c> (Sensing §8.6d) — the bang's token on the hearing node (0 = a continuous sound); never its source.</summary>
        public long  Sound;
    }

    // SD-S4b (DESIGN_Simulated_Devices sec 3.13b D-82 / D-88 / D-96) - a fire-control DEVICE's FireControl, the Brain group's (the device's own brain writes it: what it asks of its weapon, the guide line, the stick), applied on
    //   every other node - the MUSCLE that flies the round reads it (GuidedRoundSystem). Keyed by the device's network id. Whole component, on change; Target (EntityRef) as its network id.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFireControl
    {
        [DdsKey]
        public int EntityId;
        public byte Ready;
        public byte ViewFromRound;
        public byte Selected;
        public byte Trigger;
        public byte FireMode;
        public byte Aim;
        public byte Guide;
        public byte LockState;
        public uint LaunchSeq;
        public uint TargetSeq;
        public int TargetNetId;
        public float GuideOriginX;
        public float GuideOriginY;
        public float GuideOriginZ;
        public float GuideDirX;
        public float GuideDirY;
        public float GuideDirZ;
        public float LayDirX;
        public float LayDirY;
        public float LayDirZ;
        public float AimPointX;
        public float AimPointY;
        public float AimPointZ;
        public float Steer0;
        public float Steer1;
        public float Zoom;
        public float RangeM;
    }

    // SD-S4b (D-88 / D-99) - the flight of the round a fire-control device launched, the Muscle group's, written by the muscle ON THE WEAPON (a Muscle-group entity; a device is not one) and applied on every other node - the
    //   device's brain reads it. Keyed by the WEAPON's network id. The round as its network id (0 = none / unknown here); the sight line's offset from the round's heading in tenths of a degree is computed where the round is.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityGuidedFlight
    {
        [DdsKey]
        public int EntityId;
        public uint LaunchSeq;
        public int RoundNetId;
        public byte Live;
        public byte State;
        public short AimBearing10;
        public short AimElevation10;
        public int SeekerHit;
        public ushort SeekerRangeM;
        public short TargetBearing10;
        public short TargetElevation10;
    }

    // ⭐ CE-3538 (DESIGN_Simulated_Devices §3.8 LS-14, R7-8) — a device's LASER as its logic points it (LaserPointing), the Brain group's (the device's own brain writes it), applied on every other node —
    //   the MUSCLE traces the beam from it (LaserSpotSystem). Keyed by the device's network id. Whole component, on change. Ordinal 264.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLaserPointing
    {
        [DdsKey]
        public int EntityId;
        public byte On;
        public byte Band;
        public float Power;
        public float DirX;
        public float DirY;
        public float DirZ;
        public uint Seq;
        public ushort Code;
    }

    // ⭐ CE-3538 (D-48, R7-8) — where a device POINTS relative to its mount (DevicePose), the Brain group's (the device's own logic writes it from its operator's look), applied on every
    //   other node — the muscle's beam leaves along it (DevicePoses.TryWorld). Keyed by the device's network id. Whole component, on change. Ordinal 265.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDevicePose
    {
        [DdsKey]
        public int EntityId;
        public float OrientX;
        public float OrientY;
        public float OrientZ;
        public float OrientW;
        public float OffsetX;
        public float OffsetY;
        public float OffsetZ;
        public float FovDegrees;
    }

    // ⭐ CE-3538 (LS-14, R7-8) — where a device's laser LANDS (LaserSpot), the Muscle group's (LaserSpotSystem, on the node that owns the bodies, writes it ON THE DEVICE), applied on every other
    //   node — the device's brain reads its range / designation, the station draws it. Keyed by the device's network id. Whole component, on change; each point's Hit as its network id (0 = terrain / unknown).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityLaserSpot
    {
        [DdsKey]
        public int EntityId;
        public byte Count;
        public byte Preview;
        public uint PointingSeq;
        public float P0X;
        public float P0Y;
        public float P0Z;
        public float P0Range;
        public float P0Strength;
        public int   P0HitNetId;
        public int   P0Part;
        public float P1X;
        public float P1Y;
        public float P1Z;
        public float P1Range;
        public float P1Strength;
        public int   P1HitNetId;
        public int   P1Part;
        public float P2X;
        public float P2Y;
        public float P2Z;
        public float P2Range;
        public float P2Strength;
        public int   P2HitNetId;
        public int   P2Part;
        public float P3X;
        public float P3Y;
        public float P3Z;
        public float P3Range;
        public float P3Strength;
        public int   P3HitNetId;
        public int   P3Part;
    }


    // ⭐ CE-2502 (DESIGN_Drone_Operator_Training.md §13.5 / §13.10 DT-0b) — a drone ground station's COMMAND (RemoteControl), the Brain group's (the station device's own brain writes
    //   it), applied on every other node — the DRONE's brain (RemotePilotBehavior) reads it there. Keyed by the station's network id. Whole component, on change. Ordinal 256 (behaviors' reservation).
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityRemoteControl
    {
        [DdsKey]
        public int EntityId;
        public byte Mode;
        public float Forward;
        public float Lateral;
        public float Yaw;
        public float Vertical;
        public float CameraPitch;
        public uint Seq;
        public byte Stabilise;   // ⭐ CE-2508 (drone §9.2 DR-0) — RemoteControl.Stabilise (0 POS, 1 ATTI); APPENDED, an older sender reads 0 = POS
    }

    // ⭐ CE-2502 — a remotely piloted drone's LINK and telemetry (DroneLink), the Brain group's (its pilot writes it on itself), applied on every other node — the ground station and its OSD
    //   read it. Keyed by the drone's network id. Whole component, on change. Ordinal 257.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDroneLink
    {
        [DdsKey]
        public int EntityId;
        // ⭐ CE-13077 (Drone_War §13.9b) — ⛔ Quality / Jammed / Lost / GpsSats LEFT for dtRadioLink 272 (the motion node's radio model)
        public byte Phase;
        public uint AckSeq;
        public byte Alerts;      // ⭐ CE-2509 — DroneAlerts (GPS · motor · wind)
        public byte WindMps;     // ⭐ CE-2509 — the gust it reports
    }

    /// <summary>⭐ CE-2505 (DESIGN_Malfunctions.md §3a, §3c) — one malfunction row of <see cref="EntityMalfunctions"/>, field for field the registry's 48-byte row (the kind is its
    /// name's hash; the enums as bytes).</summary>
    [DdsStruct]
    public partial struct DdsMalfunctionRow
    {
        public int Kind;
        public uint RequestSeq;
        public ushort RowId;
        public byte State;
        public byte EndedBy;
        public byte Source;
        public byte Expected;
        public byte Mistakes;
        public byte Progress;
        public float Severity;
        public float WithinSeconds;
        public double StartedAt;
        public double EndsAt;
        public double EndedAt;
    }

    // ⭐ CE-2505 (docs/designs/malfunctions/DESIGN_Malfunctions.md §3c, MF-1c) — an entity's MALFUNCTION REGISTRY (Malfunctions), the Brain group's (its own MalfunctionStep writes it),
    //   applied on every other node — the instructor's tab, the measures and the debrief read it. ⛔ The muscle never reads it (marksmanship §26): a malfunction that changes physics
    //   travels as a physical condition (AirframeCondition). Eight flat rows (the EntityPartDamage shape). Keyed by the entity; on change — a row starts or ends. Ordinal 260.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityMalfunctions
    {
        [DdsKey]
        public int EntityId;
        public ushort NextRowId;
        public byte Count;
        public byte Reserved;
        public DdsMalfunctionRow R0;
        public DdsMalfunctionRow R1;
        public DdsMalfunctionRow R2;
        public DdsMalfunctionRow R3;
        public DdsMalfunctionRow R4;
        public DdsMalfunctionRow R5;
        public DdsMalfunctionRow R6;
        public DdsMalfunctionRow R7;
    }

    // ⭐ CE-2502 — a drone's BATTERY (DroneBattery), ⭐ CE-13077 (R-4) the MUSCLE group's (DroneBatterySystem on the node that moves it), applied on every other node — the station's OSD reads it. Keyed by the drone's
    //   network id. On change. Ordinal 258.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDroneBattery
    {
        [DdsKey]
        public int EntityId;
        public float Remaining01;
    }

    // ⭐ CE-13161 — a vehicle RIGGED for an airdrop (CargoRig), the MUSCLE group's (the node that moves it), applied on every other node: the brains wait for it, the map and the IG draw it. Keyed by the vehicle's network id. On change. Ordinal 279.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityCargoRig
    {
        [DdsKey]
        public int EntityId;
        public float SinkMps;
        public float RatedMps;
        public float DeRigSeconds;
        public float DeRigged01;
        public float TouchdownMps;
        public byte FailedCanopies;
    }

    // ⭐ CE-19001 (docs/designs/air-show/DESIGN_Air_Show.md) — an entity's coloured DISPLAY SMOKE (DisplaySmoke), the MUSCLE group's: the node that moves an aircraft switches it where it crosses a waypoint; every other node and the IG draw the trail. A picture only. On change; TransientLocal, so a late joiner has it. Ordinal 280.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDisplaySmoke
    {
        [DdsKey]
        public int EntityId;
        // 1 = emitting.
        public byte On;
        // The colour now, 0xRRGGBBAA.
        public uint Rgba;
        // The entity's own colour, for a switch that names none.
        public uint OwnRgba;
        // Sim time (s) of the last change.
        public double Since;
    }

    // ⭐ CE-19004 — an aircraft's place in a display formation (DisplaySlot), the BRAIN group's: how far behind along the shared line, to the left and above in the line's own frame (m). On change. Ordinal 281.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDisplaySlot
    {
        [DdsKey]
        public int EntityId;
        public float BackM;
        public float LeftM;
        public float UpM;
        // Sim time (s) the leader is at the first waypoint; 0 = at once.
        public double StartAt;
        // Metres higher while joining, another for each aircraft.
        public float JoinUpM;
    }

    /// <summary>⭐ CE-2510 — one row of <see cref="EntityMalfunctionReactions"/>, field for field the judge's 40-byte <c>MalfunctionReaction</c>.</summary>
    [DdsStruct]
    public partial struct DdsMalfunctionReaction
    {
        public ushort RowId;
        public byte Met;
        public byte Reserved;
        public float Seconds;
        public double ReactedAt;
        public double Since;
        public uint AnchorSeq;
        public float AnchorX;
        public float AnchorY;
        public float Within;
    }

    // ⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.4, MF-4) — the trainee's REACTIONS to an entity's malfunctions (MalfunctionReactions), the Brain group's
    //   (the drone's own pilot tick judges them), applied on every other node — the measure and the debrief read them. Eight flat rows. Keyed by the entity; on change (a verdict,
    //   a clock starting). Ordinal 262.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityMalfunctionReactions
    {
        [DdsKey]
        public int EntityId;
        public DdsMalfunctionReaction R0;
        public DdsMalfunctionReaction R1;
        public DdsMalfunctionReaction R2;
        public DdsMalfunctionReaction R3;
        public DdsMalfunctionReaction R4;
        public DdsMalfunctionReaction R5;
        public DdsMalfunctionReaction R6;
        public DdsMalfunctionReaction R7;
    }

    // ⭐ CE-2509 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.10, MF-3) — an aircraft's PHYSICAL condition (AirframeCondition): the share of its thrust it has,
    //   the yaw it drifts by, a gust on top of the wind. Its brain decides it (a malfunction, later a hit), the muscle's motion model applies it — the muscle never learns
    //   why. Keyed by the entity's network id. On change. Ordinal 261.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityAirframeCondition
    {
        [DdsKey]
        public int EntityId;
        public float ThrustFactor;
        public float YawDriftDegS;
        public float GustX;
        public float GustY;
        public byte RadioFault;     // ⭐ CE-13077 — the drone's own radio has failed (the motion node's radio model reads it)
        public byte GpsLost;        // ⭐ CE-13077 — no satellites
        public float DrainFactor;   // ⭐ CE-13077 (R-4) — the battery's drain multiplier (the motion node's battery reads it)
    }

    // ⭐ CE-13088 (Drone_War §14.10) — which drone HQ a drone BELONGS to (DroneHqLink), the Brain group's (its HQ's brain sets it when the strike group is created; a scenario
    //   may author it), applied on every other node — ⭐ the motion node's radio model (CE-13077) needs the HQ as the link's station. Keyed by the drone's network id. Ordinal 273.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDroneHqLink
    {
        [DdsKey]
        public int EntityId;
        public int HqNetworkId;   // the HQ's network id, 0 = none
    }

    // ⭐ CE-13088 (Drone_War §14.10 DW-27) — a drone HQ's live STOCK (DroneStock), the Brain group's (its HQ's brain launches and takes back), applied on every other node.
    //   Keyed by the HQ's network id. On change. Ordinal 274.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityDroneStock
    {
        [DdsKey]
        public int EntityId;
        public long Type0;
        public long Type1;
        public long Type2;
        public long Type3;
        public ushort Count0;
        public ushort Count1;
        public ushort Count2;
        public ushort Count3;
        public ushort Launched;
        public ushort Recovered;
        // ⭐ CE-13109 (Water & Boats §10.9 B6) — slots 4–7, appended: a ship's boats in the same stock
        public long Type4;
        public long Type5;
        public long Type6;
        public long Type7;
        public ushort Count4;
        public ushort Count5;
        public ushort Count6;
        public ushort Count7;
    }

    // ⭐ CE-13077 (Drone_War §13.9b; user: "the whole radio signal strength is nothing for the brain") — a drone's RADIO (RadioLink), the MUSCLE group's (RadioLinkSystem
    //   on the node that moves it: range, walls, the ground, jamming), applied on every other node — the drone's brain (the pilot's failsafe), the station and its OSD read it.
    //   Keyed by the drone's network id. On change. Ordinal 272.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityRadioLink
    {
        [DdsKey]
        public int EntityId;
        public float Quality;
        public byte Jammed;
        public byte Lost;
        public byte GpsSats;
        public byte Walls;
        public byte TerrainBlocked;
    }

    // ⭐ CE-2502 — whether a flyer is AIRBORNE (FlightState.Airborne), the Muscle group's (the motion model on the node that moves it), applied on every other node's copy — the brain's
    //   pilot and battery, threat evaluation, the 3-D body and the sound read it. ONLY the flag: the rest of FlightState stays the muscle's never-sent state. Keyed by the flyer's network id. On change. Ordinal 259.
    [DdsTopic]
    [DdsIdlFile("hrot-sim-desc")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EntityFlightState
    {
        [DdsKey]
        public int EntityId;
        public byte Airborne;
    }

}

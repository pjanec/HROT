using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.Orchestration;
using Fdp.ModuleHost;
using Fdp.ModuleHost.Scheduling;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Fdp.Toolkit.Orchestration.Preview;
using Fdp.Toolkit.Replication.Services;
using Hrot.Map.Common.ClusterLoad;
using Hrot.Map.Common.Services;

namespace Hrot.SimHost.Modules.Orchestration
{
    /// <summary>
    /// What one ECS host hands to <see cref="EcsHostClusterHandlers.Compose"/>. Every field is something the host
    /// HOLDS; ⛔ a host that holds one and leaves it unset is the silent-default defect (CLAUDE.md).
    /// </summary>
    public sealed class EcsHostClusterHandlerInputs
    {
        public required ClusterSlave     Slave        { get; init; }
        public required ModuleHostKernel Kernel       { get; init; }
        public required EntityRepository World        { get; init; }
        public required NodeId              NodeId       { get; init; }
        public required NodeRole         Role         { get; init; }
        public required string           HostLabel    { get; init; }
        /// <summary>The node's staging root — recordings, staged scenarios, the prefetch store.</summary>
        public required string           StagingRoot  { get; init; }

        // ── the recording controller (P5a: EcsRecordReplayController.ForNode) ──
        /// <summary>The replication module's post-seek hook, or null on a host with no transport.</summary>
        public Action? TransportAfterSeek { get; init; }
        /// <summary>The node's lifecycle module — gated during replay and cleared at every world replacement (§2.1m).</summary>
        public Fdp.Toolkit.Lifecycle.EntityLifecycleModule? Elm { get; init; }

        // ── replay load: the groups a replay switches off ──
        public TogglableInputGroup?          InputGroup     { get; init; }
        public TogglableSimulationGroup?     SimGroup       { get; init; }
        public TogglablePostSimulationGroup? PostSimGroup   { get; init; }
        public NetworkLifecycleSystemGroup?  LifecycleGroup { get; init; }
        public Action<bool>?                 BypassLifecycle { get; init; }

        // ── the dry run's event history (D2) ──
        /// <summary>⭐ <c>CE-3314</c> — the step-event window a restore restarts (dry-run exit and checkpoint restore, D4). ⛔ REQUIRED:
        /// the editor and CGF held it (<c>HrotNodeContext.EventAccumulator</c>) and did not pass it, so a restore there kept the old
        /// window (the silent-default rule). A host with no step window says so with an explicit null.</summary>
        public required EventAccumulator? EventAccumulator { get; init; }

        // ── dry run: the non-ECS state it also puts back (DESIGN_Deterministic_Network_Ids.md §2b) ──
        public Fdp.Toolkit.NetworkSpawning.INetworkIdAllocator? IdAllocator { get; init; }
        /// <summary>The node's entity map. ⚠ Null on a host that sets the map singleton AFTER composing — the dry run
        /// then resolves it from the world when it runs (<see cref="PreviewParticipants.EntityMapFromRepository"/>).</summary>
        public NetworkEntityMap? EntityMap { get; init; }
        /// <summary>Copy Transient components in the dry run (the editor's did, HN-016) — until B2's keyframe.</summary>
        public bool DryRunIncludesTransient { get; init; }

        // ── the load phase ──
        public required List<ILoadPartProvider> LoadProviders { get; init; }

        /// <summary>⭐ CE-4078 (R-1046) — the load parts this node's PROFILE adds to its roles' (the Player: <see cref="LoadPart.Map3D"/>). A part with no provider is composed here from <see cref="MapBuildStatus"/> (Map3D) or throws in the chain.</summary>
        public IReadOnlyList<LoadPart> ProfileLoadParts { get; init; } = Array.Empty<LoadPart>();

        /// <summary>⭐ CE-4078 — where the 3-D map step reads the map's build from (resolved each poll: the map is attached after the node is composed). Null result ⇒ nothing to build (headless).</summary>
        public Func<Fdp.Toolkit.Orchestration.IMapBuildStatus?>? MapBuildStatus { get; init; }

        /// <summary>⭐ CE-11026 (R-11009) — the node's linked-client registry (<c>HrotNodeContext.LinkedClients</c>): the load phase composes a <see cref="LinkedClientLoadStep"/> from it for EVERY ECS host. Null only on a host with no context (a rail); a node with no client offered resolves the step at once.</summary>
        public Hrot.Common.Infrastructure.LinkedClients? LinkedClients { get; init; }
        /// <summary>The host's own scenario handlers (episode load), placed after the shared ones and before the chain.</summary>
        public IReadOnlyList<IClusterStateHandler> ScenarioHandlers { get; init; } = Array.Empty<IClusterStateHandler>();
        public IClusterStateHandler? ScenarioSaveHandler { get; init; }

        /// <summary>⭐ CE-4326 (Presets §9a.2) — the host's scenario serializer, handed to the dry run so a Preview's preset binds its params in place
        /// (null on a host that loads no scenarios).</summary>
        public Fdp.Toolkit.Scenario.ScenarioSerializer? ScenarioSerializer { get; init; }

        // ── terrain / zone ops ──
        public TerrainLoadService? TerrainService     { get; init; }
        /// <summary>Where the D5 identity check reads the staged header; null where nothing is staged (the editor).</summary>
        public string?             TerrainStagingRoot { get; init; }
    }

    /// <summary>The objects <see cref="EcsHostClusterHandlers.Compose"/> built that the host keeps using.</summary>
    public sealed record EcsHostClusterHandlers(
        EcsRecordReplayController RecordReplayController,
        ReferencePreviewHandler   DryRun,
        Fdp.Toolkit.Replay.WorldChangeCheck ChangeCheck,
        ClusterView View)
    {
        /// <summary>⭐ B-14 / Edit-mode undo (📄 docs/UX/DESIGN_Edit_Mode_Undo.md §2.3, R-174) — the world states an undo goes back to, over the SAME
        /// participants the dry run brackets (built here from the one list, so the two can never differ). Empty until a host records steps (the editor).</summary>
        public Fdp.Toolkit.Replay.WorldSnapshotRing UndoRing { get; init; } = new();

        /// <summary>⭐ CE-3565 (restore design §1n) — the node's ONE restore set, handed to every restore of its world (the dry run, the checkpoint, the review,
        /// the undo ring — and a host's own restore, the editor's R1). ⛔ A host never assembles it again.</summary>
        public Fdp.Toolkit.Replay.RestoreParticipants Restore { get; init; } = Fdp.Toolkit.Replay.RestoreParticipants.None;

        /// <summary>
        /// ⭐⭐⭐ <c>D16</c> (<c>R-3046</c>) — <b>THE cluster handlers of an ECS host, composed in ONE place.</b> The recording
        /// controller, replay load, checkpoint, dry run, prefetch, terrain/zone ops, the host's scenario handlers, the load
        /// chain, the scenario-save/archive pair and live load — in one order for every host.
        /// <para>📐 Measured before this existed (restore design §1b U3): <c>NodeBootstrapper</c> (SimHost, IG, traffic,
        /// Stride), <c>CgfSubsystem</c> and <c>EditorSubsystem</c> each wrote this set by hand, and they had drifted — the
        /// checkpoint handler only on the first, the editor's recorder built without <c>ForNode</c> (no ELM gate on a
        /// seek), its replay handler without the world-replacement hook, and its dry run on no slave at all.</para>
        /// <para>⚠ <b>Order is load-bearing</b>: <see cref="ClusterSlave"/> gives an operation to the FIRST claimant and
        /// returns. Replay load is first (it must claim <c>PrepareLive</c> while a replay is active); live load is last
        /// (it claims what nothing before it did).</para>
        /// 📄 docs/DESIGN_Checkpoint_And_Dry_Run_Restore.md §1b, D14–D16.
        /// </summary>
        public static EcsHostClusterHandlers Compose(EcsHostClusterHandlerInputs h)
        {
            if (h is null) throw new ArgumentNullException(nameof(h));
            var slave = h.Slave;

            // P5a — the ONE recording controller: a seek clears the ELM's bookkeeping, and the ELM is gated in replay.
            var controller = EcsRecordReplayController.ForNode(h.Kernel, h.NodeId, h.World, h.TransportAfterSeek, h.Elm);
            // ⭐ CE-4331 ① — every recording carries the node's name, subsystem and roles (an AAR on another cluster places files by them, §9a)
            controller.RecordingNodeName  = slave.NodeName;
            controller.RecordingSubsystem = slave.SubsystemName;
            controller.RecordingRoles     = (int)h.Role;
            Action<bool>? worldReplaced = h.Elm == null ? null : h.Elm.OnWorldReplaced;
            // ⭐⭐ CE-3565 (restore design §1n) — what EVERY restore of this node's world resets beside the world, composed ONCE and handed to the dry run,
            //   the checkpoint and the review alike (WorldPutBack): the step history, the ELM's world replacement, the kernel's resume (events at the snap,
            //   the slow modules' schedule). 🔒 User: "pls share the same code, no duplication".
            var restore = new Fdp.Toolkit.Replay.RestoreParticipants(h.EventAccumulator, worldReplaced, h.Kernel.ResumeAfterRestore);

            // 1. Replay load — FIRST, so it claims PrepareLive while a replay is active (live-from-replay, CGF1-S0305).
            var replayLoad = new ReferenceReplayLoadHandler(
                controller, h.InputGroup, h.SimGroup, h.PostSimGroup, h.LifecycleGroup, h.BypassLifecycle,
                h.StagingRoot,
                suspendGlobalTimePush: h.Kernel.SuspendGlobalTimePush,
                resumeGlobalTimePush:  h.Kernel.ResumeGlobalTimePush,
                // §2.1m step 3 — the ELM's bookkeeping is discarded at EVERY world replacement.
                worldReplaced:         worldReplaced,
                world:                 h.World);   // ⭐ CE-3337 — a branch's after-restore step runs on it
            slave.RegisterHandler(replayLoad);

            // 2. Checkpoint — ⭐ CE-3299 B3 (R-3044): a keyframe the node's LIVE recording writes on request, on EVERY host (the
            //    'FDPC' worker it replaced lived on SimHost only, so CGF, IG, Stride, traffic and the editor took none).
            //    ⭐ B4 (§1h): and the RESTORE — so it is handed everything a restore touches (the silent-default rule).
            slave.RegisterHandler(new ReferenceCheckpointHandler(
                () => controller.ActiveRecordingModule, controller, h.World, restore, h.StagingRoot));   // ⭐ CE-3565 — the ONE restore set

            // 2b. ⭐ CE-3329 P3 — During Action Review: the SAME controller (the replay of the OPEN recording), the SAME gates (the replay
            //     load's), the checkpoint's return (PutBack) — every dependency a restore touches, handed over (the silent-default rule).
            slave.RegisterHandler(new ReferenceReviewHandler(
                controller, () => controller.ActiveRecordingModule, replayLoad, h.World, restore, storageDirectory: h.StagingRoot,
                episodeRecorders: () => controller.EpisodeRecorders));   // ⭐ CE-3329 row 44 — a review suspends them too

            // 3. Dry run (D14) — this node puts back its OWN world, id pool, entity map and ELM queues (HN-017/HN-018).
            var rewindables = new List<IPreviewRewindable>();
            if (h.IdAllocator != null)
                rewindables.Add(PreviewParticipants.IdAllocator(h.IdAllocator));
            rewindables.Add(h.EntityMap != null
                ? PreviewParticipants.EntityMap(h.EntityMap)
                : PreviewParticipants.EntityMapFromRepository(h.World));
            // ⭐ CE-3565 — the ELM is NOT a bracket participant any more: the ONE put-back resets it for every restore (restore.WorldReplaced — the same two calls)
            var dryRun = new ReferencePreviewHandler(h.World, rewindables, includeTransient: h.DryRunIncludesTransient, restore: restore,
                                                  scenarioSerializer: h.ScenarioSerializer);   // ⭐ CE-4326 §9a.2 — a preset's params, in place
            slave.RegisterHandler(dryRun);

            // 4. Prefetch — stage scenario files and ACK.
            slave.RegisterHandler(new ReferencePrefetchHandler(new LocalDiskStorageProvider(h.StagingRoot)));

            // 5. Terrain / zone ops (D3) — on every ECS host; a host with nothing to make resident still ACKs.
            TerrainAssetRegistrar.Register(slave, h.TerrainService, h.World, h.NodeId, h.TerrainStagingRoot);

            // 6. The host's own scenario handlers (episode load).
            foreach (var handler in h.ScenarioHandlers)
                slave.RegisterHandler(handler);

            // 6b. ⭐⭐ CE-4093 (AQ108 D20) — the unsaved-changes check, ONE per node: its state lives HERE, in the host composition, never in the ECS
            //     world (a baseline in the world would itself change it). The handler answers a master's CHECK ROUND; the load chain (7) takes the
            //     baseline when a load into editing resolves — a late joiner's catch-up is the same chain — and the save wrapper (8) after a
            //     completed save round: every host passes through all three by construction.
            var changeCheck = new Fdp.Toolkit.Replay.WorldChangeCheck();
            slave.RegisterHandler(new WorldChangeCheckHandler(changeCheck, h.World));

            // 7. The load-phase chain (L2) — once, after every provider is known; before live load, which keeps FinalizeLive.
            // ⭐ CE-3354 ③ / Node Features F-17 — for ANY host that supplies a map (its status): the 3-D map step is in the chain, gated per load by the node's `map3d.in-load` feature
            //     (the Player: ON by default; the others when an operator switches it on). The load FREEZES the feature before the step prepares, so the step reads the load's answer.
            //     A load that does not wait resolves at once and starts no build.
            if (h.MapBuildStatus != null && !h.LoadProviders.Any(p => p.Part == LoadPart.Map3D))
                h.LoadProviders.Add(new MapBuildLoadStep(h.MapBuildStatus, () => Hrot.Common.Infrastructure.Map3dInLoadFeature.IsOn(h.Kernel.FeatureGate)));
            var chainParts = h.MapBuildStatus == null ? h.ProfileLoadParts : h.ProfileLoadParts.Append(LoadPart.Map3D).ToList();
            // ⭐⭐ CE-11026 (R-11009, DESIGN_Linked_Client_Director §2d-1) — the node's LINKED CLIENT: its step is in EVERY host's chain, AFTER the terrain and the map (the client loads the world those commit). A node with no
            //     client offered resolves it at once; an offered client is told at the commit (BeginWorld) and polled until its world is ready.
            if (h.LinkedClients != null)
            {
                if (!h.LoadProviders.Any(p => p.Part == LoadPart.LinkedClient))
                    h.LoadProviders.Add(new LinkedClientLoadStep(h.LinkedClients));
                chainParts = chainParts.Append(LoadPart.LinkedClient).ToList();
            }

            var chain = LoadPhaseChain.FromRoles(
                h.Role, h.LoadProviders, h.World,
                profileParts:        chainParts,
                recordingController: controller,
                storageDirectory:    h.StagingRoot,
                hostLabel:           h.HostLabel,
                entityMap:           h.EntityMap,
                changeCheck:         changeCheck);
            slave.RegisterHandler(chain);
            // ⭐⭐ CE-11025 (Q113-J) — a replay open makes the RECORDING's terrain resident through this chain's shared parts (terrain → map →
            //     linked client), on every ECS host by construction (the silent-default rule: the handler built in step 1 is handed the chain).
            replayLoad.WorldLoad = chain;

            // 8. Scenario save + recording archive (CE-279 Layer A). ⭐ CE-4093 — a save handler is wrapped so the node's part of a completed save
            //    round re-baselines the check.
            SerializeLocalRegistrar.Register(slave,
                h.ScenarioSaveHandler is null ? null : new BaselineAfterSaveHandler(h.ScenarioSaveHandler, changeCheck, h.World),
                h.StagingRoot, h.NodeId);

            // 9. Live load — LAST: FinalizeLive, and a cold PrepareLive nothing above claimed.
            slave.RegisterHandler(new ReferenceLiveLoadHandler(controller, h.StagingRoot));

            return new EcsHostClusterHandlers(controller, dryRun, changeCheck, slave.View) { UndoRing = new Fdp.Toolkit.Replay.WorldSnapshotRing(rewindables, restore: restore), Restore = restore };   // ⭐ CE-1436 — the node's ONE cluster read model (the slave owns it, so no host can lack it)
        }
    }
}

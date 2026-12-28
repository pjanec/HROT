using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Hrot.NED.Descriptors.Orchestration;
using Hrot.Network.Orchestration;
using Hrot.Orchestrator;
using Fdp.Core;
using Fdp.Toolkit.Time.Domain;
using ImGuiNET;
using NodeEditor.Core.Widgets;
using FdpClusterOpType        = Fdp.Toolkit.Orchestration.ClusterOpType;
using FdpClusterState         = Fdp.Toolkit.Orchestration.ClusterState;
using TransitionStateIntent   = Fdp.Toolkit.Orchestration.TransitionStateIntent;
using BuildTerrainAssetIntent = Fdp.Toolkit.Orchestration.BuildTerrainAssetIntent;
using AssetOpIntent           = Fdp.Toolkit.Orchestration.AssetOpIntent;
using ManageEpisodeIntent     = Fdp.Toolkit.Orchestration.ManageEpisodeIntent;
using ExecuteStorageOpIntent  = Fdp.Toolkit.Orchestration.ExecuteStorageOpIntent;
using StorageOpType           = Fdp.Toolkit.Orchestration.StorageOpType;
using SeekReplayIntent        = Fdp.Toolkit.Orchestration.SeekReplayIntent;
using CancelOperationIntent   = Fdp.Toolkit.Orchestration.CancelOperationIntent;

namespace Hrot.Orchestrator.Panels;

/// <summary>
/// ImGui scenario and episode control panel for the Orchestrator subsystem (CGF1-S0506).
///
/// <para>CQRS read-model: reads all cluster state from <see cref="ClusterUiCache"/>;
/// emits commands via <see cref="DdsWriter{T}"/>. No direct reference to
/// <see cref="ClusterMaster"/> or any local service.</para>
///
/// Renders: Bootstrap banner, Node Health table, Time Control, 2PC History,
/// Status Banner, Cluster Control, Checkpoint, Scenario, Replay, Episodes, Archive.
/// </summary>
public sealed class ClusterScenarioPanel
{
    // ── Dependencies ──────────────────────────────────────────────────────
    // One of these two is always non-null depending on construction path:
    //  - _master: Orchestrator's internal panel  — direct binding to ClusterMaster
    //  - _bus:    remote client (ExCon)          — sends commands over FdpEventBus
    private readonly ClusterMaster? _master;
    private readonly FdpEventBus?   _bus;
    private readonly ClusterUiCache _uiCache;

    /// <summary>⭐ E4 — per-node outcomes of the terrain build this panel requested (§8.3 N5).</summary>
    private readonly TerrainBuildOutcomeTracker _terrainBuild = new();
    private readonly Hrot.Orchestrator.Panels.AssetOpStatusTracker _assetOp = new();
    private int _assetNodeId = -1;
    private int _assetKindIndex;
    private static readonly string[] AssetKinds =
    {
        Fdp.Toolkit.Orchestration.Assets.AssetTokens.Kinds.Blueprint,
        Fdp.Toolkit.Orchestration.Assets.AssetTokens.Kinds.BTree,
        Fdp.Toolkit.Orchestration.Assets.AssetTokens.Kinds.Hsm,
    };

    // ── Helper: send a request via whichever channel is available ─────────
    private void SendRequest(ClusterOpRequest req)
    {
        if (_master != null)
        {
            _master.HandleClusterOpRequest(req);
            return;
        }

        // Bus path (remote/ExCon): publish typed intents consumed by ClusterOpEgressTranslator.
        // HEXAG2-S012: zero ClusterOpIntent references; each operation type is mapped directly.
        switch ((FdpClusterOpType)(int)req.OperationType)
        {
            // ⭐ CE-1439 — PauseTime / ResumeTime / StepTime / SetTimeScale / TakeCheckpoint are no longer built here: the panel's controls ask the host's transport and run choice
            //   (ClusterPanelRunControls), the ONE place those intents are published. ⛔ A second mapping of them in this switch was the duplicate.

            case FdpClusterOpType.TransitionState:
            {
                var intent = ParseTransitionStateIntent(req);
                _bus!.PublishManaged(intent);
                break;
            }

            case FdpClusterOpType.ManageEpisode:
            {
                var intent = ParseManageEpisodeIntent(req);
                _bus!.PublishManaged(intent);
                break;
            }

            // CE-278: FdpClusterOpType.SaveScenario (=2) retired — no local intent published.

            case FdpClusterOpType.ExportArchive:
                _bus!.PublishManaged(new ExecuteStorageOpIntent
                {
                    RequestId  = req.RequestId,
                    Operation  = StorageOpType.Export,
                    ExerciseId = (Fdp.Core.ExerciseId)(ExtractGuidField(req.PayloadJson)),
                });
                break;

            case FdpClusterOpType.ImportArchive:
                _bus!.PublishManaged(new ExecuteStorageOpIntent
                {
                    RequestId  = req.RequestId,
                    Operation  = StorageOpType.Import,
                    ExerciseId = (Fdp.Core.ExerciseId)(ExtractGuidField(req.PayloadJson)),
                });
                break;

            case FdpClusterOpType.ReplaySeek:
            {
                _bus!.PublishManaged(SeekReplayPayloadDto.Decode(req.RequestId, req.PayloadJson));   // ⭐ CE-3329 — the one decoding
                break;
            }

            // ⭐ E4 — without this arm the build request would be silently DROPPED on the bus path
            //    (remote / ExCon), so the button would work when the panel holds the master and do
            //    nothing when it does not. ⛔ That asymmetry is the shape this switch exists to avoid.
            case FdpClusterOpType.BuildTerrainAsset:
                _bus!.PublishManaged(new BuildTerrainAssetIntent
                {
                    RequestId = req.RequestId,
                    Kinds     = TryParseTerrainKinds(req.PayloadJson),
                });
                break;

            // ⭐ CE-3021 — publish / refresh on the remote path (forwarded by ClusterOpEgressTranslator).
            case FdpClusterOpType.PublishAssets:
            case FdpClusterOpType.RefreshAssets:
            {
                AssetOpPayloadDto? dto = null;
                try { dto = JsonSerializer.Deserialize<AssetOpPayloadDto>(req.PayloadJson ?? "", OrchestrationJsonOptions.Default); }
                catch (JsonException) { }
                _bus!.PublishManaged(new AssetOpIntent
                {
                    RequestId = req.RequestId,
                    Refresh   = (FdpClusterOpType)(int)req.OperationType == FdpClusterOpType.RefreshAssets,
                    Kind      = dto?.Kind,
                    NodeId    = (Fdp.Core.NodeId)(dto?.NodeId ?? 0),
                });
                break;
            }

            case FdpClusterOpType.CancelOperation:
                _bus!.PublishManaged(new CancelOperationIntent
                {
                    TargetRequestId = Guid.TryParse(req.PayloadJson, out var tid) ? tid : req.RequestId,
                });
                break;
        }
    }

    // ── Payload parsing helpers (bus path only) ────────────────────────────

    /// <summary>⭐ E4 — the build op's kinds. ⚠ null means ALL kinds, never "none".</summary>
    private static string[]? TryParseTerrainKinds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var dto = JsonSerializer.Deserialize<TerrainAssetBuildPayloadDto>(
                json, OrchestrationJsonOptions.Default);
            return dto?.Kinds;
        }
        catch (JsonException) { return null; }
    }

    private static Guid ExtractGuidField(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Guid.Empty;
        try
        {
            var dto = JsonSerializer.Deserialize<ArchivePayloadDto>(json, OrchestrationJsonOptions.Default);
            return dto?.ExerciseId ?? Guid.Empty;
        }
        catch { }
        return Guid.Empty;
    }

    private static TransitionStateIntent ParseTransitionStateIntent(ClusterOpRequest req)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<TransitionPayloadDto>(req.PayloadJson, OrchestrationJsonOptions.Default);
            // ⭐ R-3055 — the ONE decoding (it dropped CheckpointingSeconds and TargetWallTicks here)
            if (dto?.TargetState is not null) return dto.ToIntent(req.RequestId);
        }
        catch { }
        return new TransitionStateIntent { TransactionId = req.RequestId };
    }

    private static ManageEpisodeIntent ParseManageEpisodeIntent(ClusterOpRequest req)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<ManageEpisodePayloadDto>(req.PayloadJson, OrchestrationJsonOptions.Default);
            return new ManageEpisodeIntent
            {
                TransactionId = req.RequestId,
                Spec          = dto?.ToSpec() ?? default,
            };
        }
        catch { }
        return new ManageEpisodeIntent { TransactionId = req.RequestId };
    }

    // ── Adapter properties: use _master when present, else fall back to _uiCache ─
    private bool         IsBootstrapped    => _master?.BootstrapComplete     ?? _uiCache.IsBootstrapped;
    private bool         HasFlight         => _master?.HasInFlightTransaction ?? _uiCache.HasInFlightTransaction;
    private ClusterState EffectiveState    => _master?.CurrentClusterState     ?? _uiCache.CurrentState;
    private Guid         EffectiveExerciseId => _master?.ActiveExerciseId      ?? _uiCache.ActiveExerciseId;
    private DistributedTransaction? EffectiveActiveTx
        => _master?.ActiveTransaction ?? _uiCache.ActiveTransaction;
    private IReadOnlyList<DistributedTransaction> EffectiveTxHistory
        => (IReadOnlyList<DistributedTransaction>?)_master?.TransactionHistory ?? _uiCache.TxHistory;
    private IReadOnlyList<ClusterState> EffectiveReachable
        => _master?.GetReachableTargets() ?? _uiCache.ReachableTargets;
    private IReadOnlyCollection<Guid> EffectiveEpisodes
        => _uiCache.ActiveEpisodes;

    // ── Asset combo state (S0504 / S0506) ────────────────────────────────
    private int _selectedLoadScenarioIdx = -1;
    private int _selectedExerciseIdx        = -1;
    private bool _startPaused = false;

    // ⭐⭐⭐ CE-1439 (AQ108 §2.12) — this panel is the MONITOR; what it ASKS for (pause / resume / step / speed, the loads, Open AAR, the checkpoint) goes through the host's ONE run
    //   surfaces — the transport's USER entry, the run choice and the scenario session — via ClusterPanelRunControls. ⛔ The panel's own ScenarioLoadSequence (CE-295's copy of the session's)
    //   and its own pause / step / checkpoint / replay-transition requests are GONE.
    private ClusterPanelRunControls? _controls;
    private bool _controlsAreOwned;

    /// <summary>
    /// ⭐ The host's run surfaces. A host that HAS them (the Orchestrator, the editor) passes them — ⛔ a production caller that holds the dependency must pass it. A host that composes none (ExCon,
    /// being retired — R-3067) gets the SAME shared classes built over this panel's own bus, advanced by <see cref="Update"/>; a panel with neither (the master-bound ctor, no bus) has its
    /// controls disabled, with the reason shown.
    /// </summary>
    public ClusterPanelRunControls? RunControls
    {
        get => _controls ??= BuildOwnedControls();
        set { _controls = value; _controlsAreOwned = false; }
    }

    private ClusterPanelRunControls? BuildOwnedControls()
    {
        if (_bus is null) return null;
        _controlsAreOwned = true;
        return ClusterPanelRunControls.OverBus(_bus, () => _uiCache.View, () => _uiCache.MasterSimTime);
    }

    private int _selectedEpisodeIdx        = -1;
    private string _episodeFilter          = "";
    private string _loadScenarioFilter     = "";

    /// <summary>⭐ CE-6670 — the sim time the panel shows: the HOST's transport clock (the toolbar's), else the cache's. ⛔ The staged editor's cache holds no
    /// controller, so it read 0 through a running exercise.</summary>
    public double ShownSimTime => RunControls?.Transport.TotalTime ?? _uiCache.MasterSimTime;

    // ── Replay section state ──────────────────────────────────────────────
    private float  _seekSliderValue = 0f;

    // ── Seek debounce (S0503) ─────────────────────────────────────────────
    private float _seekDebounceTimer = 0f;
    private bool  _seekPending       = false;

    // ── Archive Management state (S0505) ──────────────────────────────────
    private int  _selectedArchiveIdx     = -1;
    private int  _selectedUnarchivedIdx  = -1;
    private Guid _activeArchiveOpId      = Guid.Empty;

    // ── Step size for deterministic stepping ─────────────────────────────
    private float _stepDeltaSeconds = 1f / 60f;

    // ── Child window sizes ────────────────────────────────────────────────
    private static readonly Vector2 AutoSize = Vector2.Zero;

    /// <param name="clusterMaster">ClusterMaster — source of true internal state and command target (Orchestrator path).</param>
    /// <param name="uiCache">Network cache — used for asset inventory and time data.</param>
    /// <summary>⭐ CE-4330 ⑥ — this host's storage transfers (the run choice's, composed once by the window controller): the archive section draws their job list.
    /// Null ⇒ the section keeps its one-op progress block (a host that composes none).</summary>
    public Func<Hrot.UI.Common.Storage.StorageTransfers?>? Transfers { get; set; }

    /// <summary>⭐ CE-4330 ⑥ — the job list the archive section drew last (null before any).</summary>
    internal Hrot.UI.Common.Panels.StorageJobList? JobList => _jobList;

    private Hrot.UI.Common.Panels.StorageJobList? _jobList;
    private Hrot.UI.Common.Storage.StorageTransfers? _jobListFor;

    public ClusterScenarioPanel(ClusterMaster clusterMaster, ClusterUiCache uiCache)
    {
        _master  = clusterMaster ?? throw new ArgumentNullException(nameof(clusterMaster));
        _uiCache = uiCache       ?? throw new ArgumentNullException(nameof(uiCache));
        _bus     = null;
    }

    /// <param name="bus">Event bus for publishing typed intent commands (remote/ExCon path).</param>
    /// <param name="uiCache">Network projection cache to read cluster state from.</param>
    public ClusterScenarioPanel(FdpEventBus bus, ClusterUiCache uiCache)
    {
        _bus     = bus     ?? throw new ArgumentNullException(nameof(bus));
        _uiCache = uiCache ?? throw new ArgumentNullException(nameof(uiCache));
        _master  = null;
    }

    /// <summary>Advances the seek debounce timer. Call once per frame from the subsystem Update().</summary>
    public void Update(float dt)
    {
        if (_controlsAreOwned) RunControls?.Update();   // ⭐ CE-1439 — only controls this panel built itself; a host advances its own
        if (!_seekPending) return;
        _seekDebounceTimer -= dt;
        if (_seekDebounceTimer > 0f) return;

        _seekPending = false;
        // ⭐ CE-3330 E4 — the slider is on the session's axis (Sim: sim seconds; Wall: seconds after the zero)
        SendRequest(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = ClusterOpType.ReplaySeek,
            PayloadJson   = JsonSerializer.Serialize(ReplaySliderAxis.Seek(_uiCache.ReplayAxis, _seekSliderValue), OrchestrationJsonOptions.Default),
        });
    }

    /// <summary>
    /// Renders all panel sections. Must be called from within an active ImGui frame.
    /// </summary>
    /// <param name="cache">Cache snapshot for this frame (same instance as constructed with).</param>
    /// <param name="disableAll">When <c>true</c>, all interactive controls are disabled.</param>
    public void Render()
    {
        // Compute disable flag from ClusterMaster's true internal state.
        // HasInFlightTransaction is reset to false immediately after the fan-out
        // completes, so buttons re-enable as soon as the transition is dispatched.
        bool disableAll = !IsBootstrapped || HasFlight;

        // ── Bootstrap banner ───────────────────────────────────────────────
        if (!IsBootstrapped)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.8f, 0.2f, 1f));
            ImGui.TextWrapped("Cluster not bootstrapped — waiting for mandatory nodes.");
            ImGui.PopStyleColor();
            ImGui.Separator();
        }

        // ── Node Health table ──────────────────────────────────────────────
        RenderNodeHealthTable();

        // ── Time Control section (S0503) ───────────────────────────────────
        RenderTimeControl(disableAll);

        // ── 2PC History table (S0501) ──────────────────────────────────────
        RenderTxHistory();

        ImGui.Separator();

        // ── 1. Status Banner (always enabled) ─────────────────────────────
        RenderStatusBanner();

        // ── 2. Cluster Control ───────────────────────────────────────────────
        RenderClusterControl(disableAll);

        // ── 3. Checkpoint ─────────────────────────────────────────────────
        RenderCheckpointSection(EffectiveState, disableAll);
        RenderTerrainSection(disableAll);
        RenderAssetsSection(disableAll);

        // ── 4. Scenario ────────────────────────────────────────────────────
        RenderScenarioSection(disableAll);

        // ── 5. Replay ──────────────────────────────────────────────────────
        RenderReplaySection(disableAll);

        // ── 6. Episodes ─────────────────────────────────────────────────────
        RenderEpisodesSection(disableAll);

        // ── 7. Archive Management ──────────────────────────────────────────
        RenderArchiveSection(disableAll);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Sections moved from OrchestratorSubsystem.DrawUI()
    // ─────────────────────────────────────────────────────────────────────────

    private void RenderNodeHealthTable()
    {
        if (!SectionHeader.Draw("hdr.health", "Node Health", "section/health", ImGuiTreeNodeFlags.DefaultOpen)) return;

        double nowSec = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        if (ImGui.BeginTable("NodeHealth", 5,
                ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("NodeId");
            ImGui.TableSetupColumn("Subsystem");
            ImGui.TableSetupColumn("Last HB (ms ago)");
            ImGui.TableSetupColumn("State");
            ImGui.TableSetupColumn("RAM (MB)");
            ImGui.TableHeadersRow();

            if (_master != null)
            {
                foreach (var kv in _master.NodeRoster.ActiveNodes)
                {
                    var p     = kv.Value;
                    var msAgo = p.LastHeartbeatUtcSeconds > 0
                        ? (int)((nowSec - p.LastHeartbeatUtcSeconds) * 1000.0)
                        : -1;
                    var ramMb = p.RamUsedBytes / (1024.0 * 1024.0);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn(); ImGui.Text(p.NodeId.ToString());
                    ImGui.TableNextColumn(); ImGui.Text(p.SubsystemName ?? "—");
                    ImGui.TableNextColumn(); ImGui.Text(msAgo >= 0 ? msAgo.ToString() : "—");
                    ImGui.TableNextColumn(); ImGui.Text(p.LocalClusterState.ToString());
                    ImGui.TableNextColumn(); ImGui.Text($"{ramMb:F1}");
                }
            }
            else
            {
                foreach (var kv in _uiCache.ActiveNodes)
                {
                    var hb    = kv.Value;
                    long lastSeenMs = _uiCache.GetNodeLastSeenMs(hb.NodeId);
                    var msAgo = lastSeenMs > 0
                        ? (int)((nowSec * 1000.0) - lastSeenMs)
                        : -1;
                    var ramMb = hb.RamUsedBytes / (1024.0 * 1024.0);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn(); ImGui.Text(hb.NodeId.ToString());
                    ImGui.TableNextColumn(); ImGui.Text(hb.SubsystemName ?? "—");
                    ImGui.TableNextColumn(); ImGui.Text(msAgo >= 0 ? msAgo.ToString() : "—");
                    ImGui.TableNextColumn(); ImGui.Text(hb.LocalClusterState.ToString());
                    ImGui.TableNextColumn(); ImGui.Text($"{ramMb:F1}");
                }
            }
            ImGui.EndTable();
        }
    }

    private void RenderTimeControl(bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.time", "Time Control", "section/time", ImGuiTreeNodeFlags.DefaultOpen)) return;

        long   wallTicks   = DateTimeOffset.UtcNow.Ticks;
        string wallTimeStr = new DateTime(wallTicks, DateTimeKind.Utc).ToString("HH:mm:ss.fff");
        ImGui.Text($"Wall Time: {wallTimeStr}");

        var   simSpan  = TimeSpan.FromSeconds(ShownSimTime);
        string simStr  = $"{(int)simSpan.TotalHours:D2}:{simSpan.Minutes:D2}:{simSpan.Seconds:D2}.{simSpan.Milliseconds:D3}";
        string status  = _uiCache.IsPaused ? "PAUSED" : "RUNNING";
        ImGui.Text($"Sim Time: {simStr} [{status}]");

        if (disableAll) ImGui.BeginDisabled();

        float timeScale = _uiCache.MasterTimeScale;
        bool isPaused = _uiCache.IsPaused;
        var controls = RunControls;
        if (controls is null) ImGui.TextDisabled("(no run controls on this host)");
        // ⭐ CE-1439 — the USER's ▶ / Step / speed, through the host's transport + run choice (⛔ no intents of this panel's own)
        bool canPlay = controls?.CanPlayPause ?? false;
        if (!canPlay) ImGui.BeginDisabled();
        if (ImGui.Button(isPaused ? "Resume##OrcResume" : "Pause##OrcPause"))
            controls!.PauseOrResume();
        if (!canPlay) ImGui.EndDisabled();

        ImGui.SameLine();
        bool canStep = isPaused && (controls?.CanStep ?? false);
        if (!canStep) ImGui.BeginDisabled();
        ImGui.SetNextItemWidth(80f);
        ImGui.InputFloat("Step (s)##OrcStepDelta", ref _stepDeltaSeconds, 0f, 0f, "%.4f");
        if (_stepDeltaSeconds <= 0f) _stepDeltaSeconds = 1f / 60f;
        ImGui.SameLine();
        if (ImGui.Button("Step##OrcStep"))
            controls!.Step(_stepDeltaSeconds);
        if (!canStep) ImGui.EndDisabled();

        ImGui.SameLine();
        ImGui.SetNextItemWidth(150f);
        if (controls is null) ImGui.BeginDisabled();
        if (ImGui.SliderFloat("Speed##OrcSpeed", ref timeScale, 0.1f, 10.0f, "%.1fx"))
            controls?.SetTimeScale(timeScale);
        if (controls is null) ImGui.EndDisabled();

        if (disableAll) ImGui.EndDisabled();
    }

    private void RenderTxHistory()
    {
        if (!SectionHeader.Draw("hdr.2pc", "2PC History", "tab/history")) return;

        var history    = EffectiveTxHistory;
        float rowHeight = ImGui.GetTextLineHeightWithSpacing();
        if (ImGui.BeginTable("TxHistory", 5,
                ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable |
                ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.ScrollY,
                new Vector2(0, rowHeight * 11.5f)))
        {
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("TransactionId");
            ImGui.TableSetupColumn("Transition");
            ImGui.TableSetupColumn("Status");
            ImGui.TableSetupColumn("ACKs");
            ImGui.TableSetupColumn("Payload");
            ImGui.TableHeadersRow();

            foreach (var tx in history)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                string shortId = tx.TransactionId.ToString();
                bool open = ImGui.TreeNodeEx(shortId, ImGuiTreeNodeFlags.SpanFullWidth);

                if (ImGui.BeginPopupContextItem($"ctx_{tx.TransactionId}"))
                {
                    string statusStr = tx.IsAborted ? "Aborted" : "OK";
                    string line = $"{tx.TransactionId} | {tx.SourceDsmState}->{tx.TargetDsmState} | {statusStr} | {tx.PayloadJson}";
                    if (ImGui.MenuItem("Copy line to clipboard"))
                        ImGui.SetClipboardText(line);
                    ImGui.EndPopup();
                }

                ImGui.TableNextColumn();
                ImGui.Text($"{tx.SourceDsmState} -> {tx.TargetDsmState}");

                ImGui.TableNextColumn();
                if (tx.IsAborted)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.4f, 0.4f, 1f));
                    ImGui.Text("Aborted");
                    ImGui.PopStyleColor();
                }
                else
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.4f, 1f, 0.4f, 1f));
                    ImGui.Text("OK");
                    ImGui.PopStyleColor();
                }

                ImGui.TableNextColumn();
                ImGui.Text(tx.NodeResponses.Count == 0 ? "-" : tx.NodeResponses.Values.Sum(d => d.Count).ToString());

                ImGui.TableNextColumn();
                ImGui.TextWrapped(tx.PayloadJson);
                if (!string.IsNullOrWhiteSpace(tx.PayloadJson) && ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted(OrchestratorSubsystem.FormatPrettyJson(tx.PayloadJson));
                    ImGui.EndTooltip();
                }

                if (open)
                {
                    foreach (var nodeEntry in tx.NodeResponses)
                    {
                        foreach (var opEntry in nodeEntry.Value)
                        {
                            ImGui.TableNextRow();
                            ImGui.TableNextColumn();
                            ImGui.TreeNodeEx($"-> Node {nodeEntry.Key} [{opEntry.Key}]",
                                ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.NoTreePushOnOpen |
                                ImGuiTreeNodeFlags.SpanFullWidth);
                            ImGui.TableNextColumn(); ImGui.Text("-");
                            ImGui.TableNextColumn(); ImGui.Text("-");
                            ImGui.TableNextColumn(); ImGui.Text("-");
                            ImGui.TableNextColumn();
                            ImGui.TextWrapped(opEntry.Value);
                        }
                    }
                    ImGui.TreePop();
                }
            }
            ImGui.EndTable();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Sections from OrchestratorScenarioPanel (adapted to use ClusterUiCache)
    // ─────────────────────────────────────────────────────────────────────────

    private void RenderStatusBanner()
    {
        var activeTx     = EffectiveActiveTx;
        var hasInFlight  = HasFlight;
        var currentState = EffectiveState;
        var currentExerciseId = EffectiveExerciseId;

        if (ImGui.BeginChild("##OrcStatusBanner", new Vector2(-1, 96), ImGuiChildFlags.Borders))
        {
            if (hasInFlight && activeTx != null)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.8f, 0.2f, 1f));
                ImGui.Text($"State: {activeTx.SourceDsmState} → {activeTx.TargetDsmState}");
                ImGui.PopStyleColor();
                ImGui.SameLine(); ImGui.Text("|"); ImGui.SameLine();
                ImGui.Text($"TX {activeTx.TransactionId.ToString()[..8]}... in flight");
            }
            else
            {
                ImGui.Text($"State: {currentState}");
                ImGui.SameLine(); ImGui.Text("|"); ImGui.SameLine();
                ImGui.Text(IsBootstrapped ? "idle" : "NOT BOOTSTRAPPED");
            }

            if (currentExerciseId != Guid.Empty)
                ImGui.Text($"Exercise Id: {currentExerciseId}");

            // ⭐⭐ CE-4087 — the load gate: a scenario load waits for a Brain and a MuscleGround node, then is refused. The operator
            //   reads WHICH role is missing here — a failed load is never silent.
            if (_master?.LoadNotice is { } loadNotice)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.55f, 0.2f, 1f));
                ImGui.TextWrapped($"Load: {loadNotice}");
                ImGui.PopStyleColor();
            }
        }
        ImGui.EndChild();
    }

    /// <summary>⭐ CE-4100 ① — the cluster's run settings, through <see cref="ClusterPanelRunControls"/> (the ONE sender): <i>Record live runs</i> and <i>Ask to keep recordings</i>; enabled whenever this host has a cluster view.</summary>
    private static readonly string[] ClusterLabels = { "Start Paused (Live/Preview)", "Record live runs", "Ask to keep recordings", "Start immediately", "Autosave" };

    private void RenderRunSettings(bool disableAll)
    {
        var controls = RunControls;
        bool enabled = !disableAll && controls is { RunSettingsEnabled: true };
        if (!enabled) ImGui.BeginDisabled();
        bool record = controls?.RecordLiveRuns ?? true;
        bool ask = controls?.AskToKeepRecordings ?? false;
        bool startNow = controls?.StartImmediately ?? false;
        if (FormGrid.Begin("orc.cluster", ClusterLabels))
        {
            FormGrid.Row("Record live runs");
            if (ImGui.Checkbox("##OrcRecordLive", ref record)) controls!.SetRecordLiveRuns(record);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Cluster-wide; applies from the next live load. Off: a live run writes no recording.");
            FormGrid.Row("Ask to keep recordings");
            if (ImGui.Checkbox("##OrcAskKeep", ref ask)) controls!.SetAskToKeepRecordings(ask);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("At ■ in a recorded live run, ask: Keep / Discard. Off: keep silently.");
            FormGrid.Row("Start immediately");
            if (ImGui.Checkbox("##OrcStartNow", ref startNow)) controls!.SetStartImmediately(startNow);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("a Live load starts running at once — no briefing pause");
            FormGrid.Row("Autosave");   // ⭐ CE-4099 phase 2 (AQ108 §4c.1) — beside Start immediately: the same cluster-wide setting shape, sent through the same intent
            int autosave = controls?.AutosaveMinutes ?? 0;
            ImGui.SetNextItemWidth(-1);
            if (ImGui.BeginCombo("##OrcAutosave", ClusterPanelRunControls.AutosaveLabel(autosave)))
            {
                foreach (int choice in ClusterPanelRunControls.AutosaveChoices)
                    if (ImGui.Selectable(ClusterPanelRunControls.AutosaveLabel(choice), choice == autosave)) controls!.SetAutosaveMinutes(choice);
                ImGui.EndCombo();
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("While you edit a scenario, keep an autosave this often (not a save — a real save deletes it). Off: none. Cluster-wide.");
            FormGrid.End();
        }
        if (!enabled) ImGui.EndDisabled();
    }

    private void RenderClusterControl(bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.cluster", "Cluster Control", "tab/settings", ImGuiTreeNodeFlags.DefaultOpen)) return;

        if (ImGui.BeginChild("##OrcClusterControl", AutoSize, ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
        {
            if (disableAll) ImGui.BeginDisabled();
            if (FormGrid.Begin("orc.cluster", ClusterLabels)) { FormGrid.Row("Start Paused (Live/Preview)"); ImGui.Checkbox("##OrcStartPaused", ref _startPaused); FormGrid.End(); }
            RenderRunSettings(disableAll);
            ImGui.Spacing();

            var reachable = EffectiveReachable;
            if (reachable.Count == 0)
            {
                ImGui.TextDisabled("No reachable transitions from current state.");
            }
            else
            {
                foreach (var target in reachable)
                {
                    string? timeMode = null;
                    if (_startPaused && (target == ClusterState.OperatingLive || target == ClusterState.OperatingPreview))
                        timeMode = "Deterministic";

                    if (ImGui.Button(target.ToString()))
                        SendRequest(new ClusterOpRequest
                        {
                            RequestId     = Guid.NewGuid(),
                            OperationType = ClusterOpType.TransitionState,
                            PayloadJson   = JsonSerializer.Serialize(
                                new TransitionPayloadDto(TargetState: target, ScenarioId: null, ExerciseId: Guid.NewGuid(), TimeMode: timeMode),
                                OrchestrationJsonOptions.Default),
                        });
                    ImGui.SameLine();
                }
                ImGui.NewLine();
            }

            if (disableAll) ImGui.EndDisabled();
        }
        ImGui.EndChild();
    }

    /// <summary>
    /// ⭐⭐⭐ <c>E4</c> — trigger a terrain-asset build, and show the outcome PER NODE.
    ///
    /// <para>⛔⛔ <b>Never one global OK</b> (§8.3 N5, §9.2 U3): the summary line says how many nodes
    /// answered and turns red if ANY failed, and each node is listed with its own status. An operator
    /// who sees a single green tick cannot tell which node is now missing terrain — and that node will
    /// render and path incorrectly while the cluster reports healthy.</para>
    ///
    /// <para>⚠ The build is deliberately NOT gated on cluster state. A rebuild is meaningful whenever
    /// the nodes are up; unlike a checkpoint it does not require <c>OperatingLive</c>.</para>
    /// </summary>
    private void RenderTerrainSection(bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.terrain", "Terrain", "section/terrain")) return;

        if (ImGui.BeginChild("##OrcTerrain", AutoSize, ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
        {
            if (disableAll) ImGui.BeginDisabled();

            if (ImGui.Button("Build Terrain Assets##OrcTerrainBuild"))
            {
                var requestId = Guid.NewGuid();
                _terrainBuild.Watch(requestId);
                SendRequest(new ClusterOpRequest
                {
                    RequestId     = requestId,
                    OperationType = ClusterOpType.BuildTerrainAsset,
                    // ⚠ No kinds ⇒ ALL kinds. An op that asked for nothing would never be published.
                    PayloadJson   = JsonSerializer.Serialize(
                        new TerrainAssetBuildPayloadDto(Kinds: null), OrchestrationJsonOptions.Default),
                });
            }

            if (disableAll) ImGui.EndDisabled();

            var outcomes = _terrainBuild.Outcomes;
            if (_terrainBuild.WatchedRequestId == Guid.Empty)
            {
                ImGui.TextDisabled("No build requested this session.");
            }
            else if (outcomes.Count == 0)
            {
                ImGui.TextDisabled("Build in flight — waiting for node acknowledgements...");
            }
            else
            {
                // ⛔ The SUMMARY never stands alone: it is a count plus a per-node list, so "green" can
                //    never hide a failed node.
                if (_terrainBuild.AnyFailed)
                    NodeEditor.Core.Widgets.RowMarks.ErrorLine($"{outcomes.Count} node(s) answered — AT LEAST ONE FAILED");
                else
                    ImGui.Text($"{outcomes.Count} node(s) answered — all OK so far");

                foreach (var o in outcomes)
                {
                    string line = $"  node {o.NodeId}: {o.Status} ({o.Phase})";
                    if (o.Failed)
                        NodeEditor.Core.Widgets.RowMarks.ErrorLine(line);
                    else
                        ImGui.Text(line);
                }
            }
        }
        ImGui.EndChild();
    }

    /// <summary>
    /// ⭐ CE-3021 — the explicit asset operations, any time (docs/DESIGN_Asset_Management.md §5, §7.3c, §10 D7): PUBLISH an
    /// author's tree to NAS, or REFRESH it from NAS. ⛔ Never automatic. ⚠ A refresh OVERWRITES files on the author's node
    /// (only where NAS is newer) — the button says so, and the orchestrator logs every file it replaces.
    /// </summary>
    private void RenderAssetsSection(bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.assets", "Assets", "section/assets")) return;

        if (_bus != null) _assetOp.Observe(_bus.ReadManaged<Fdp.Toolkit.Orchestration.ClusterOpCompletedEvent>());

        if (ImGui.BeginChild("##OrcAssets", AutoSize, ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
        {
            // ⭐ With the master here, offer only the nodes that AUTHOR something; remotely the roster has no tokens.
            var nodes = AuthoringNodes();
            if (nodes.Count == 0)
            {
                ImGui.TextDisabled("No authoring node is active.");
            }
            else
            {
                if (!nodes.Contains(_assetNodeId)) _assetNodeId = nodes[0];
                if (FormGrid.Begin("orc.asset"))
                {
                    FormGrid.Row("Node");
                    if (ImGui.BeginCombo("##OrcAssetNode", $"node {_assetNodeId}"))
                    {
                        foreach (var n in nodes)
                            if (ImGui.Selectable($"node {n}", n == _assetNodeId)) _assetNodeId = n;
                        ImGui.EndCombo();
                    }
                    FormGrid.Row("Kind");
                    ImGui.Combo("##OrcAssetKind", ref _assetKindIndex, AssetKinds, AssetKinds.Length);
                    FormGrid.End();
                }

                if (disableAll) ImGui.BeginDisabled();
                if (ImGui.Button("Publish to NAS##OrcAssetPublish")) SendAssetOp(refresh: false);
                ImGui.SameLine();
                if (ImGui.Button("Refresh from NAS (overwrites older local files)##OrcAssetRefresh")) SendAssetOp(refresh: true);
                if (disableAll) ImGui.EndDisabled();
            }

            if (_assetOp.WatchedRequestId == Guid.Empty)
                ImGui.TextDisabled("No asset operation requested this session.");
            else if (_assetOp.Status == null)
                ImGui.TextDisabled($"{_assetOp.Description} — waiting...");
            else if (_assetOp.Failed)
                NodeEditor.Core.Widgets.RowMarks.ErrorLine($"{_assetOp.Description} — {_assetOp.Status}");
            else
                ImGui.Text($"{_assetOp.Description} — {_assetOp.Status}");
        }
        ImGui.EndChild();
    }

    private List<int> AuthoringNodes()
    {
        var list = new List<int>();
        if (_master != null)
        {
            foreach (var (id, tokens) in _master.ActiveNodeCapabilitySnapshot())
                if (Fdp.Toolkit.Orchestration.Assets.AssetTokens.Parse(tokens).Authors.Count > 0) list.Add(id);
        }
        else
        {
            foreach (var id in _uiCache.ActiveNodes.Keys) list.Add(id);
        }
        list.Sort();
        return list;
    }

    private void SendAssetOp(bool refresh)
    {
        var kind = AssetKinds[Math.Clamp(_assetKindIndex, 0, AssetKinds.Length - 1)];
        var requestId = Guid.NewGuid();
        _assetOp.Watch(requestId, $"{(refresh ? "Refresh" : "Publish")} {kind} on node {_assetNodeId}");
        SendRequest(new ClusterOpRequest
        {
            RequestId     = requestId,
            OperationType = refresh ? ClusterOpType.RefreshAssets : ClusterOpType.PublishAssets,
            PayloadJson   = JsonSerializer.Serialize(new AssetOpPayloadDto(kind, _assetNodeId), OrchestrationJsonOptions.Default),
        });
    }

    private void RenderCheckpointSection(ClusterState currentState, bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.checkpoint", "Checkpoint", "section/checkpoint")) return;

        if (ImGui.BeginChild("##OrcCheckpoint", AutoSize, ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
        {
            // ⭐ CE-1439 — the run choice's checkpoint (the session's TakeCheckpoint + the toast) and ITS reason; ⛔ not a second "is it Live?" test of this panel's own
            var controls = RunControls;
            string? why = controls is null ? "no run controls on this host" : controls.CheckpointDisabledReason;
            bool checkpointDisabled = disableAll || why is not null;
            if (checkpointDisabled) ImGui.BeginDisabled();

            if (ImGui.Button("Take Checkpoint"))
                controls!.TakeCheckpoint();

            if (checkpointDisabled) ImGui.EndDisabled();

            if (why is not null)
            {
                ImGui.SameLine();
                ImGui.TextDisabled($"({why})");
            }
        }
        ImGui.EndChild();
    }

    private void RenderScenarioSection(bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.scenario", "Scenario", "tab/scenario")) return;

        if (ImGui.BeginChild("##OrcScenario", AutoSize, ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
        {
            if (disableAll) ImGui.BeginDisabled();

            if (_selectedLoadScenarioIdx >= _uiCache.AvailableScenarios.Length)
                _selectedLoadScenarioIdx = -1;

            // CE-278: the "Save Scenario" (op=2) control is retired — the .fdp-archive scenario save stub
            // is gone. Use "Export to NAS ▶" below to archive an exercise, or the JSON scenario save.

            // Load Scenario
            Fdp.Presentation.Forms.FilterableCombo.Draw("Select Scenario##OrcLoadId", ref _selectedLoadScenarioIdx,
                _uiCache.AvailableScenarios, ref _loadScenarioFilter);   // ⭐ CE-6669
            ImGui.SameLine();
            // ⭐ CE-1439 — Load into Edit = the run choice's guarded open (what File › Open Scenario ends in); Load into Live = the session's explicit live load
            bool noControls = RunControls is null;
            if (noControls) ImGui.BeginDisabled();
            if (ImGui.Button("Load into Edit##OrcLoadEdit") && _selectedLoadScenarioIdx >= 0)
                RunControls!.LoadIntoEdit(_uiCache.AvailableScenarios[_selectedLoadScenarioIdx]);
            ImGui.SameLine();
            if (ImGui.Button("Load into Live##OrcLoadLive") && _selectedLoadScenarioIdx >= 0)
                RunControls!.LoadIntoLive(_uiCache.AvailableScenarios[_selectedLoadScenarioIdx]);
            if (noControls) ImGui.EndDisabled();

            if (disableAll) ImGui.EndDisabled();
        }
        ImGui.EndChild();
    }

    /// <summary>⭐ CE-3561 ui half — why a run cannot be played: the master's own verdict (this panel sits beside it, so it knows every node's holdings), or null. The ONE rule: <see cref="Fdp.Toolkit.Orchestration.RecordingPlayability"/>.</summary>
    private string? UnplayableReason(Fdp.Toolkit.Orchestration.ExerciseInventoryItem item)
        => Fdp.Toolkit.Orchestration.RecordingPlayability.KnownPlayable(item.NasState, null) ? null : _master?.ReplayRefusalFor((Guid)item.ExerciseId);

    private void RenderReplaySection(bool disableAll)
    {
        if (!SectionHeader.Draw("OrcReplay", "AAR (After Action Review)", "mode/replay")) return;   // ⭐ AQ108 D17 — the user's word is AAR (the code keeps Replay)

        if (ImGui.BeginChild("##OrcReplay", AutoSize, ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
        {
            if (disableAll) ImGui.BeginDisabled();

            if (_selectedExerciseIdx >= _uiCache.AvailableExercises.Length) _selectedExerciseIdx = -1;

            // Load Replay
            var available = _uiCache.AvailableExercises;
            string preview = _selectedExerciseIdx >= 0 && _selectedExerciseIdx < available.Length
                ? FormatExerciseLabel(available[_selectedExerciseIdx])
                : "Select Exercise...";

            if (ImGui.BeginCombo("Select Exercise##OrcReplayId", preview))
            {
                for (int i = 0; i < available.Length; i++)
                {
                    bool isSelected = _selectedExerciseIdx == i;
                    string label = FormatExerciseLabel(available[i]);
                    // ⭐ CE-3561 ui half — MARK, don't hide: a run nothing can show (no node holds it, no NAS copy) is red, greyed and cannot be picked; the master's own reason is its tooltip
                    string? why = UnplayableReason(available[i]);
                    if (why is not null) { ImGui.PushStyleColor(ImGuiCol.Text, new System.Numerics.Vector4(0.90f, 0.33f, 0.33f, 1f)); ImGui.BeginDisabled(); label += "  (cannot be played)"; }
                    if (ImGui.Selectable(label, isSelected))
                        _selectedExerciseIdx = i;
                    if (why is not null)
                    {
                        ImGui.EndDisabled(); ImGui.PopStyleColor();
                        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(why);
                    }

                    if (isSelected) ImGui.SetItemDefaultFocus();
                }
                ImGui.EndCombo();
            }
            ImGui.SameLine();
            string? selectedWhy = _selectedExerciseIdx >= 0 ? UnplayableReason(available[_selectedExerciseIdx]) : null;   // ⭐ CE-3561 ui half
            if (RunControls is null || selectedWhy is not null) ImGui.BeginDisabled();
            if (ImGui.Button("Open AAR##OrcReplayBtn") && _selectedExerciseIdx >= 0)
                RunControls!.OpenAar(available[_selectedExerciseIdx].ExerciseId);   // ⭐ CE-1439 — the run choice's recording open (guard + unsaved check), what File › Open Recording ends in
            if (RunControls is null || selectedWhy is not null) ImGui.EndDisabled();
            if (selectedWhy is not null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(selectedWhy);

            // Seek slider — only when RunningReplay
            if (EffectiveState == ClusterState.OperatingReplay)
            {
                var axis = _uiCache.ReplayAxis;   // ⭐ CE-3330 E4 — R-3058: one axis for the whole session
                if (!_seekPending)
                    _seekSliderValue = ReplaySliderAxis.Value(_uiCache.ReplaySession, axis, _uiCache.MasterSimTime);

                ImGui.Spacing();
                ImGui.Text(axis == Fdp.Toolkit.Orchestration.ReplayAxis.Sim ? "Seek (sim s):" : "Seek (wall s):");
                ImGui.SameLine();
                ImGui.SetNextItemWidth(300f);
                if (ImGui.SliderFloat("##OrcSeek", ref _seekSliderValue, 0f,
                        ReplaySliderAxis.Max(_uiCache.ReplaySession, axis, _uiCache.ReplayDuration)))
                {
                    _seekPending       = true;
                    _seekDebounceTimer = 0.5f;
                }
            }

            if (disableAll) ImGui.EndDisabled();
        }
        ImGui.EndChild();
    }

    private void RenderEpisodesSection(bool disableAll)
    {
        if (!SectionHeader.Draw("hdr.episodes", "Episodes", "section/episodes")) return;

        if (ImGui.BeginChild("##OrcEpisodes", new Vector2(-1, 180), ImGuiChildFlags.Borders))
        {
            if (disableAll) ImGui.BeginDisabled();

            // Active episodes from ClusterMaster directly
            var activeEpisodes = EffectiveEpisodes;
            if (activeEpisodes.Count == 0)
            {
                ImGui.TextDisabled("No active episodes.");
            }
            else
            {
                foreach (var episodeId in activeEpisodes)
                {
                    string shortId = episodeId.ToString()[..8] + "...";
                    ImGui.Text(shortId);
                    ImGui.SameLine();
                    if (ImGui.Button($"Unload##OrcUnload{episodeId}"))
                        SendRequest(new ClusterOpRequest
                        {
                            RequestId     = Guid.NewGuid(),
                            OperationType = ClusterOpType.ManageEpisode,
                            PayloadJson   = JsonSerializer.Serialize(
                                new ManageEpisodePayloadDto(IsStart: false, EpisodeId: episodeId, ScenarioId: null),
                                OrchestrationJsonOptions.Default),
                        });
                }
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Text("Inject Episode:");

            if (_selectedEpisodeIdx >= _uiCache.AvailableScenarios.Length) _selectedEpisodeIdx = -1;

            if (FormGrid.Begin("orc.episode"))
            {
                FormGrid.Row("Episode Package");
                Fdp.Presentation.Forms.FilterableCombo.Draw("##OrcInjectScen", ref _selectedEpisodeIdx,
                    _uiCache.AvailableScenarios, ref _episodeFilter);   // ⭐ CE-6669
                FormGrid.End();
            }
            if (ImGui.Button("Inject Episode##OrcInjectBtn") && _selectedEpisodeIdx >= 0)
            {
                string scenId     = _uiCache.AvailableScenarios[_selectedEpisodeIdx];
                SendRequest(new ClusterOpRequest
                {
                    RequestId     = Guid.NewGuid(),
                    OperationType = ClusterOpType.ManageEpisode,
                    PayloadJson   = JsonSerializer.Serialize(
                        new ManageEpisodePayloadDto(IsStart: true, EpisodeId: Guid.NewGuid(), ScenarioId: scenId),
                        OrchestrationJsonOptions.Default),
                });
            }

            if (disableAll) ImGui.EndDisabled();
        }
        ImGui.EndChild();
    }

    private void RenderArchiveSection(bool disableAll)
    {
        if (!SectionHeader.Draw("OrcArchive", "Archive Management", "section/archive")) return;

        // Auto-clear archive op ID once the operation has completed (SysOpStatus terminal arrived).
        if (_activeArchiveOpId != Guid.Empty && !_uiCache.HasInFlightTransaction)
            _activeArchiveOpId = Guid.Empty;

        // — Unarchived Local Exercises —
        if (_selectedUnarchivedIdx >= _uiCache.UnarchivedLocalExercises.Length) _selectedUnarchivedIdx = -1;

        ImGui.Text("Unarchived Local:");
        var unarchived = _uiCache.UnarchivedLocalExercises;
        string unarchivedPreview = _selectedUnarchivedIdx >= 0 && _selectedUnarchivedIdx < unarchived.Length
            ? FormatExerciseLabel(unarchived[_selectedUnarchivedIdx])
            : "Select Exercise...";
        if (ImGui.BeginCombo("##UnarchivedCombo", unarchivedPreview))
        {
            for (int i = 0; i < unarchived.Length; i++)
            {
                bool isSelected = _selectedUnarchivedIdx == i;
                string label = FormatExerciseLabel(unarchived[i]);
                if (ImGui.Selectable(label, isSelected))
                    _selectedUnarchivedIdx = i;
                if (isSelected) ImGui.SetItemDefaultFocus();
            }
            ImGui.EndCombo();
        }

        if (disableAll || _selectedUnarchivedIdx < 0 || _activeArchiveOpId != Guid.Empty)
            ImGui.BeginDisabled();
        if (ImGui.Button("Export to NAS ▶##OrcExport")
            && _selectedUnarchivedIdx >= 0
            && _activeArchiveOpId == Guid.Empty)
        {
            var exerciseId = unarchived[_selectedUnarchivedIdx].ExerciseId;
            var requestId = Guid.NewGuid();
            _activeArchiveOpId = requestId;
            SendRequest(new ClusterOpRequest
            {
                RequestId     = requestId,
                OperationType = ClusterOpType.ExportArchive,
                PayloadJson   = JsonSerializer.Serialize(new ArchivePayloadDto(ExerciseId: exerciseId), OrchestrationJsonOptions.Default),
            });
        }
        if (disableAll || _selectedUnarchivedIdx < 0 || _activeArchiveOpId != Guid.Empty)
            ImGui.EndDisabled();

        ImGui.Separator();

        // — Archived NAS Exercises —
        if (_selectedArchiveIdx >= _uiCache.ArchivedExercises.Length) _selectedArchiveIdx = -1;

        ImGui.Text("Archived on NAS:");
        var archived = _uiCache.ArchivedExercises;
        string archivedPreview = _selectedArchiveIdx >= 0 && _selectedArchiveIdx < archived.Length
            ? FormatExerciseLabel(archived[_selectedArchiveIdx])
            : "Select Exercise...";
        if (ImGui.BeginCombo("##ArchivedCombo", archivedPreview))
        {
            for (int i = 0; i < archived.Length; i++)
            {
                bool isSelected = _selectedArchiveIdx == i;
                string label = FormatExerciseLabel(archived[i]);
                if (ImGui.Selectable(label, isSelected))
                    _selectedArchiveIdx = i;
                if (isSelected) ImGui.SetItemDefaultFocus();
            }
            ImGui.EndCombo();
        }

        if (disableAll || _selectedArchiveIdx < 0 || _activeArchiveOpId != Guid.Empty)
            ImGui.BeginDisabled();
        if (ImGui.Button("Import from NAS ◄##OrcImport")
            && _selectedArchiveIdx >= 0
            && _activeArchiveOpId == Guid.Empty)
        {
            var exerciseId = archived[_selectedArchiveIdx].ExerciseId;
            var requestId = Guid.NewGuid();
            _activeArchiveOpId = requestId;
            SendRequest(new ClusterOpRequest
            {
                RequestId     = requestId,
                OperationType = ClusterOpType.ImportArchive,
                PayloadJson   = JsonSerializer.Serialize(new ArchivePayloadDto(ExerciseId: exerciseId), OrchestrationJsonOptions.Default),
            });
        }
        if (disableAll || _selectedArchiveIdx < 0 || _activeArchiveOpId != Guid.Empty)
            ImGui.EndDisabled();

        // ⭐ CE-4330 ⑥ (Recording Storage §7.3, §8 ②) — the cluster's transfers: the SAME list as the status bar's popover (every job, Cancel / Resume on the
        // Author and Instructor seats), over the host's one StorageTransfers. The one-op progress block below stays only where no transfers are composed.
        if (Transfers?.Invoke() is { } transfers)
        {
            ImGui.Separator();
            if (!ReferenceEquals(_jobListFor, transfers)) { _jobList = new Hrot.UI.Common.Panels.StorageJobList(transfers); _jobListFor = transfers; }
            _jobList!.Draw();
            return;
        }

        // — Progress / Cancel —
        if (_activeArchiveOpId != Guid.Empty)
        {
            ImGui.Separator();
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.8f, 0f, 1f));
            ImGui.Text("Archive operation in progress...");
            ImGui.PopStyleColor();
            ImGui.ProgressBar(-1f * (float)ImGui.GetTime(), new Vector2(-1, 0), "");
            if (ImGui.Button("CANCEL OPERATION##OrcCancelArchive"))
            {
                SendRequest(new ClusterOpRequest
                {
                    RequestId     = Guid.NewGuid(),
                    OperationType = ClusterOpType.CancelOperation,
                    PayloadJson   = _activeArchiveOpId.ToString(),
                });
                _activeArchiveOpId = Guid.Empty;
            }
        }
    }

    private static string FormatExerciseLabel(Fdp.Toolkit.Orchestration.ExerciseInventoryItem item)
        => $"{item.StartTimeUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss} | {item.Duration:hh\\:mm\\:ss} | {item.ExerciseId} | {item.ScenarioId}";
}

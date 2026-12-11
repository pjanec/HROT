using System;
using System.IO;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.ModuleHost.Time;
using Hrot.Orchestrator;
using Xunit;

namespace Hrot.Orchestrator.Tests;

/// <summary>
/// ⭐ The forwarding rails of <see cref="OrchestratorCore"/> — the ONE place both hosts (the orchestrator, the editor) build the master and its process
/// managers. A dependency the core HOLDS must be PASSED (CLAUDE.md "THE SILENT-DEFAULT PATTERN"), asserted on the constructed object.
/// </summary>
public sealed class OrchestratorCoreWiringTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "hrot_core_wiring_" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); }

    /// <summary>
    /// ⭐ CE-3561 (ui's ask, `2026-12-09`) — the inventory stamps each exercise's holder count from the MASTER's <see cref="ClusterMaster.HoldersOf"/>, so every
    /// station judges a recording as the master's refusal does. 🔴 Red-proof: the core not wiring it ⇒ null ⇒ every station sees "not known" and judges nothing.
    /// </summary>
    [Fact]
    public void CE3561_TheInventoryReadsTheMastersHolderCount()
    {
        using var core = new OrchestratorCore(new OrchestratorCoreOptions
        {
            Bus = new FdpEventBus(),
            Config = new ClusterConfiguration { NasBasePath = _root, MandatoryRoles = NodeRole.None, Mandatory = Array.Empty<string>() },
            TimeCommands = new NoCommands(),
            TimeReads = new StillClock(),
            StagingNodeId = (NodeId)300,
            FileDialogService = new NoDialogs(),
        });
        Assert.NotNull(core.InventoryHoldersOf);
        Assert.Equal(-1, core.InventoryHoldersOf!(Guid.NewGuid()));   // the master's answer (nothing reported yet), not a stand-in
    }

    /// <summary>
    /// ⭐ CE-3565 — the master's accept of a dry run's exit reaches the clock's put-back: the core wires <see cref="ClusterMaster.DryRunExitAccepted"/> to its
    /// <c>PreviewClockProcessManager</c>. 🔴 Red-proof: the core not wiring it ⇒ null ⇒ a preview Stop never puts the clock back (the user's report).
    /// </summary>
    [Fact]
    public void CE3565_TheMastersDryRunExitReachesTheClocksPutBack()
    {
        using var core = new OrchestratorCore(new OrchestratorCoreOptions
        {
            Bus = new FdpEventBus(),
            Config = new ClusterConfiguration { NasBasePath = _root, MandatoryRoles = NodeRole.None, Mandatory = Array.Empty<string>() },
            TimeCommands = new NoCommands(),
            TimeReads = new StillClock(),
            StagingNodeId = (NodeId)300,
            FileDialogService = new NoDialogs(),
        });
        Assert.NotNull(core.Master.DryRunExitAccepted);
    }

    private sealed class StillClock : ITimeController
    {
        public GlobalTime Update() => default;
        public void SetTimeScale(float scale) { }
        public float GetTimeScale() => 1f;
        public TimeMode GetMode() => TimeMode.Continuous;
        public GlobalTime GetCurrentState() => default;
        public void SeedState(GlobalTime state) { }
        public void Dispose() { }
    }

    private sealed class NoCommands : Fdp.Toolkit.Time.ITimeCommands
    {
        public void Pause() { }
        public void Resume() { }
        public void StepOneTick() { }
        public void StepBy(float seconds) { }
        public void SetTimeScale(float scale) { }
        public void SnapTo(GlobalTime position) { }
    }

    private sealed class NoDialogs : Fdp.Presentation.Abstractions.IFileDialogService
    {
        public Task<string?> ShowSaveAsDialogAsync(string callSiteId, string defaultFileName, string extensionFilter) => Task.FromResult<string?>(null);
        public Task<string?> ShowOpenFileDialogAsync(string callSiteId, string extensionFilter) => Task.FromResult<string?>(null);
        public Task<string[]?> ShowOpenMultipleFilesDialogAsync(string callSiteId, string extensionFilter) => Task.FromResult<string[]?>(null);
    }
}

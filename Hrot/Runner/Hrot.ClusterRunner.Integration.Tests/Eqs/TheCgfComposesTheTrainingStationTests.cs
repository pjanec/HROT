using System.Linq;
using System.Threading;
using Fdp.Core;
using Fdp.Presentation.Icons;
using Fdp.Presentation.WindowManager;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Runner;
using Hrot.CGF;
using Hrot.Common;
using Hrot.Common.Infrastructure;
using Hrot.Map.Common;
using Hrot.Network.NED.Factory;
using Xunit;

namespace Hrot.ClusterRunner.Integration.Tests.Eqs;

/// <summary>
/// ⭐ CE-4815 C-2b (§19a.6 CF-2 / RV-1 / RV-2 / RV-3 / RV-5) — the CGF brain node composes the SAME trainee station the editor does, asserted on the CONSTRUCTED windowed host (the silent-default rule): ONE non-UI
/// <c>TrainingStationCore</c> and a <c>TrainingStationBundle</c> over it; its <c>RulesBundle</c> was handed the station flow; its deploy-server pack is the JOINED one (DDS + the node's hub); and <c>Self-training…</c> is greyed
/// with the reason until THIS node is the elected deploy server.
/// 🔴 Red-proofs: <c>StationFlow:</c> dropped from CGF's <c>RulesHostServices</c> ⇒ <c>PassesStationFlow</c> false; <c>RegisterWindows</c> not composing the bundle ⇒ <c>TrainingStationBundleForTest</c> null.
/// </summary>
[Collection("EqsIntegrationTests")]
public sealed class TheCgfComposesTheTrainingStationTests
{
    private const int DomainBase = 120;
    private static int _domain;

    private static CgfSubsystem NewCgf()
        => new(new NedNetworkFactory(participant: null, entityMap: new NetworkEntityMap(), geoTransform: HrotEnvironment.CreateGeoTransform(52.52, 13.405, 0.0), eventBus: new FdpEventBus(), localNodeId: 0, role: NodeRole.Brain));

    [Fact(Timeout = 90_000)]
    public void CgfComposesTheStationCoreAndItsScreens_AndPassesTheStationFlowToTheRulesBundle()
    {
        var cgf = NewCgf();
        try
        {
            cgf.Initialize(new SubsystemConfig { DomainId = DomainBase + Interlocked.Increment(ref _domain), Headless = false });
            cgf.RegisterWindows(new WindowManager(new IconAtlas(System.IntPtr.Zero, 512, 512)));
            var bundle = cgf.TrainingStationBundleForTest;
            Assert.NotNull(bundle);
            Assert.Same(cgf.TrainingCore, bundle!.Core);                         // the screens read the node's ONE core …
            Assert.NotNull(bundle.Screens);                                       // … and registered their section
            Assert.True(cgf.RulesBundleForTest!.PassesStationFlow);               // RV-3: the host HAS a station and passes it
            Assert.Same(cgf.TrainingCore, ((Hrot.Training.Station.IProvidesTrainingStation)cgf).TrainingStation);   // CF-3: the runner finds the same host
            // the pack is the joined one: its wire is DDS + the hub (RV-5), whatever the host does with it
            var pack = cgf.CapabilitiesForTest.OfType<Hrot.Gameplay.GameplayServerPack>().Single();
            Assert.IsType<Hrot.Gameplay.JoinedGameplayWire>(pack.WireEnd);
            Assert.Same(cgf.TrainingCore!.Seats.GetType(), typeof(Hrot.Training.Station.TrainingSeats));
        }
        finally { cgf.Shutdown(); }
    }

    /// <summary>⭐ CE-6510 (§47 SE-1) — the CGF node's CONSTRUCTED flow environment carries its master's episode op (a self episode step is refused without it). 🔴 Red-proof: <c>ManageEpisode:</c> dropped from <c>BuildTrainingCore</c> ⇒ false.</summary>
    [Fact(Timeout = 90_000)]
    public void CgfPassesItsMastersEpisodeOpToTheFlow()
    {
        var cgf = NewCgf();
        try
        {
            cgf.Initialize(new SubsystemConfig { DomainId = DomainBase + Interlocked.Increment(ref _domain), Headless = true });
            Assert.True(cgf.TrainingCore!.PassesManageEpisode);
            Assert.True(cgf.TrainingCore!.PassesInputKind);   // ⭐ CE-2514 (DT4-5 / DT4-6) — the node's station input AND its pad fact (PadConnected) reach the flow too
        }
        finally { cgf.Shutdown(); }
    }

    [Fact(Timeout = 90_000)]
    public void SelfTraining_IsGreyedWithItsReason_UntilThisNodeIsTheElectedDeployServer()
    {
        var cgf = NewCgf();
        try
        {
            cgf.Initialize(new SubsystemConfig { DomainId = DomainBase + Interlocked.Increment(ref _domain), Headless = true });
            Assert.False(cgf.IsElectedDeployServer);   // (headless: the frame runs without a UI context; the greyed state is the same logic)                              // no election has run yet
            Assert.Equal(CgfSubsystem.NotElectedReason, cgf.SelfTrainingDisabledReason());
            Assert.Equal("this brain node is not the cluster's deploy server", CgfSubsystem.NotElectedReason);
            for (int i = 0; i < 6 && !cgf.IsElectedDeployServer; i++) cgf.Update(0.016f);   // the processor's first election (no cluster cache ⇒ this node serves)
            Assert.True(cgf.IsElectedDeployServer);
            Assert.NotEqual(CgfSubsystem.NotElectedReason, cgf.SelfTrainingDisabledReason());   // elected: the core's own answer (host / desk), never the election's
        }
        finally { cgf.Shutdown(); }
    }
}

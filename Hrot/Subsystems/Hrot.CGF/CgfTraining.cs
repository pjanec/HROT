using System;
using Fdp.Toolkit.Behavior;
using Hrot.Gameplay;
using Hrot.Training;
using Hrot.Training.Hosting;
using Hrot.Training.Http;

namespace Hrot.CGF;

/// <summary>
/// ⭐ CE-4761 part 2 (DESIGN_Training_Data_And_Rules §41 CL-1 / CL-3) — the CGF node's training: ONE <see cref="TrainingHost"/> over the NAS (pure construction: the store is touched on the first call), the
/// <see cref="TrainingGate"/> the elected deploy server checks a trainee request against (as the editor's does), and — only when <c>HROT_TRAINING_HTTP_PORT</c> names a port — the ONE training HTTP host
/// + web app (<see cref="TrainingHttpComposition"/>, the editor's too). <c>CgfNodeBootstrapper</c> calls <see cref="Compose"/>; a rail calls it too (the node itself cannot stand up headless).
/// </summary>
public sealed class CgfTraining : IDisposable
{
    public TrainingHost Host { get; }
    public TrainingGate Gate { get; }
    /// <summary>Null unless the port is set.</summary>
    public TrainingHttpEndpoint? Http { get; }

    private CgfTraining(TrainingHost host, TrainingGate gate, TrainingHttpEndpoint? http) { Host = host; Gate = gate; Http = http; }

    /// <param name="nodeName">This node's name (a station node maps to a stations.json id by the files: its node name, a cabin position's seat) — read per request, it is set after the boot starts.</param>
    /// <param name="registry">The node's behaviour registry (a device's params are checked strictly against its behaviour) — read per request, it is built later.</param>
    public static CgfTraining Compose(string nasRoot, int nodeId, Func<string?> nodeName, Func<BehaviorRegistry?> registry, string? httpPortEnv, string? webRootEnv, string? repoRoot)
    {
        var host = TrainingHost.ForNas(nasRoot, new TrainingServiceOptions { HostRole = "cgf" }, stations: TrainingEquipment.Read(System.IO.Path.Combine(nasRoot, "training")));   // ⭐ CE-4730 — the installer's stations / replicas, the ONE reader. ⭐ §23 RS-3: no `sightings` — a CGF node has no replica input source (a station's hardware is heard where the station runs), so a non-virtual replica is refused there with that reason
        var gate = new TrainingGate(() => host.Service,
            id => (host.Equipment as FileStationCatalog)?.Files.StationIdOf(id, node => node == nodeId ? nodeName() : null))
        {
            ValidateParams = (behavior, json) => registry() is { } r ? BehaviorParamsValidation.Validate(r, behavior, json) : new[] { "the behaviour registry is not ready" },   // ⭐ CE-4735 (TST-15)
            CloseEvaluation = Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor,                                                                              // ⭐ CE-4733
        };
        return new CgfTraining(host, gate, TrainingHttpComposition.Start(() => host, httpPortEnv, webRootEnv, repoRoot));
    }

    /// <summary>The gameplay deploy server (§7c) with this node's training gate — the pack the Brain composes.</summary>
    public GameplayServerPack ServerPack(Func<Hrot.Common.Infrastructure.HrotNodeContext, DeployServerElection?>? election, Func<Hrot.Common.EntityCreation.EntityCreation?>? creation)
        => new(election, creation, training: Gate);

    public void Dispose() => Http?.Dispose();
}

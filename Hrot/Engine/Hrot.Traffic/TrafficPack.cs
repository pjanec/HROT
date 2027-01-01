using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Hrot.Common.Infrastructure;
using Hrot.Map.Common.Services;

namespace Hrot.Traffic;

/// <summary>
/// ⭐ AQ93 EM-1 (R-4045), §12 N1/N6/N8 (R-4054, R-4056) — SUMO traffic as ONE node capability, in two shapes:
/// <list type="bullet">
///   <item><see cref="Serving"/> — the node RUNS SUMO for the traffic settings it is granted (the dedicated <c>--mode traffic</c> node, and
///   the networkless editor, which is its own traffic node), tees its cars to DDS when it has a participant, AND mirrors every wire.</item>
///   <item><see cref="Mirroring"/> — every other map or sim host (SimHost, CGF, IG, Player): mirrors every traffic node's wire, so its
///   sensors, rounds and maps see the cars.</item>
/// </list>
/// Both make the NODE's terrain residency load the SUMO net (the net rides the terrain, R-4021) and are idle without a net.
/// </summary>
public sealed class TrafficPack : INodeCapability, IDisposable
{
    private readonly bool _serves;

    /// <summary>The key the SUMO-net loader registers under in the node's <c>HrotNodeContext.TerrainContent</c>.</summary>
    public const string NetLoaderKey = "sumo-net";

    private TrafficPack(bool serves) => _serves = serves;

    /// <summary>A node that runs SUMO (role <c>Traffic</c>).</summary>
    public static TrafficPack Serving() => new(serves: true);

    /// <summary>A node that only mirrors other nodes' SUMO.</summary>
    public static TrafficPack Mirroring() => new(serves: false);

    public bool Serves => _serves;

    public string Key => _serves ? CapabilityKeys.Traffic : CapabilityKeys.TrafficMirror;

    public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();

    /// <summary>The thread hand-off (null on a mirroring node, and before <see cref="Register"/>).</summary>
    public TrafficRuntime? Runtime { get; private set; }

    /// <summary>The main-thread mirror (null before <see cref="Register"/>): cars, replicas, senders.</summary>
    public TrafficMirrorSystem? Mirror { get; private set; }

    /// <summary>
    /// ⭐ The ONE hook every host calls (editor, SimHost, CGF, IG — measured: CGF and IG never call <c>Register</c>, and IG resolves its
    /// plan before it has a context): the mirror joins the INPUT phase, and a serving node's stepping module is registered on the
    /// node's kernel from the same context.
    /// </summary>
    public void PopulateSystems(HrotNodeContext context, List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> input,
                                List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> simulation,
                                List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> postSimulation)
    {
        // ⚠ A null context is the SHAPE probe several host rails make (every other capability ignores it): the pack composes from the
        //   node's kernel, participant and allocator, so it contributes nothing there. Every production host passes its context.
        if (context is null) return;
        if (Mirror is not null) throw new InvalidOperationException("TrafficPack is composed once per node.");
        // ⭐ N6 / R-4021, CE-4013 — THIS node's residency loads the terrain's SUMO net from its next terrain on (whenever the host built it).
        context.TerrainContent.Add(NetLoaderKey, () => new SumoNetTerrainLoader());
        context.World.RegisterComponent<ReplicationRoute>();
        context.World.RegisterComponent<TrafficCar>();
        // ⭐ CE-4024 — the vicinity anchors (TrafficReplicas), our bodies for SUMO (TrafficBodyFeedSystem) and every replica key on
        //   PhysicsCollider. 📌 Measured 2026-10-17 on the five-process cluster: the dedicated traffic node registered no such type, so
        //   the combat translator gave our units no collider there — no anchor, no replica, and SUMO saw none of our bodies.
        if (!context.World.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
            context.World.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
        // ⭐ CE-4024 — and a VEHICLE is told apart (Locomotions.Of: people carry Locomotion, vehicles only VehicleParams) and sized by
        //   VehicleParams. 📌 Measured on the cluster: the traffic node registered neither, so our trucks resolved to Unknown and SUMO
        //   never saw one (the riflemen, carrying Locomotion, it did).
        if (!context.World.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>())
            context.World.RegisterComponent<CarKinem.Core.VehicleParams>();
        // ⭐ CE-4024 (K7) — the hits the panic system reads, which the traffic node's hit ingress publishes. 📌 Measured 2026-10-18: CGF and
        //   SimHost register it in their combat registries, the traffic node did not, and the first hit CRASHED it ("event type 5006 not
        //   registered") — taking SUMO, and every car on every node, with it.
        if (!context.World.Bus.IsRegistered<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>())
            context.World.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
        if (_serves)
        {
            int local = 0;
            var ids = context.IdAllocator;
            Runtime = new TrafficRuntime(new TrafficServeOptions(
                NextNetworkId: ids is not null ? ids.AllocateId : () => Interlocked.Decrement(ref local),
                Participant: context.Participant,
                Source: (uint)context.NodeId.Value));
            context.Kernel.RegisterModule(new TrafficSteppingModule(Runtime));
        }
        Mirror = new TrafficMirrorSystem(Runtime, context.Participant, context.EntityMap, context.NodeId);
        input.Add(Mirror);
        if (Runtime is not null)
        {
            input.Add(new TrafficBodyFeedSystem(Runtime));   // ⭐ AQ93 §13 — our bodies into SUMO (E4)
            // ⭐ AQ93 §14 G2 — the intents this node reads (NED ingress on the traffic node, local in the editor)
            if (!context.World.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>())
                context.World.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
            if (!context.World.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationApplied>())
                context.World.RegisterComponent<Fdp.Toolkit.Navigation.NavigationApplied>();   // ⭐ R-3039 S1
            input.Add(new TrafficHandoverSystem(Runtime));
            var mirror = Mirror;
            input.Add(new TrafficPanicSystem(Runtime, () => mirror.Replicas, context.EntityMap));   // ⭐ AQ93 §15 K4/K5 — after the mirror: its replicas are current
            input.Add(new TrafficSwitchSystem(Runtime));   // ⭐ CE-13445 Q1–Q3 — the two switches (ours ⇄ a plain SUMO car, one id)
        }
        if (!context.World.IsComponentTypeRegistered<Fdp.Toolkit.Traffic.TripLeg>())
            context.World.RegisterComponent<Fdp.Toolkit.Traffic.TripLeg>();   // ⭐ CE-13445 Q1 — the switch asked (on a car) and its record (traffic-local)
        if (!context.World.IsComponentTypeRegistered<TrafficShadowFollow>())
            context.World.RegisterComponent<TrafficShadowFollow>();   // ⭐ R-3039 S1 — the follow's memory, on the body
        if (!context.World.IsComponentTypeRegistered<Hrot.Map.Common.Components.LaneClosure>())
            context.World.RegisterComponent<Hrot.Map.Common.Components.LaneClosure>();   // ⭐ CE-13364 — the lane the police closed
        if (!context.World.IsComponentTypeRegistered<Hrot.Map.Common.Components.CordonState>())
            context.World.RegisterComponent<Hrot.Map.Common.Components.CordonState>();   // ⭐ CE-13320 — the cordon the closure source reads
        // ⭐⭐ CE-13320 (PD-5, §22.2) — NO TRAFFIC INSIDE A POLICE CORDON: the cordon source joins the writer's list. ⛔ Never a second
        //   closure writer (CE-13298): BridgeClosureSystem stays the one that publishes the set, and the cordon only ADDS its edges.
        simulation.Add(new CordonRefreshSystem(_cordons));   // ⭐ CE-13320 — BEFORE the writer: its Version must be this frame's when the writer compares it
        simulation.Add(new BridgeClosureSystem(Runtime, () => TrajectoryPool, new IRoadClosureSource[] { _cordons }));   // ⭐ T-7b (CE-4423) — a fallen bridge stops being road: the vehicles' net, SUMO's, and the vehicles on their way
        simulation.Add(new TrafficShadowFollowSystem(Runtime));   // ⭐ AQ93 §14 — a handed-over body follows its SUMO shadow where it is moved
    }

    /// <summary>⭐ <c>CE-13320</c> — the police cordons' road closure, asked by <see cref="BridgeClosureSystem"/> each frame.</summary>
    private readonly CordonClosureSource _cordons = new();

    /// <summary>⭐ T-7b (CE-4423) — the node's trajectory pool, set by the role table where the node has vehicles (<c>RoleCapabilityTable.Plan</c>); the <see cref="BridgeClosureSystem"/> reads a vehicle's baked route from it. Null = no vehicle here to re-plan.</summary>
    public CarKinem.Trajectory.TrajectoryPoolManager? TrajectoryPool { get; set; }

    public void Dispose() => Runtime?.Dispose();
}

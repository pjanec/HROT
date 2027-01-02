using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;

namespace Hrot.Traffic;

/// <summary>
/// ⭐ AQ93 §14 G4/G5 (R-4023) — on the node that MOVES a body (it owns its <c>SimTransform</c>, as <c>CarKinematicsSystem</c> asks),
/// a body in <see cref="KinematicsMode.Traffic"/> follows its SUMO shadow car <c>hrot:&lt;networkId&gt;</c> — the pose every node
/// already resolves into the <see cref="TrafficFrame"/>. Ownership never moves; NED publishes the pose as usual.
/// </summary>
/// <remarks>
/// <para>⭐ The result goes through the executor that already owns it (<c>NavigationExecutionSystem</c>), never written here:
/// no shadow yet ⇒ <c>NavState.IsBlocked</c> (a deliberate hold — it does not count as stuck); the shadow gone near the destination
/// ⇒ <c>NavState.HasArrived</c> (⇒ <c>Arrived</c>); gone anywhere else (the traffic node died, SUMO rerouted it away) ⇒ mode
/// <c>None</c>, and the executor's normal blocked / replan path takes over.</para>
/// </remarks>
[UpdateInPhase(SystemPhase.Simulation)]
[TickMode(TickPolicy.WhenTimeAdvances)]
public sealed class TrafficShadowFollowSystem : IEcsModuleSystem
{
    /// <summary>A SUMO shadow car's name: the handed-over body's network id.</summary>
    public const string ShadowPrefix = "hrot:";

    /// <summary>How near the destination the shadow must vanish for an arrival. 📐 SUMO ends it at the destination's lane offset
    /// (H13) but up to one step SHORT of it (≤ 7 m at 14 m/s, Dt 0.5), and the mirror resolves one step behind the clock (another
    /// ≤ 7 m): a shadow that arrived is last seen ~14 m short (measured 2026-10-17, demo-city). 25 m keeps the margin.</summary>
    public const float ArrivalSlackMetres = Fdp.Toolkit.Navigation.NavigationConstants.TrafficArrivalSlackMetres;

    /// <summary>⭐ CE-9020 ③ — how long a body waits for a shadow SUMO will not spawn (sim seconds; the traffic node retries a refusal every
    /// <c>TrafficSession.RetrySeconds</c> = 2 s). Then the traffic leg ends where it stands, and the move's executor drives the move itself.
    /// ⛔ Before: a refused hand-over held for ever (CE-9020, measured on <c>cv-mode-1-to-2</c>).</summary>
    public const double RefusedHoldSeconds = 8.0;

    /// <summary>⭐ CE-2633 — a PRIORITY drive (beacon and siren) whose shadow makes no headway this long (sim seconds) is in a queue SUMO will never clear
    /// for it (it cannot pass a lane obstacle: 📐 ir-dispatch, both vehicles stood for ever behind cars abandoned at the burst): the traffic leg ends
    /// where it stands and the move's executor drives on by our own planner. ⛔ Never a civilian's (it waits), never a column's lead (it waits for its
    /// column).</summary>
    public const double PriorityStallSeconds = 10.0;

    /// <summary>⭐ CE-2633 — what counts as headway (m): a creep of less than this does not restart the stall window.</summary>
    public const float StallProgressMetres = 3f;

    /// <summary>⭐ <c>CE-16048</c> — a shadow that vanishes this soon after this intent first saw it was the OLD intent's, still in the frame (the two share a name) until SUMO takes it back and spawns the new one: the
    /// body waits for that one, its drive has not failed. 📐 <c>lc-showcase-square</c>: an ambulance ordered anew while SUMO drove it lost its shadow 0.5 s later, failed, asked again 2 s later and lost it again:
    /// 17 times, standing still for 4 s and jumping 50 m each time; a police car drove through it.</summary>
    public const double SwapSeconds = 2.0;

    [Fdp.Core.WorldDerived("scratch cleared and refilled each Execute from TrafficFrame")]
    private readonly Dictionary<string, TrafficCarPose> _shadows = new(StringComparer.Ordinal);

    private readonly TrafficRuntime? _runtime;

    /// <param name="runtime">Where this node runs SUMO, else null: its closed edges are the ones the hand-over's road point skipped (CE-13298).</param>
    public TrafficShadowFollowSystem(TrafficRuntime? runtime = null) => _runtime = runtime;

    public static string ShadowIdOf(int networkId) => ShadowPrefix + networkId.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public void Execute(ISimulationView view, float deltaTime)
    {
        if (view is not EntityRepository world || !world.IsComponentTypeRegistered<NavState>()) return;
        if (!world.IsComponentTypeRegistered<NetworkIdentity>()) return;
        // ⭐ R-3039 S1 — the follow's memory is a component on the body (TrafficPack registers it). ⛔ Never a silent fallback to "never seen".
        if (!world.IsComponentTypeRegistered<TrafficShadowFollow>())
            throw new InvalidOperationException("TrafficShadowFollowSystem needs TrafficShadowFollow registered (TrafficPack registers it).");
        double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;
        var terrain = world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;   // ⭐ CE-13445 G2

        _shadows.Clear();
        if (TrafficFrame.Of(world) is { } frame)
            foreach (var car in frame.Cars)
                if (car.Id is { } id && id.StartsWith(ShadowPrefix, StringComparison.Ordinal)) _shadows[id] = car;

        bool intents = world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>();
        bool trips = world.IsComponentTypeRegistered<Fdp.Toolkit.Traffic.TripLeg>();
        foreach (var e in world.Query().With<NavState>().With<SimTransform>().WithOwned<SimTransform>().With<NetworkIdentity>().Build())
        {
            var nav = world.GetComponent<NavState>(e);
            if (nav.Mode != KinematicsMode.Traffic) continue;
            if (trips && world.HasComponent<Fdp.Toolkit.Traffic.TripLeg>(e) && world.GetComponentRO<Fdp.Toolkit.Traffic.TripLeg>(e).Leg == Fdp.Toolkit.Traffic.TripLegKind.Switch) continue;   // ⭐ CE-13445 Q1 — switched to a PLAIN SUMO car: no shadow to follow, TrafficSwitchSystem ends it
            int id = world.GetComponentRO<NetworkIdentity>(e).Value;
            uint intentId = intents && world.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e)
                ? world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(e).IntentId : 0u;
            bool had = world.HasComponent<TrafficShadowFollow>(e);
            var f = had ? world.GetComponentRO<TrafficShadowFollow>(e) : default;
            // ⭐ CE-9019 — a follow of ANOTHER intent: the shadow is being replaced (taken back, the new one spawns a step later) — start over
            if (had && f.IntentId != intentId) { f = default; had = false; }

            bool stalled = false;
            if (_shadows.TryGetValue(ShadowIdOf(id), out var shadow))
            {
                Follow(world, e, shadow, f, now);
                var seen = new TrafficShadowFollow { Seen = 1, LastX = shadow.X, LastY = shadow.Y, At = now, IntentId = intentId, StillX = f.StillX, StillY = f.StillY, StillSince = f.StillSince, SeenSince = f.Seen == 0 ? now : f.SeenSince };
                if (f.Seen == 0 || Vector2.Distance(new Vector2(shadow.X, shadow.Y), new Vector2(f.StillX, f.StillY)) >= StallProgressMetres)
                { seen.StillX = shadow.X; seen.StillY = shadow.Y; seen.StillSince = now; }
                world.AddComponent(e, seen);
                if (nav.IsBlocked != 0) { nav.IsBlocked = 0; world.SetComponent(e, nav); }
                stalled = now - seen.StillSince >= PriorityStallSeconds && MayLeaveTheQueue(world, e);
                if (!stalled) continue;
            }
            var at = world.GetComponentRO<SimTransform>(e).Position;
            var here = new Vector2(at.X, at.Y);
            var entrance = Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.Of(terrain, nav.FinalDestination);   // ⭐ CE-13445 G2 — the SAME end the hand-over sent SUMO to
            var dest = new Vector2(entrance.X, entrance.Y);
            bool arrived;
            if (stalled)
            {
                // ⭐ CE-2633 — stuck in SUMO's queue with right of way: the traffic leg ends here; TrafficHandoverSystem takes the shadow back on the new intent.
                arrived = true;
                Fdp.Core.Logging.FdpLog<TrafficShadowFollowSystem>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"[Traffic] priority vehicle {id} stood {PriorityStallSeconds:0} s at ({here.X:0.0}, {here.Y:0.0}): it leaves the queue and drives on by itself"));
            }
            else if (f.Seen == 0)
            {
                // Waiting for SUMO to spawn the shadow: a deliberate hold, not "stuck" — the hold's start kept on the follow (At).
                bool holding = had && !Fdp.Toolkit.Behavior.BoardingDoors.SomeoneInTheDoor(world, e);   // ⭐ CE-13470 — not handed over while a man is in its door (TrafficHandoverSystem): the wait starts when he is in
                if (!holding) world.AddComponent(e, new TrafficShadowFollow { Seen = 0, At = now, IntentId = intentId });
                if (!holding || now - f.At < RefusedHoldSeconds)
                {
                    // ⭐ CE-13461 — it stands while it waits, and says so: 📐 lc-showcase-armed-response, a police car stood 8 s with the 6 m/s it had, and the ambulance swerved 4 m for it
                    if (nav.IsBlocked == 0) { nav.IsBlocked = 1; world.SetComponent(e, nav); ResetMotion(world, e); }
                    continue;
                }
                // ⭐ CE-9020 ③ — SUMO would not take it: the traffic leg ends here, and the executor drives on (MoveToExecutor).
                arrived = true;
            }
            else
            {
                // The shadow is gone: arrived near the destination — ⭐ CE-9020 ② or near the road point SUMO was sent for a destination
                //   off its net (the same TrafficRoadPoint the hand-over used; the executor drives the rest) — or lost.
                float reach = MathF.Max(nav.ArrivalRadius, ArrivalSlackMetres);
                arrived = Vector2.Distance(here, dest) <= reach;
                //   ⭐ judged by distance, not by the chosen lane: within (how far the destination is off the net + the direction margin + the
                //   slack) of it — the hand-over may have picked a lane up to DirectionMarginMetres farther than the nearest (TrafficRoadPoint.Near).
                if (!arrived && TrafficNetCache.Of(world) is { } net)
                {
                    var closed = _runtime?.ClosedEdges;   // ⭐ CE-13298 — the hand-over skipped these lanes (known only where this node runs SUMO)
                    if (TrafficRoadPoint.Near(net.Model, net.Placement, dest, out _, out bool onNet, closed: closed) && !onNet
                        && TrafficRoadPoint.OffNet(net.Model, net.Placement, dest, closed) is var off)
                        arrived = Vector2.Distance(here, dest) <= off + TrafficRoadPoint.DirectionMarginMetres + reach;
                }
                if (!arrived && now - f.SeenSince < SwapSeconds)   // ⭐ CE-16048 — swapped, not gone: hold for the new one
                {
                    world.AddComponent(e, new TrafficShadowFollow { Seen = 0, At = now, IntentId = intentId });
                    if (nav.IsBlocked == 0) { nav.IsBlocked = 1; world.SetComponent(e, nav); }
                    continue;
                }
            }
            nav.Mode = KinematicsMode.None;
            nav.TargetSpeed = 0f;
            nav.IsBlocked = 0;
            nav.HasArrived = arrived ? (byte)1 : (byte)0;
            world.SetComponent(e, nav);
            // ⭐⭐ CE-13470 (the user, live: "officer got out … likely before the car stopped") — our kinematics take it back at the speed it HAS, and brake it. ⛔ Set to rest here, it stood dead still from one tick to the next:
            //   📐 lc-showcase-dog-attack, 102.5 s: 12 m/s, then 0, and an officer's door opened at once. Only one that never followed a shadow, or stood in its queue, has no speed to keep
            if (f.Seen == 0 || stalled) ResetMotion(world, e);
            world.RemoveComponent<TrafficShadowFollow>(e);
        }
        // A body that left the mode some other way (a new intent), or that this node no longer moves: forget its follow.
        // (EntityQuery walks an index, so removing the queried component here is safe.)
        foreach (var e in world.Query().With<TrafficShadowFollow>().Build())
        {
            bool following = world.HasComponent<NavState>(e) && world.GetComponentRO<NavState>(e).Mode == KinematicsMode.Traffic
                             && world.HasComponent<SimTransform>(e) && world.HasAuthority<SimTransform>(e) && world.HasComponent<NetworkIdentity>(e);
            if (following) continue;
            // ⭐ CE-13364 — it was HELD for a shadow SUMO never spawned and got another order meanwhile: this system's hold ends with its follow
            //   (📐 a car ordered to drive on by itself stood for good, IsBlocked 1)
            if (world.GetComponentRO<TrafficShadowFollow>(e).Seen == 0 && world.HasComponent<NavState>(e) && world.GetComponentRO<NavState>(e).IsBlocked != 0)
            {
                var held = world.GetComponent<NavState>(e);
                held.IsBlocked = 0;
                world.SetComponent(e, held);
            }
            world.RemoveComponent<TrafficShadowFollow>(e);
        }
    }

    /// <summary>⭐ CE-2633 — a priority drive (beacon and siren) that is not a column's lead waiting for its column (the SAME test as the hand-over's
    /// speed cap, C-6: a stretched column's lead stands on purpose).</summary>
    private static bool MayLeaveTheQueue(EntityRepository world, Entity e)
    {
        if (Fdp.Toolkit.Behavior.BoardingDoors.SomeoneInTheDoor(world, e)) return false;   // ⭐ CE-13448 — it stands for the man in its door, in no queue
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>() || !world.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e)) return false;
        if (Fdp.Toolkit.Navigation.NavigationConstants.RoadUseOf(world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(e).Flags)
            != Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority) return false;
        if (!world.IsComponentTypeRegistered<CarKinem.Formation.FormationController>() || !world.IsComponentTypeRegistered<CarKinem.Formation.FormationFollower>()
            || !world.HasComponent<CarKinem.Formation.FormationController>(e)) return true;
        ref readonly var column = ref world.GetComponentRO<CarKinem.Formation.FormationController>(e);
        if (column.Type != CarKinem.Formation.FormationType.Column) return true;
        float gap = CarKinem.Systems.ConvoyLeadSystem.GapOf(in column);
        var followers = world.Query().With<CarKinem.Formation.FormationFollower>().With<SimTransform>().Build();
        return !(CarKinem.Systems.ConvoyLeadSystem.ChordLag(world, followers, e, gap, out float lag) && CarKinem.Systems.ConvoyLeadSystem.CapFactor(lag, gap) < 1f);
    }

    private static void MoveThoseAboard(EntityRepository world, Entity vehicle, Vector3 by)
    {
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle)) return;
        var aboard = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle);
        for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)
        {
            var man = aboard.Passengers[i];
            if (man.IsNull || !world.IsAlive(man) || !world.HasComponent<SimTransform>(man) || !world.HasAuthority<SimTransform>(man)) continue;
            var t = world.GetComponent<SimTransform>(man);
            t.Position = t.Position.AsVector3 + by;
            world.SetComponent(man, t);
        }
    }

    private static void Follow(EntityRepository world, Entity e, in TrafficCarPose shadow, in TrafficShadowFollow f, double now)
    {
        var tf = world.GetComponent<SimTransform>(e);
        var moved = new Vector3(shadow.X, shadow.Y, shadow.Z) - tf.Position.AsVector3;
        tf.Position = new Vector3(shadow.X, shadow.Y, shadow.Z);
        tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, shadow.YawRad);
        world.SetComponent(e, tf);
        // ⭐⭐ CE-13448 — SUMO takes it into its lane, a metre or two aside, in one step: those aboard are moved with it. ⛔ Left behind for that tick, a policeman in his seat stood by the car's door and "got in" again for 5.5 s
        //   (lc-beacon), the car driving off without its siren: the mover held it for him
        if (f.Seen == 0 && moved.LengthSquared() > 0.01f) MoveThoseAboard(world, e, moved);

        var here = new Vector2(shadow.X, shadow.Y);
        var v = f.Seen != 0 && now > f.At ? (here - new Vector2(f.LastX, f.LastY)) / (float)(now - f.At) : Vector2.Zero;
        if (world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(e))
        {
            var vel = world.GetComponent<SimVelocity>(e);
            vel.Linear = new Vector3(v, 0f);
            world.SetComponent(e, vel);
        }
        if (world.IsComponentTypeRegistered<VehicleState>() && world.HasComponent<VehicleState>(e))
        {
            var st = world.GetComponent<VehicleState>(e);
            st.Speed = v.Length();   // ⭐ so the kinematics resume from the speed it really had (D7: never from a stale state)
            world.SetComponent(e, st);
        }
    }

    // Taken back, or waiting to be taken: at rest, where the shadow (or its own drive) left the body (CE-13461); a car taken back while it still drives keeps its speed instead (CE-13470, not through here).
    private static void ResetMotion(EntityRepository world, Entity e)
    {
        if (world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(e))
            world.SetComponent(e, new SimVelocity());
        if (world.IsComponentTypeRegistered<VehicleState>() && world.HasComponent<VehicleState>(e))
        {
            var st = world.GetComponent<VehicleState>(e);
            st.Speed = 0f;
            st.Accel = 0f;
            world.SetComponent(e, st);
        }
    }
}

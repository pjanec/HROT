using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;


namespace Hrot.Traffic;

/// <summary>⭐ AQ93 §14 G3 — one of our vehicles handed to SUMO, as the stepping thread spawns its shadow: NET coordinates; (X, Y) is the
/// FRONT BUMPER (SumoSharp H13's position convention); heading in radians, 0 = east, counter-clockwise (atan2).</summary>
public readonly record struct TrafficHandover(int NetworkId, uint IntentId, double X, double Y, double Heading, double Speed,
                                              double DestX, double DestY, string? VType, bool Priority = false, double? MaxSpeed = null,
                                              bool Plain = false);   // ⭐ CE-13445 Q1 — a PLAIN SUMO car named by the id (the switch), never a shadow

/// <summary>
/// ⭐ AQ93 §14 G2/G3 (R-4023) — each frame on a SERVING node's main thread: every body whose <see cref="NavigationIntent"/> says
/// <see cref="NavigationMode.Traffic"/> becomes a hand-over request for the stepping thread (<see cref="TrafficRuntime.SetHandovers"/>),
/// which spawns its shadow <c>hrot:&lt;networkId&gt;</c> in SUMO and despawns it when the intent changes.
/// </summary>
/// <remarks>⭐ The intent arrives here by NED ingress on the traffic node (a read-only translator, §14 G2) and is local in the
/// embedded editor. ⛔ Ownership never moves: the body's owner FOLLOWS the shadow (<see cref="TrafficShadowFollowSystem"/>).</remarks>
[UpdateInPhase(SystemPhase.Input)]
[TickMode(TickPolicy.WhenTimeAdvances)]
public sealed class TrafficHandoverSystem : IEcsModuleSystem
{
    /// <summary>⭐ CE-9000 (C-6) — the speed a column's cap factor scales when the lead asked no speed and names no top speed (m/s, an urban limit).</summary>
    public const double CapReferenceSpeed = 13.9;

    private readonly TrafficRuntime _runtime;
    [Fdp.Core.WorldDerived("scratch cleared in Gather each frame")]
    private readonly List<TrafficHandover> _scratch = new();

    public TrafficHandoverSystem(TrafficRuntime runtime) => _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));

    public void Execute(ISimulationView view, float deltaTime)
    {
        if (view is not EntityRepository world) return;
        var net = TrafficNetCache.Of(world);
        _runtime.SetHandovers(net is null ? Array.Empty<TrafficHandover>() : Gather(world, net.Placement, _scratch, net.Model, _runtime.ClosedEdges));
    }

    /// <summary>The hand-over requests of <paramref name="world"/>, a new array (the stepping thread keeps it).</summary>
    /// <param name="model">⭐ CE-9020 — the parsed net: a destination OFF it is sent as the nearest road point (<see cref="TrafficRoadPoint"/>);
    /// <c>null</c> sends the destination as it is (SUMO refuses one with no lane near).</param>
    /// <param name="closed">⭐ CE-13298 — the closed edges: no destination is snapped onto one.</param>
    public static TrafficHandover[] Gather(EntityRepository world, SumoNetPlacement placement, List<TrafficHandover>? scratch = null, Sim.Ingest.NetworkModel? model = null,
                                           IReadOnlyList<string>? closed = null)
    {
        var into = scratch ?? new List<TrafficHandover>();
        into.Clear();
        if (!world.IsComponentTypeRegistered<NavigationIntent>() || !world.IsComponentTypeRegistered<SimTransform>()
            || !world.IsComponentTypeRegistered<NetworkIdentity>()) return Array.Empty<TrafficHandover>();
        bool velocity = world.IsComponentTypeRegistered<SimVelocity>();
        bool sized = world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>();
        bool typed = world.IsComponentTypeRegistered<TkbIdentity>();
        bool columns = world.IsComponentTypeRegistered<CarKinem.Formation.FormationController>() && world.IsComponentTypeRegistered<CarKinem.Formation.FormationFollower>();
        var terrain = world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;   // ⭐ CE-13445 G2
        bool trips = world.IsComponentTypeRegistered<Fdp.Toolkit.Traffic.TripLeg>();   // ⭐ CE-13445 Q1
        EntityQuery? followers = null;
        foreach (var e in world.Query().With<NavigationIntent>().With<SimTransform>().With<NetworkIdentity>().Build())
        {
            var intent = world.GetComponentRO<NavigationIntent>(e);
            if (intent.Mode != NavigationMode.Traffic) continue;
            var tf = world.GetComponentRO<SimTransform>(e);
            var fwd3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            var fwd = new Vector2(fwd3.X, fwd3.Y);
            fwd = fwd.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(fwd);
            float length = EntityFootprint.DefaultLengthMetres;
            if (sized) EntityFootprint.Dimensions(world, e, out length, out _);
            var front = new Vector2(tf.Position.X, tf.Position.Y) + fwd * (length * 0.5f);
            var (nx, ny) = placement.ToNet(front.X, front.Y);
            var (ax, ay) = placement.ToNet(front.X + fwd.X, front.Y + fwd.Y);   // the heading through the placement (UTM convergence)
            // ⭐ CE-13445 G2 — a destination in a garage / on a deck ends at ITS entrance (the apron, the ramp foot), the road point then nearest that — the arrival test reads the same
            var entrance = Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.Of(terrain, intent.FinalDestination);
            var dest = new Vector2(entrance.X, entrance.Y);
            // ⭐ CE-9020 (mode 1 → 2) — SUMO drives to where it CAN take the destination; the rest is ours (MoveToExecutor)
            bool isEntrance = entrance != (System.Numerics.Vector3)intent.FinalDestination;   // ⭐ CE-13445 G2 — the lane by direction, never SUMO's nearest (the far carriageway)
            if (model is not null && TrafficRoadPoint.Near(model, placement, dest, out var road, out _, new Vector2(tf.Position.X, tf.Position.Y), closed, byDirection: isEntrance)) dest = road;
            var (dx, dy) = placement.ToNet(dest.X, dest.Y);
            float speed = velocity && world.HasComponent<SimVelocity>(e)
                ? new Vector2(world.GetComponentRO<SimVelocity>(e).Linear.X, world.GetComponentRO<SimVelocity>(e).Linear.Y).Length() : 0f;
            string? vType = typed && world.HasComponent<TkbIdentity>(e)
                ? world.GetComponentRO<TkbIdentity>(e).TkbType.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
            bool priority = NavigationConstants.RoadUseOf(intent.Flags) == RoadUse.InTrafficPriority;   // ⭐ CE-9000 (C-1) — the escort's beacon and siren
            // ⭐ CE-9008 — the shadow's TOP SPEED (generic): the speed its brain asked for (the intent's TargetSpeed; 0 = none, SUMO's own) …
            double? cap = intent.TargetSpeed > 0f ? intent.TargetSpeed : null;
            // … and lower while it LEADS a stretched road column (C-6, mode 1): the tail's lag from the members' replicated positions — this node holds no
            //   trail on a cluster (C-8), the same chords the gap squares use (TrafficBodies.AddConvoyGaps)
            if (columns && world.HasComponent<CarKinem.Formation.FormationController>(e)
                && world.GetComponentRO<CarKinem.Formation.FormationController>(e).Type == CarKinem.Formation.FormationType.Column)
            {
                followers ??= world.Query().With<CarKinem.Formation.FormationFollower>().With<SimTransform>().Build();
                float gap = CarKinem.Systems.ConvoyLeadSystem.GapOf(in world.GetComponentRO<CarKinem.Formation.FormationController>(e));
                if (CarKinem.Systems.ConvoyLeadSystem.ChordLag(world, followers, e, gap, out float lag))
                {
                    float factor = CarKinem.Systems.ConvoyLeadSystem.CapFactor(lag, gap);
                    if (factor < 1f)
                    {
                        float top = sized && world.HasComponent<CarKinem.Core.VehicleParams>(e) ? world.GetComponentRO<CarKinem.Core.VehicleParams>(e).MaxSpeedFwd : 0f;
                        double reference = cap ?? (top > 0f ? top : CapReferenceSpeed);
                        cap = Math.Max(0.0, factor * reference);
                    }
                }
            }
            // ⭐⭐ CE-13470 — it BRAKES for its destination while the traffic drives it: SUMO ends a car at the road point at full speed, and our mover takes it back at the speed it has. ⛔ Before, it was stood still there
            //   from 12 m/s in one tick; kept at speed without this, it overshot by its braking distance (📐 ir-traffic-accident: the front car 7 m past its stop). Only once the point lies in its own lane ahead
            if (ApproachSpeed(front, fwd, dest) is { } approach && !(trips && world.HasComponent<Fdp.Toolkit.Traffic.TripLeg>(e))) cap = cap is { } c0 ? Math.Min(c0, approach) : approach;
            // ⭐⭐ CE-13448 (CE-13409 DB-4) — a man is getting in or out through its door: it stands for him, as the mover's own drive does. 📐 lc-beacon: SUMO drove a police car off with a man 5.5 s in its door
            if (Fdp.Toolkit.Behavior.BoardingDoors.SomeoneInTheDoor(world, e))
            {
                // ⭐ CE-13470 — and it is not handed over before he is in: SUMO takes a car into its lane, half a metre or more aside. 📐 lc-showcase-dog-attack: 0.7 m under a policeman half in
                if (!HasShadow(world, world.GetComponentRO<NetworkIdentity>(e).Value)) continue;
                cap = 0.0;
            }
            // ⭐ CE-13445 Q1 — a car whose brain asked for the switch (a TripLeg on it) goes to SUMO as a PLAIN car named by its id: TrafficSwitchSystem then ends ours
            bool plain = trips && world.HasComponent<Fdp.Toolkit.Traffic.TripLeg>(e) && world.GetComponentRO<Fdp.Toolkit.Traffic.TripLeg>(e).Leg == Fdp.Toolkit.Traffic.TripLegKind.Switch;   // ⭐ CE-13446 B-5 — a SWITCH leg only
            into.Add(new TrafficHandover(world.GetComponentRO<NetworkIdentity>(e).Value, intent.IntentId,
                nx, ny, Math.Atan2(ay - ny, ax - nx), speed, dx, dy, vType, priority, cap, plain));
        }
        return into.ToArray();
    }

    /// <summary>Is it in the traffic already (a shadow car of its own in the last frame)?</summary>
    private static bool HasShadow(EntityRepository world, int id)
    {
        if (TrafficFrame.Of(world) is not { } frame) return false;
        string name = TrafficShadowFollowSystem.ShadowIdOf(id);
        foreach (var car in frame.Cars) if (car.Id == name) return true;
        return false;
    }

    /// <summary>⭐ <c>CE-13470</c> — how it comes up to its road point: braking at this (m/s²), from this far at most (m), down to this (m/s), when the point lies within this of its own line (m).</summary>
    public const float ApproachDecel = 2.5f, ApproachWithinM = 80f, ApproachEndMps = 1.5f, ApproachLineM = 2.5f;

    /// <summary>The top speed that still stops a car whose front is at <paramref name="front"/>, heading <paramref name="fwd"/>, at <paramref name="dest"/>; null: not on its final straight.</summary>
    internal static double? ApproachSpeed(Vector2 front, Vector2 fwd, Vector2 dest)
    {
        var to = dest - front;
        float ahead = Vector2.Dot(to, fwd);
        if (ahead < -ApproachLineM || ahead > ApproachWithinM || Math.Abs(fwd.X * to.Y - fwd.Y * to.X) > ApproachLineM) return null;
        return Math.Sqrt(ApproachEndMps * ApproachEndMps + 2.0 * ApproachDecel * Math.Max(0f, ahead));
    }
}

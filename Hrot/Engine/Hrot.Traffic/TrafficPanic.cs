using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Traffic;
using Hrot.Core.Tkb;
using Hrot.Map.Common;

namespace Hrot.Traffic;

/// <summary>⭐ AQ93 §15 K4 — a shot or a blast the serving node heard of: where (NET coordinates, for SUMO; and terrain-local, for the
/// civilians' fright) and how far it frightens pedestrians.</summary>
public readonly record struct TrafficIncident(double NetX, double NetY, double Radius, Vector3 At);

/// <summary>⭐ AQ93 §15 K5 — one pedestrian SUMO gave up (H14 S1): its name (= its network id, K2), its state when removed (NET
/// coordinates, heading in radians, 0 = +x, counter-clockwise) and the incident that frightened it (terrain-local).</summary>
/// <para>⭐ K7 — or one CAR SUMO gave up (H15 <c>RemoveVehicle</c>): (X, Y) is then its CENTRE, and <paramref name="ExternalType"/> the TKB
/// type it carried on its spawn record (T1; 0 = none).</para>
public readonly record struct TrafficConversion(string Name, double X, double Y, double Z, double Heading, Vector3 FrightFrom,
                                                bool IsVehicle = false, long ExternalType = 0);

/// <summary>⭐ AQ93 §15 K7 — one of SUMO's agents was HIT (it is a replica near our units): its name (= its network id), whether it is a
/// car, and where the harm came from (terrain-local), for the fright.</summary>
public readonly record struct TrafficHit(string Name, bool IsVehicle, Vector3 FrightFrom);

/// <summary>
/// ⭐ AQ93 §15 K4/K5/K6 (R-4031/R-4032, CV-12) — on the node that SERVES traffic, each frame: every <see cref="WeaponFireNotification"/>
/// (where the round left) and <see cref="DetonationNotification"/> (where it burst) is an incident for the stepping thread, which removes
/// the pedestrians within its radius from SUMO (<see cref="TrafficSession.Convert"/>, capped); every pedestrian it gave up becomes ONE
/// <see cref="EntityCreationRequest"/> — a civilian of the <see cref="CivilianTkbCatalog"/> family keeping the pedestrian's network id,
/// born terrified of the incident (the <c>Fear</c> / <c>FrightFrom</c> attributes, CE-4024), so his <c>CivilianHsm</c> panics and runs.
/// </summary>
/// <remarks>
/// <para>⭐ Owner 0: the system picks — the default processor (CGF in a cluster, the editor alone, R-4029); the traffic node, which is
/// optional (R-4027), never keeps a brain. ⭐ The request is TRANSIENT: a person SUMO walked is traffic, never the scenario's.</para>
/// <para>⭐ Its own replica goes first (<see cref="TrafficReplicas.Release"/>), so the id is free when the civilian is registered; every
/// other node drops its replica on the pedestrian's Despawn (H14 S2).</para>
/// <para>⭐ Both events reach every node (the shared pack, CE-1148) — on the traffic node they arrive by NED ingress.</para>
/// <para>⭐ K7 (5c) — a <see cref="DamageAssessedEvent"/> on a pedestrian replica gives that pedestrian up the same way (never capped: he is
/// hurt), and the hit is HELD until our civilian exists under the same network id, then re-published to him as a local hit, so the
/// existing damage path (<c>DamageAssessedEgressTranslator</c> → the brain's <c>HealthApplicationSystem</c>) applies it. A hit CAR leaves
/// SUMO too (H15 <c>RemoveVehicle</c>): it becomes OUR civilian car, stopped where it was, keeping its id and taking the hit, and its
/// driver gets out a civilian in panic (§8.7 G4).</para>
/// </remarks>
[UpdateInPhase(SystemPhase.Input)]
[TickMode(TickPolicy.WhenTimeAdvances)]
public sealed class TrafficPanicSystem : IEcsModuleSystem
{
    /// <summary>Incidents of one frame closer than this (and no wider) are one incident: a burst of fire is one fright.</summary>
    public const float MergeMetres = 5f;

    private readonly TrafficRuntime _runtime;
    private readonly Func<TrafficReplicas?> _replicas;
    [Fdp.Core.WorldDerived("scratch cleared at top of Execute")]
    private readonly List<TrafficIncident> _frame = new();
    [Fdp.Core.WorldDerived("scratch cleared before TakeConversions")]
    private readonly List<TrafficConversion> _conversions = new();
    private readonly Fdp.Toolkit.Replication.Services.NetworkEntityMap? _entityMap;
    [Fdp.Core.ProtocolCache("R-3039 S1 (was C): a hit held ≤ 10 s for the civilian SUMO is converting the replica into — the conversion is in flight between this node and SUMO, and SUMO (X) restarts at a restore, so the hit is lost with it (R-3041 accepts in-flight losses)")]
    private readonly Dictionary<int, (DamageAssessedEvent Hit, double Until)> _held = new();
    private int _worldEpoch;
    [Fdp.Core.WorldDerived("scratch cleared before each use")]
    private readonly List<int> _done = new();

    /// <summary>How long a hit is held for the civilian it converts to (cluster seconds): a creation request round trip, with margin.</summary>
    public const double HoldSeconds = 10.0;

    /// <param name="entityMap">The node's network entity map: a hit is re-published to the civilian it finds there (null in a world with no
    /// network layer, e.g. a rail — then a held hit is never delivered).</param>
    public TrafficPanicSystem(TrafficRuntime runtime, Func<TrafficReplicas?> replicas,
                              Fdp.Toolkit.Replication.Services.NetworkEntityMap? entityMap = null)
    {
        _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        _replicas = replicas ?? throw new ArgumentNullException(nameof(replicas));
        _entityMap = entityMap;
    }

    /// <summary>Hits waiting for their civilian (by network id) — rails and diagnostics.</summary>
    public IReadOnlyCollection<int> HeldHits => _held.Keys;

    public void Execute(ISimulationView view, float deltaTime)
    {
        if (view is not EntityRepository world) return;
        // ⭐ R-3039 S3 — a world replacement (a load, a restore): a hit held for a civilian SUMO is converting is in flight with SUMO, which restarts (R-3041).
        if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _worldEpoch)) { _held.Clear(); _abandoned.Clear(); }
        var net = TrafficNetCache.Of(world);
        if (net is null || !TryDemand(world, out var demand)) return;

        _frame.Clear();
        if (world.Bus.IsRegistered<WeaponFireNotification>())
            foreach (var shot in world.ReadEvents<WeaponFireNotification>())
                // ⭐ CE-3248 (Civilians §7.17a TC-6) — a throw is no gunshot: it frightens nobody off the street (its blast, if any, does)
                if (shot.Fired && !Fdp.Toolkit.Combat.PersonHands.Threw(world, in shot) && !Fdp.Toolkit.Combat.Munitions.IsSilent(world, shot.AmmoGuid) && Origin(world, shot) is { } at) Add(net.Placement, at, demand.ShotRadius);   // ⭐ Q94 A-2
        if (world.Bus.IsRegistered<DetonationNotification>())
            foreach (var blast in world.ReadEvents<DetonationNotification>())
                if (!blast.IsInnerPart) Add(net.Placement, new Vector3(blast.HitX, blast.HitY, blast.HitZ), demand.BlastRadius);   // ⭐ CE-3802
        // ⭐⭐ CE-13320 (PD-5; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.2a) — A POLICE CORDON IS AN INCIDENT TOO:
        //   a SUMO walker inside the ring is given up and becomes OUR civilian KEEPING HIS NETWORK ID, born aware of the scene — which is
        //   exactly "a walker crossing the ring becomes our civilian and is warned". ⛔ No second converter and no second civilian machine:
        //   the shot/blast path already does all of it, so the cordon only adds its ring to the frame's incidents.
        if (world.IsComponentTypeRegistered<Hrot.Map.Common.Components.CordonState>())
            foreach (var e in world.Query().With<Hrot.Map.Common.Components.CordonState>().Build())
            {
                ref readonly var cordon = ref world.GetComponentRO<Hrot.Map.Common.Components.CordonState>(e);
                if (cordon.Outer > 0f) Add(net.Placement, new Vector3(cordon.Scene.X, cordon.Scene.Y, cordon.Scene.Z), cordon.Outer);
            }
        double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;
        if (_runtime.Current is not null)   // no SUMO running ⇒ no pedestrian to frighten (and nothing queued for later)
        {
            foreach (var i in _frame) _runtime.ReportIncident(i);
            if (world.Bus.IsRegistered<DamageAssessedEvent>() && world.IsComponentTypeRegistered<TrafficCar>())
                foreach (var hit in world.ReadEvents<DamageAssessedEvent>()) Hit(world, hit, now);
            if (_frame.Count > 0) Deafened(world);
        }
        Deliver(world, now);

        _conversions.Clear();
        _runtime.TakeConversions(_conversions);
        foreach (var c in _conversions) Request(world, net.Placement, c);
    }

    // ⭐ K7 — a hit on a SUMO replica: give him up, and hold the hit for the civilian he becomes.
    private void Hit(EntityRepository world, in DamageAssessedEvent hit, double now)
    {
        var e = hit.HitEntity;
        if (!world.IsAlive(e) || !world.HasComponent<TrafficCar>(e) || !world.HasComponent<NetworkIdentity>(e)) return;
        int id = world.GetComponentRO<NetworkIdentity>(e).Value;
        if (_held.ContainsKey(id)) return;   // a burst on one man is one conversion; his first hit is the one he is born with
        bool car = world.GetComponentRO<TrafficCar>(e).Kind == TrafficCar.KindCar;
        var from = world.IsAlive(hit.Source) && world.HasComponent<SimTransform>(hit.Source)
            ? world.GetComponentRO<SimTransform>(hit.Source).Position
            : world.GetComponentRO<SimTransform>(e).Position;
        _runtime.ReportHit(new TrafficHit(id.ToString(CultureInfo.InvariantCulture), car, from));
        Fdp.Core.Logging.FdpLog<TrafficPanicSystem>.Info("[Traffic] hit on SUMO {0} {1} ({2:0} damage): giving it up", car ? "car" : "pedestrian", id, hit.TotalDamage);
        _held[id] = (hit, now + HoldSeconds);
    }

    /// <summary>⭐ <c>CE-7011</c> (City Battle §3c CV-1; lane default R-7005) — a shot or a burst this close to a SUMO car makes its driver
    /// abandon it: the car is given up exactly as a HIT car is (K7 / §8.7 G4 — our stopped car, its driver out in panic), with no damage.
    /// ⭐ Closer than the walkers' radius: a driver in a running car hears less.</summary>
    public const float DriverPanicMetres = 25f;

    /// <summary>⭐ <c>CE-7011</c> — at most this many cars are given up by noise in one frame (a firefight beside a jam is a few drivers a
    /// frame, never the whole street at once).</summary>
    public const int MaxDriversPerFrame = 2;

    [Fdp.Core.ProtocolCache("cars whose driver abandon was already reported to SUMO: report-once set, cleared at world move")]
    private readonly HashSet<int> _abandoned = new();
    private EntityQuery? _cars;

    // ⭐ CE-7011 — the cars near this frame's incidents: their drivers abandon them (each car once; ⛔ main thread, before the stepping tick).
    private void Deafened(EntityRepository world)
    {
        if (!world.IsComponentTypeRegistered<TrafficCar>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return;
        _cars ??= world.Query().With<TrafficCar>().With<NetworkIdentity>().With<SimTransform>().Build();
        int given = 0;
        foreach (var e in _cars)
        {
            if (given >= MaxDriversPerFrame) return;
            if (world.GetComponentRO<TrafficCar>(e).Kind != TrafficCar.KindCar) continue;
            int id = world.GetComponentRO<NetworkIdentity>(e).Value;
            if (id <= 0 || _held.ContainsKey(id) || _abandoned.Contains(id)) continue;
            var at = world.GetComponentRO<SimTransform>(e).Position;
            for (int k = 0; k < _frame.Count; k++)
            {
                var i = _frame[k];
                if (Vector2.Distance(new(i.At.X, i.At.Y), new(at.X, at.Y)) > MathF.Min(DriverPanicMetres, (float)i.Radius)) continue;
                _runtime.ReportHit(new TrafficHit(id.ToString(CultureInfo.InvariantCulture), true, i.At));
                Fdp.Core.Logging.FdpLog<TrafficPanicSystem>.Info("[Traffic] fighting {0:0} m from SUMO car {1}: its driver abandons it",
                                                               Vector2.Distance(new(i.At.X, i.At.Y), new(at.X, at.Y)), id);
                _abandoned.Add(id);
                given++;
                break;
            }
        }
    }

    // The held hits whose civilian exists now: re-published to him, as a hit of THIS node, so the egress carries it to his brain owner.
    private void Deliver(EntityRepository world, double now)
    {
        if (_held.Count == 0) return;
        _done.Clear();
        foreach (var (id, held) in _held)
        {
            if (now > held.Until) { _done.Add(id); continue; }
            if (_entityMap is null || !_entityMap.TryGetEntity(id, out var civilian) || !world.IsAlive(civilian)
                || world.HasComponent<TrafficCar>(civilian)) continue;   // still the replica, or not born yet
            var hit = held.Hit;
            hit.HitEntity = civilian;
            hit.IsRemote = false;
            world.Bus.Publish(hit);
            _done.Add(id);
        }
        foreach (var id in _done) _held.Remove(id);
    }

    private void Add(SumoNetPlacement placement, Vector3 at, float radius)
    {
        if (radius <= 0f) return;
        foreach (var i in _frame)
            if (i.Radius >= radius && Vector2.Distance(new(i.At.X, i.At.Y), new(at.X, at.Y)) < MergeMetres) return;
        var (nx, ny) = placement.ToNet(at.X, at.Y);
        _frame.Add(new TrafficIncident(nx, ny, radius, at));
    }

    // Where the round left — the shot's own field, or the shooter where an older sender left it empty.
    private static Vector3? Origin(EntityRepository world, in WeaponFireNotification shot)
    {
        if (shot.Origin != Vector3.Zero) return shot.Origin;
        if (world.IsAlive(shot.Shooter) && world.HasComponent<SimTransform>(shot.Shooter))
            return world.GetComponentRO<SimTransform>(shot.Shooter).Position;
        return null;
    }

    private void Request(EntityRepository world, SumoNetPlacement placement, in TrafficConversion c)
    {
        if (!int.TryParse(c.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var netId) || netId <= 0) return;
        _replicas()?.Release(netId);
        Fdp.Core.Logging.FdpLog<TrafficPanicSystem>.Info("[Traffic] SUMO gave up {0} {1}: requesting our {2}", c.IsVehicle ? "car" : "pedestrian", netId,
            c.IsVehicle ? "car type " + (c.ExternalType > 0 ? c.ExternalType : TkbEntityTypes.Urban_CivilianCar) + (double.IsNaN(c.X) ? " (no pose: skipped)" : "") : "civilian");
        if (c.IsVehicle) { RequestCar(world, placement, c, netId); return; }
        var (x, y) = placement.ToLocal(c.X, c.Y);
        var (ax, ay) = placement.ToLocal(c.X + Math.Cos(c.Heading), c.Y + Math.Sin(c.Heading));   // the heading through the placement
        double yaw = Math.Atan2(ay - y, ax - x);
        var at = new Vector3((float)x, (float)y, (float)c.Z);
        world.Bus.PublishManaged(new EntityCreationRequest
        {
            RequestId = Guid.NewGuid(),
            OwnerAppInstanceId = 0,                                       // the system picks: the brain node (R-4029)
            TkbType = (Fdp.Core.TkbTypeId)(TypeOf(netId)),
            PreAllocatedNetworkId = netId,                                // K2: the pedestrian's id IS the civilian's
            InitType = Fdp.Toolkit.Replication.ReliableInitType.None,     // a panicking man waits for nobody
            IsTransient = true,                                           // traffic, never the scenario's
            InitialComponents = new List<object> { new SimTransform { Position = at, Rotation = SimMath.FromYaw((float)yaw) } },
            InitialAttributesJson = FrightJson(yaw, c.FrightFrom),
        });
    }

    /// <summary>How far beside a hit car's centre its driver stands when its type has no driver's seat (metres, to the left of its heading).</summary>
    public const float DriverOffsetMetres = 1.8f;

    // ⭐ K7 / §8.7 G4 — the car: OUR civilian car (its TKB type, T1), stopped where SUMO left it, keeping its id; its driver: a civilian
    //   in panic beside it (a new id — the system allocates one).
    private static void RequestCar(EntityRepository world, SumoNetPlacement placement, in TrafficConversion c, int netId)
    {
        if (double.IsNaN(c.X) || double.IsNaN(c.Y)) return;   // H15: a car not yet on the road has no pose (never hit, never seen)
        var (x, y) = placement.ToLocal(c.X, c.Y);
        var (ax, ay) = placement.ToLocal(c.X + Math.Cos(c.Heading), c.Y + Math.Sin(c.Heading));
        double yaw = Math.Atan2(ay - y, ax - x);
        var rot = SimMath.FromYaw((float)yaw);
        var at = new Vector3((float)x, (float)y, (float)c.Z);
        // ⭐ Player Join D-9 (user, 2026-12-02: "would be nice if these became possessable after the conversion; same for the drivers") — the car and its
        //   driver are PLAYABLE, on the Neutral side civilians carry. Through the creation ATTRIBUTES (Playable.Side / SlotName are BrainLocal attributes,
        //   applied on the creating brain): ⛔ never InitialComponents — the forwarded request keeps only a whitelist, and Playable never rides NED (R-4102).
        // ⭐⭐ CE-13442 — it KEEPS its paint: the same function that painted the traffic car (TrafficPaint.Of — the SUMO id and its type, so every node
        //   agrees), as a component (kept where the request is processed here) AND as the Appearance.Colour attribute (kept when it crosses to another node —
        //   a forwarded request keeps its attributes, not its components). Was: no EntityAppearance ⇒ the type's default colour: the user saw a car change colour.
        long carType = c.ExternalType > 0 ? c.ExternalType : TkbEntityTypes.Urban_CivilianCar;
        uint paint = TrafficPaint.Of(c.Name, carType);
        PublishCar(world, at, (float)yaw, netId, carType, EntityAppearance.Of((byte)(paint >> 16), (byte)(paint >> 8), (byte)paint).ColorRgba);
        var left = new Vector2(-MathF.Sin((float)yaw), MathF.Cos((float)yaw)) * DriverOffsetMetres;
        var door = new Vector3(at.X + left.X, at.Y + left.Y, at.Z);
        // ⭐⭐ CE-13419 — HE IS IN HIS CAR: born in the driver's seat (PresetSeatIntent, through the attributes — a forwarded request keeps them), his own panic takes him out by the door
        //   (CivilianBehavior.Panic). Was: created standing 1.8 m beside it, out of nothing. A type with no seat for him keeps that
        string? seat = null;
        if (DriversSeat(world, c.ExternalType > 0 ? c.ExternalType : TkbEntityTypes.Urban_CivilianCar) is { } place)
        {
            door = at + Vector3.Transform(place, rot);
            seat = string.Create(CultureInfo.InvariantCulture, $"\"PresetSeat\":{{\"Vehicle\":{netId},\"Index\":0}}");
        }
        world.Bus.PublishManaged(new EntityCreationRequest
        {
            RequestId = Guid.NewGuid(),
            OwnerAppInstanceId = 0,
            TkbType = (Fdp.Core.TkbTypeId)(TypeOf(netId)),
            InitType = Fdp.Toolkit.Replication.ReliableInitType.None,
            IsTransient = true,
            InitialComponents = new List<object> { new SimTransform { Position = door, Rotation = rot } },
            InitialAttributesJson = FrightJson(yaw, c.FrightFrom, "Driver " + netId)[..^1] + $",\"Name\":\"Driver {netId}\"" + (seat is null ? "" : "," + seat) + "}",
        });
    }

    /// <summary>⭐⭐ <c>CE-13445</c> Q3 (and K7) — THE one request that makes a SUMO car ours again: <paramref name="netId"/> kept, stopped at <paramref name="at"/> facing <paramref name="yaw"/>, its type and
    /// its paint (<c>EntityAppearance.ColorRgba</c>) as a component AND the <c>Appearance.Colour</c> attribute (CE-13442: a forwarded request keeps attributes, not components). A hit car (K7) and a
    /// switched car coming back (Q3) both go through here; the hit car's panicking driver is the caller's.</summary>
    public static void PublishCar(EntityRepository world, Vector3 at, float yaw, int netId, long carType, uint paintRgba)
    {
        var look = new EntityAppearance { ColorRgba = paintRgba };
        string heading = string.Create(CultureInfo.InvariantCulture,
            $"{{\"Name\":\"Car {netId}\",\"Heading\":{90.0 - yaw * 180.0 / Math.PI:0.###},{PlayableJson("Car " + netId)},\"Appearance\":{{\"Colour\":{look.ColorRgba}}}}}");   // ⭐ CE-13419 — named, as its driver is
        world.Bus.PublishManaged(new EntityCreationRequest
        {
            RequestId = Guid.NewGuid(),
            OwnerAppInstanceId = 0,
            TkbType = (Fdp.Core.TkbTypeId)carType,
            PreAllocatedNetworkId = netId,
            InitType = Fdp.Toolkit.Replication.ReliableInitType.None,
            IsTransient = true,
            InitialComponents = new List<object> { new SimTransform { Position = at, Rotation = SimMath.FromYaw(yaw) }, look },
            InitialAttributesJson = heading,
        });
    }

    /// <summary>⭐ <c>CE-13419</c> — where the man at the wheel of a car of <paramref name="type"/> sits, in its frame; null when the type has no such seat (or the world no types).</summary>
    public static Vector3? DriversSeat(EntityRepository world, long type)
        => world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } types && types.TryGetByType(type, out var t)
           && t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>() is { Seats.Count: > 0 } carrier && carrier.Seats[0] is { HasPlace: true } s   // seat 0 is the wheel (Embarkation's rule): the CivilianCar's is not called Driver
              && s.Role != Fdp.Toolkit.Behavior.Components.SeatRole.Station
            ? new Vector3(s.X, s.Y, s.Z) : null;

    /// <summary>The fright the civilian is born with (CE-4024) and his heading, as creation attributes (compass degrees for the heading).</summary>
    public static string FrightJson(double yawRad, Vector3 from, string? playableSlot = null)
        => string.Create(CultureInfo.InvariantCulture,
            $"{{\"Heading\":{90.0 - yawRad * 180.0 / Math.PI:0.###},\"Fear\":1,\"FrightFrom\":{{\"X\":{from.X:0.###},\"Y\":{from.Y:0.###},\"Z\":{from.Z:0.###}}}{(playableSlot is null ? "" : "," + PlayableJson(playableSlot))}}}");

    /// <summary>⭐ The <c>Playable</c> creation attributes of a given-up car or its driver (Player Join D-9): the Neutral side, the slot name (≤ 31 B).</summary>
    public static string PlayableJson(string slot) => "\"Playable\":{\"Side\":\"FORCE_NEUTRAL\",\"SlotName\":\"" + slot + "\"}";

    /// <summary>⭐ K5 — the civilian type for a pedestrian (SUMO's carry no age or sex): four in ten men, four in ten women, one child, one
    /// elderly, by the id — the same on every node.</summary>
    public static long TypeOf(int networkId) => (int)(networkId % 10) switch
    {
        < 4 => TkbEntityTypes.Civilian_AdultMale,
        < 8 => TkbEntityTypes.Civilian_AdultFemale,
        8 => TkbEntityTypes.Civilian_Child,
        _ => TkbEntityTypes.Civilian_Elderly,
    };

    private static bool TryDemand(EntityRepository world, out TrafficDemand demand)
    {
        demand = default;
        if (!world.IsComponentTypeRegistered<TrafficDemand>()) return false;
        // ⭐ CE-1959 — ANY traffic: a hit car (K7 / §8.7 G4) and a driver who hears the fight (CE-7011) need no pedestrians. ⛔ Was "pedestrians > 0" (slice 5a's
        //   gate, when this system only frightened walkers): in car-only traffic (the convoy scenarios) every hit on a SUMO car was ignored
        foreach (var e in world.Query().With<TrafficDemand>().Build()) { demand = world.GetComponentRO<TrafficDemand>(e); return demand.TargetPedestrians > 0 || demand.TargetCars > 0; }
        return false;
    }
}

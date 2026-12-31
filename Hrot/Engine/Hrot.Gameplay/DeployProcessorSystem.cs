using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Messages;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Time;
using Hrot.Common;

namespace Hrot.Gameplay;

/// <summary>
/// ⭐⭐ Player Join §9 (D-1…D-9, S1-a…e) — THE deploy server: validates a Player station's <see cref="DeployRequestMessage"/>, reserves the unit for it
/// (<see cref="PlayerSlotMessage"/>), answers on <see cref="DeployStatusMessage"/> and offers every playable unit on <see cref="DeployOfferMessage"/>. It never writes a
/// unit it does not own (D-8) and never possesses for the Player — the station asks the brain, <see cref="StationClaims"/> decides.
/// <para>⭐ Gate: <c>[NodeFeature("gameplay.deploy-server")]</c> — the scheduler skips the system while the feature is off, so a node with the pack composed and
/// the feature off creates no gameplay reader/writer (<see cref="GameplayWire"/> is lazy). ON: one server per cluster — it stands down (disposing its slots and
/// offers, creating nothing new) unless it is the lowest node id with the feature on (<see cref="DeployServerElection"/>, re-read about once a second).</para>
/// <para>Slot life: Choosing (observer) / TakingControl (reserved until <c>now + 30 s</c> of SIM time) → Playing (the unit is <c>PossessedBy</c> the station) →
/// disposed (a TakingControl that lapsed, or the station's node departed — <c>NodeDeparted</c>). ⛔ No LINQ and no allocation on a frame that carries no
/// request (R-2084): strings are made when a sample arrives; the offers (≈ 1 Hz) reuse a name cache.</para>
/// </summary>
[UpdateInPhase(SystemPhase.Input)]
[TickMode(TickPolicy.EveryFrame)]
[NodeFeature(GameplayFeatures.DeployServerId)]
public sealed class DeployProcessorSystem : IEcsModuleSystem, Fdp.Interfaces.IReplayRestoreGated
{
    /// <summary>S1-d — a reservation not taken within this many seconds of sim time lapses.</summary>
    public const double ReservationSeconds = 30.0;
    private const long PeriodMs = 1000;

    /// <summary>⭐ S2 — a role's man made by the one creation path: (tkb type, where, the components) ⇒ his network id, pre-allocated (CE-4266; 0 = nothing can spawn on this node).</summary>
    public delegate int RoleSpawner(long personTkbType, SimTransform at, IReadOnlyList<object> components, int preAllocatedNetId = 0);

    /// <summary>⭐ CE-4737 (training §23 LK-2) — a fresh network id from the node's allocator, for a device whose id a LINK names before it is spawned; 0 = none available.</summary>
    public delegate int NetIdAllocator();

    /// <summary>S2-e — a role's request is answered only once the man EXISTS; this many milliseconds without him ⇒ refused "spawn timed out".</summary>
    public const long SpawnTimeoutMs = 10_000;

    public const string SpawnTimedOut = "spawn timed out";

    private sealed class Slot
    {
        public int Station; public string Name = ""; public ForceId Side; public PlayerSlotState State; public int UnitNetId; public double Until; public double RespawnAt;
        /// <summary>⭐ CE-11102 — the unit the station held (as its Fps body) at the last tick of this Playing slot (0 = none): what the slot follows when the deployed unit stops being its seat but the station still holds the man (a Get out).</summary>
        public int LastHeldNet;
    }

    private sealed class Offered
    {
        public FixedString32 NameKey; public string Name = ""; public bool Seen; public bool KeyedName;
        public FixedString64 NameKey64;                                  // an area's name (EntityInfo)
        public FixedString32 K0, K1, K2, K3; public List<string> Kits = new();   // a role's kit labels, rebuilt only when a name changed
    }

    /// <summary>A role request waiting for its man to exist (S2-e).</summary>
    private sealed class PendingSpawn
    {
        public int Station; public string RequestId = ""; public int UnitNetId; public int RoleNetId; public ForceId Side; public string RoleName = ""; public long DeadlineMs;
        /// <summary>⭐ CE-4728 — the spawn POINT's network id the man is made for; 0 = an area.</summary>
        public int PointNetId;
        /// <summary>⭐ CE-4733 — the trainee's check-in when this is a trainee's man (null: a game player's).</summary>
        public string? CheckIn;
        /// <summary>⭐ CE-4734 — the devices made with him, in the request's order (null: none); the answer waits for all of them (E-30).</summary>
        public List<int>? DeviceNetIds;
        /// <summary>⭐ CE-3510 (training §22 RW-4) — the carried WEAPONS made with him (a replica's real weapon, null: none); the answer waits until each is boarded in his hands.</summary>
        public List<int>? WeaponNetIds;
        /// <summary>⭐ CE-4750 — a cabin position: the cabin, its vehicle, whether this request made it, the man's seat (null cabin: none).</summary>
        public string? Cabin; public int VehicleNetId; public bool VehicleCreated; public int Seat = -1;
    }

    private readonly IGameplayWire _wire;
    private readonly NetworkEntityMap _map;
    private readonly int _local;
    [Fdp.Core.NotState("injected server election dependency")]
    private readonly DeployServerElection? _election;
    private readonly Func<long> _nowMs;
    [Fdp.Core.SessionState("the deploy server's join ledger per station: every unit id is checked against the live world before use; cleaned when a station leaves")]
    private readonly List<Slot> _slots = new();
    [Fdp.Core.SessionState("the deploy server's join ledger per station: every unit id is checked against the live world before use; cleaned when a station leaves")]
    private readonly Dictionary<int, Offered> _offered = new();
    [Fdp.Core.FrameScratch("key list: cleared at 422/508 before each use")]
    private readonly List<int> _scratch = new();
    [Fdp.Core.SessionState("the deploy server's join ledger per station: every unit id is checked against the live world before use; cleaned when a station leaves")]
    private readonly List<PendingSpawn> _pending = new();
    /// <summary>⭐ CE-2522 (stations §24 PK-1c) — a drone station's pairing waiting for its device to exist: the device's network id, the wire's <c>Controls</c> (&gt; 0 a drone, −1 the only drone), the give-up time.</summary>
    private readonly record struct PendingPairing(int DeviceNet, long Controls, long DeadlineMs);
    [Fdp.Core.SessionState("the deploy server's pairings in flight: a device is checked against the live world before the write; dropped at the spawn timeout or when the world ends")]
    private readonly List<PendingPairing> _pairings = new();

    /// <summary>⭐ CE-2522 — the ONE pairing write: <c>DeviceCommands.Control(device, 0, drone)</c> (a seam only so a rail can count the writes — production never replaces it, D-147a: no second path to <c>ControlledEntities</c>).</summary>
    public Func<EntityRepository, Entity, Entity, string?> PairingWrite { get; set; } = static (w, device, drone) => Fdp.Toolkit.Behavior.Devices.DeviceCommands.Control(w, device, 0, drone);
    [Fdp.Core.SessionState("the deploy server's join ledger per station: every unit id is checked against the live world before use; cleaned when a station leaves")]
    [Fdp.Core.FrameScratch("the requests taken this frame: cleared before and after each read")]
    private readonly List<GameplaySample<DeployRequestMessage>> _taken = new();
    [Fdp.Core.FrameScratch("stations departing this frame: cleared before each ReadDepartures")]
    private readonly List<int> _departing = new();   // CE-11027 — scratch for ReadDepartures (a departure is rare; reused, never shrunk)
    [Fdp.Core.SessionState("the deploy server's join ledger: the stations whose status this server wrote; cleaned when a station leaves and at a world load")]
    private readonly HashSet<int> _answered = new();   // the stations whose DeployStatusTopic this server wrote (deleted when they leave)
    [Fdp.Core.SessionState("the cabins' vehicles this server made or found this run (E-51): a pending one is reused before it exists; checked live before use")]
    private readonly Dictionary<string, (int NetId, bool Created, long SinceMs)> _cabins = new(StringComparer.Ordinal);
    [Fdp.Core.SessionState("which cabin each station's trainee sits in (E-53: the last one out removes a spawned vehicle)")]
    private readonly Dictionary<int, string> _cabinOfStation = new();
    [Fdp.Core.SessionState("the deploy server's join ledger per station: every unit id is checked against the live world before use; cleaned when a station leaves")]
    private readonly List<(int Role, int Unit, int Point)> _spawned = new();   // the men THIS server made, per role (the count a role's Max is checked against) and ⭐ CE-4728 per spawn POINT (0 = an area: who holds a point)
    [Fdp.Core.FrameScratch("the men spawned for one point: cleared before each use")]
    private readonly List<int> _pointMen = new();
    private readonly RoleSpawner? _spawner;
    [Fdp.Core.NotState("injected id allocator (CE-4737)")]
    private readonly NetIdAllocator? _allocateNetId;
    [Fdp.Core.NotState("injected training service and station map (CE-4732)")]
    private readonly TrainingGate? _training;
    /// <summary>⭐ CE-4732 — a trainee request waiting for the service to confirm its check-in (TST-8).</summary>
    private sealed class Validation { public DeployRequestMessage Request; public Task<Hrot.Training.Contracts.Result<Hrot.Training.Contracts.CheckInInfo>> Task = null!; public long Frame; }   // ⭐ CE-4794 — Frame: when it was asked (StepLanding)
    [Fdp.Core.SessionState("the deploy server's training ledger: check-ins being validated by the service; cleaned when a station leaves and at a world load")]
    private readonly List<Validation> _validating = new();
    [Fdp.Core.SessionState("the deploy server's training ledger: every trainee request (station, RequestId) and its answer, so a retry repeats it (TST-7); cleaned when a station leaves")]
    private readonly Dictionary<(int Station, string RequestId), DeployStatusMessage?> _trainingAnswers = new();
    [Fdp.Core.SessionState("the deploy server's training ledger: check-ins the service confirmed, cached for the check-in's life (TST-8); cleaned when a station leaves")]
    private readonly Dictionary<string, (int Station, string Trainee)> _checkIns = new(StringComparer.Ordinal);
    [Fdp.Core.SessionState("the deploy server's training ledger: the men (and later devices) made for each station's trainee, despawned at his check-out or the station's loss (TST-6, TST-15)")]
    private readonly Dictionary<int, List<(int NetId, string CheckIn)>> _traineeMade = new();
    [Fdp.Core.SessionState("the deploy server's training ledger: the carried weapons made for each station's trainee, despawned when he dies (§22.6 R-6); checked live before use")]
    private readonly Dictionary<int, List<int>> _traineeWeapons = new();
    [Fdp.Core.NotState("Random injected, or seeded from the run seed at the first spawn after a world load (SeededFromRun); picks a spawn point")]
    private Random _rng;
    [Fdp.Core.NotState("true when a test or host injected the Random: it is never re-seeded")]
    private readonly bool _rngInjected;
    [Fdp.Core.WorldDerived("true until the spawn choice was seeded for the current world: set at construction and at every world load")]
    private bool _reseed = true;
    [Fdp.Core.SessionState("a monotonic spawn counter: never reset, a reused number would collide")]
    private readonly Dictionary<int, int> _spawnCounter = new();
    /// <summary>⭐ CE-4792 — how many men each check-in has been given (a death-continue deploys again under the same check-in): the man's identity key.</summary>
    private readonly Dictionary<string, int> _checkInDeploys = new(StringComparer.Ordinal);
    [Fdp.Core.FrameScratch("person types list: cleared at 280 before each use")]
    private readonly List<long> _persons = new();   // scratch: the person TKB types present on a side
    private ISimClock? _clock;
    [Fdp.Core.SessionState("result of the deploy server election: cluster role of this node")]
    private bool _isServer;
    [Fdp.Core.WorldDerived("wall-clock throttle for the next election check")]
    private long _nextElectionMs, _nextOfferMs;
    [Fdp.Core.WorldDerived("dirty flag asking for an offers re-publish")]
    private bool _offersDirty;
    [Fdp.Core.WorldDerived("the world epoch last seen: a world replacement (a load, a restore) forgets every table")]
    private int _worldEpoch;
    [Fdp.Core.WorldDerived("true while the last frame was gated off by a replay restore")]
    private bool _wasGated;

    /// <summary>⭐ CE-11027 S12-3 — set by the node's record / replay controller (<see cref="Fdp.Interfaces.IReplayRestoreGated"/>): true while this node restores a recording. The server then publishes no offer and no slot, reads no request.</summary>
    public Func<bool>? IsReplayRestoring { get; set; }

    /// <param name="wire">This node's gameplay wire.</param>
    /// <param name="map">The node's network entity map (UnitNetId → entity).</param>
    /// <param name="localNode">This node's id.</param>
    /// <param name="election">Who serves; null ⇒ this node always does (a single-server test or a node with no cluster cache).</param>
    /// <param name="nowMs">Wall milliseconds, for the 1 s cadences (tests inject).</param>
    /// <param name="spawner">⭐ S2 — how a role's man is made (the pack passes the node's <c>EntityCreation</c>); null ⇒ role requests are refused "spawning unavailable".</param>
    /// <param name="allocateNetId">⭐ CE-4737 — the node's network-id allocator: a request whose devices are LINKED needs every device's id before the first is spawned (null ⇒ such a request is refused "links unavailable").</param>
    /// <param name="training">⭐ CE-4732 — the training service + station map a TRAINEE request is checked against (TST-8); null ⇒ every trainee request is refused <c>NoCheckIn</c>.</param>
    /// <param name="rng">The spawn point's randomness (tests inject it); null ⇒ ⭐ CE-11027 S12-4 (Q114 J) seeded from the run seed (<see cref="SeededFromRun"/>) at the first spawn of each world, so one scenario replays its spawn points.</param>
    public DeployProcessorSystem(IGameplayWire wire, NetworkEntityMap map, int localNode, DeployServerElection? election = null, Func<long>? nowMs = null,
                                 RoleSpawner? spawner = null, Random? rng = null, TrainingGate? training = null, NetIdAllocator? allocateNetId = null)
    {
        _spawner = spawner;
        _allocateNetId = allocateNetId;
        _training = training;
        _rng = rng ?? new Random(0);   // replaced at the first spawn by the world's seed (SeededFromRun)
        _rngInjected = rng is not null;
        _wire = wire ?? throw new ArgumentNullException(nameof(wire));
        _map = map ?? throw new ArgumentNullException(nameof(map));
        _local = localNode;
        _election = election;
        _nowMs = nowMs ?? (() => Environment.TickCount64);
    }

    /// <summary>True while this node is THE server (the last election).</summary>
    public bool IsServer => _isServer;

    /// <summary>⭐ CE-4732 — the training gate trainee requests are checked against (null: none).</summary>
    public TrainingGate? Training => _training;

    /// <summary>How many player slots this server holds.</summary>
    public int SlotCount => _slots.Count;

    /// <summary>The slot of <paramref name="station"/>; false when it has none.</summary>
    public bool TryGetSlot(int station, out PlayerSlotState state, out int unitNetId)
    {
        foreach (var s in _slots)
            if (s.Station == station) { state = s.State; unitNetId = s.UnitNetId; return true; }
        state = PlayerSlotState.Choosing; unitNetId = 0;
        return false;
    }

    public void Execute(ISimulationView view, float deltaTime)
    {
        if (view is not EntityRepository repo) return;
        long now = _nowMs();
        if (now >= _nextElectionMs)
        {
            _nextElectionMs = now + PeriodMs;
            bool serves = _election?.IsServer(_local) ?? true;
            if (_isServer && !serves) StandDown(repo);
            if (!_isServer && serves) _offersDirty = true;
            _isServer = serves;
        }
        if (!_isServer) return;
        if (IsReplayRestoring?.Invoke() == true)
        {
            // ⭐ CE-11027 S12-3 (Q114 H) — a replay restores the recording's world: nothing is offered or slotted against it, and the requests of a live Player are not kept for after.
            _wasGated = true;
            var gated = _wire.Requests;
            if (gated is not null) { _taken.Clear(); gated.TakeInto(_taken); _taken.Clear(); }
            return;
        }
        if (_wasGated) { _wasGated = false; _offersDirty = true; }   // the replay ended: offer again
        if (WorldEpoch.Moved(repo, ref _worldEpoch)) ForgetWorld(repo);   // ⭐ CE-11027 S12-3 (Q114 H) — a load: the tables belong to the world that ended

        double simNow = (_clock ??= SimClock.Of(repo)).TotalTime;   // ⭐ ONE boxed clock, kept: SimClock.Of returns the interface, so asking per frame would box a struct (24 B) every frame (R-2084)
        ReadRequests(repo, simNow);
        PollValidations(repo);
        ReadDepartures(repo);
        ResolveSpawns(repo, now);
        ResolvePairings(repo, now);   // ⭐ CE-2522 — a drone station whose device now exists is paired (the ONE write)
        Progress(repo, simNow);
        if (_offersDirty || now >= _nextOfferMs) { _nextOfferMs = now + PeriodMs; _offersDirty = false; PublishOffers(repo); }
    }

    // ── requests ────────────────────────────────────────────────────────────────────────────

    private void ReadRequests(EntityRepository repo, double simNow)
    {
        var reader = _wire.Requests;
        if (reader is null) return;
        _taken.Clear();
        if (reader.TakeInto(_taken) == 0) return;
        for (int i = 0; i < _taken.Count; i++)
            if (_taken[i].Alive) Handle(repo, _taken[i].Data, simNow);   // a request that ended (its writer left) is nothing to answer
        _taken.Clear();
    }

    private void Handle(EntityRepository repo, in DeployRequestMessage r, double simNow)
    {
        if (r.Leave)
        {
            // ⭐ CE-4733 (TST-6) — a TRAINING leave (it carries the trainee) DESPAWNS what was made for him; a game player's leave keeps today's release
            if (!string.IsNullOrEmpty(r.Trainee)) DespawnTraineeMade(repo, r.StationNodeId, "checked out", closeReason: "left");   // ⭐ CE-4776 — his evaluation instance(s) close "left" first (the episode path: his attempt is judged by what he did)
            Leave(repo, r.StationNodeId);
            return;
        }
        if (!string.IsNullOrEmpty(r.Trainee)) { HandleTrainee(repo, r); return; }   // ⭐ CE-4732 — a TRAINEE's request: the service confirms the check-in first
        var side = (ForceId)r.Side;
        if (r.Observe)
        {
            SetSlot(repo, r.StationNodeId, "", side, PlayerSlotState.Choosing, 0, 0);
            Answer(r, accepted: true, "", 0, 0);
            return;
        }
        if (r.UnitNetId < 0 || (_map.TryGetEntity(r.UnitNetId, out var roleEntity) && repo.IsAlive(roleEntity)
                                && repo.IsComponentTypeRegistered<DeployRole>() && repo.HasComponent<DeployRole>(roleEntity)))
        {
            HandleRole(repo, r, side);
            return;
        }
        if (!_map.TryGetEntity(r.UnitNetId, out var unit) || !repo.IsAlive(unit)) { Answer(r, false, "NoSuchUnit", 0, r.UnitNetId); return; }
        if (!repo.IsComponentTypeRegistered<Playable>() || !repo.HasComponent<Playable>(unit)) { Answer(r, false, "NotPlayable", 0, r.UnitNetId); return; }
        var playable = repo.GetComponentRO<Playable>(unit);
        if (playable.Side != side) { Answer(r, false, "WrongSide", 0, r.UnitNetId); return; }
        if (!PossessionSystem.Alive(repo, unit)) { Answer(r, false, "Dead", 0, r.UnitNetId); return; }
        var refusal = StationClaims.ForPossess(repo, unit, r.StationNodeId, out int holder);
        if (refusal != ClaimRefusal.None) { Answer(r, false, refusal.ToString(), holder, r.UnitNetId); return; }

        SetSlot(repo, r.StationNodeId, playable.SlotName.ToString(), side, PlayerSlotState.TakingControl, r.UnitNetId, simNow + ReservationSeconds);
        Answer(r, true, "", 0, r.UnitNetId);
        _offersDirty = true;   // the unit now shows its reserving station
    }

    public const string InvalidParams = "InvalidParams";
    public const string NoMatchingKit = "NoMatchingKit";

    /// <summary>⭐⭐ CE-3513 (training §22 RW-5 / R-4, RW-S4) — THE KIT IS THE BODY. When a requested device carries a replica WEAPON (<c>WeaponTkbType != 0</c>), the weapon is
    /// made in his hands, so the man must be one that has none of his own (an armed body would hold two rifles and <c>WeaponSystems.PrimaryMount</c> prefers his own) and has
    /// free hands for EVERY requested weapon. The server takes the role's first such kit (0…3, kit 0 = the role's own type; an implicit role has only its type) and the
    /// request's kit byte is then ignored. None ⇒ <c>NoMatchingKit</c>, naming the role and the weapon(s). No weapon device ⇒ the request's kit stands (null).
    /// Runs once per request, never per frame: the string on a refusal is fine.</summary>
    private string? KitByWeapon(EntityRepository repo, in DeployRequestMessage r, ForceId side, string roleName, ref long personType)
    {
        int n = r.Devices?.Count ?? 0;
        bool any = false;
        for (int d = 0; d < n && !any; d++) any = r.Devices![d].WeaponTkbType != 0;
        if (!any) return null;
        bool haveDb = repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
        var db = haveDb ? repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
        DeployRole role = default;
        bool authored = r.UnitNetId > 0 && _map.TryGetEntity(r.UnitNetId, out var re) && repo.HasComponent<DeployRole>(re);
        if (authored && _map.TryGetEntity(r.UnitNetId, out var roleEntity)) role = repo.GetComponentRO<DeployRole>(roleEntity);
        for (int k = 0; k < (authored ? 4 : 1); k++)
        {
            long type = authored ? role.KitTkb(k) : personType;
            if (type == 0 || db is null || !db.TryGetByType(type, out var pt)) continue;
            bool armed = false;   // (a) a weapon of his own — ⚠ every person type ends with the HANDS mount (PersonHands.EnsureOnPersons), which is no weapon
            if (pt?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>() is { } suite)
                for (int m = 0; m < suite.Mounts.Count && !armed; m++) armed = !Fdp.Toolkit.Combat.PersonHands.IsHands(suite.Mounts[m]);
            if (armed) continue;
            ushort used = 0;
            bool fits = true;
            for (int d = 0; d < n && fits; d++)
            {
                long w = r.Devices![d].WeaponTkbType;
                if (w == 0) continue;
                var why = Hrot.Common.EntityCreation.DeviceEquip.EquipAtSpawn(repo, 0, type, side, w, -1, null, null, ref used, out _, out _);   // (b) free hands
                if (why is { } && why.StartsWith("DeviceTypeUnknown", StringComparison.Ordinal)) return why;   // not a carried weapon at all: no kit could carry it — say THAT
                fits = why is null;
            }
            if (fits) { personType = type; return null; }
        }
        var names = new System.Text.StringBuilder();
        for (int d = 0; d < n; d++)
        {
            long w = r.Devices![d].WeaponTkbType;
            if (w == 0) continue;
            if (names.Length > 0) names.Append(" + ");
            names.Append(db is not null && db.TryGetByType(w, out var wt) && wt is not null ? wt.Name : "type " + w);
        }
        return $"{NoMatchingKit}: the role {roleName} has no unarmed kit to carry {names}";
    }

    /// <summary>⭐ CE-3512 (training §22 RW-8, §22.6 R-7) — the device's params JSON with <c>"fireModes": n</c> merged in when its weapon (<c>WeaponTkbType</c>) declares fire modes on
    /// mount 0 (<c>WeaponMountDto.FireModes</c> declared): the device then refuses a lever position the weapon lacks. No weapon / undeclared ⇒ the params as authored. Once per request.</summary>
    private static string? WithFireModes(EntityRepository repo, in DeployDeviceMessage dev)
    {
        if (dev.WeaponTkbType == 0 || !repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return dev.ParamsJson;
        if (repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is not { } db
            || !db.TryGetByType(dev.WeaponTkbType, out var weapon) || weapon is null) return dev.ParamsJson;
        var suite = weapon.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>();
        if (suite is null || suite.Mounts.Count == 0) return dev.ParamsJson;
        var modes = suite.Mounts[0].FireModes;
        if (modes == Fdp.Toolkit.Tkb.Domain.FireModes.Unstated) return dev.ParamsJson;
        var obj = string.IsNullOrWhiteSpace(dev.ParamsJson) ? new System.Text.Json.Nodes.JsonObject()
                : System.Text.Json.Nodes.JsonNode.Parse(dev.ParamsJson) as System.Text.Json.Nodes.JsonObject ?? new System.Text.Json.Nodes.JsonObject();
        obj["fireModes"] = (int)modes;
        return obj.ToJsonString();
    }

    /// <summary>⭐ CE-4735 (training stations §19 TST-14) — a device's params, checked STRICTLY against its behaviour's params DTO (and its validator) by the
    /// host's check on the gate: null when it has none or they are fine, else <c>InvalidParams: &lt;device&gt;: &lt;the problems&gt;</c>.</summary>
    private string? ParamsProblem(EntityRepository repo, in DeployDeviceMessage device)
    {
        if (string.IsNullOrWhiteSpace(device.ParamsJson)) return null;
        string name = device.Replica is { Length: > 0 } rep ? rep : "device " + device.TkbType;
        if (_training?.ValidateParams is not { } validate) return $"{InvalidParams}: {name}: its params cannot be checked on this server";
        string? behavior = repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db
                           && db.TryGetByType(device.TkbType, out var t) ? t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>()?.Behavior : null;
        if (string.IsNullOrEmpty(behavior)) return $"{InvalidParams}: {name}: type {device.TkbType} has no behaviour to take params";
        var problems = validate(behavior!, device.ParamsJson);
        return problems.Count == 0 ? null : $"{InvalidParams}: {name}: {string.Join("; ", problems)}";
    }

    private bool DevicesExist(EntityRepository repo, List<int>? ids)
    {
        if (ids is null) return true;
        foreach (int id in ids) if (!_map.TryGetEntity(id, out var d) || !repo.IsAlive(d)) return false;
        return true;
    }

    /// <summary>⭐ CE-3510 (training §22 RW-4 / §22.6 R-9) — every weapon made with <paramref name="man"/> exists AND stands in one of his carry stations (boarded by its
    /// <c>PresetSeatIntent</c>): the answer waits for it, so his first frame can fire. Null: none asked.</summary>
    private bool WeaponsInHands(EntityRepository repo, Entity man, List<int>? ids)
    {
        if (ids is null) return true;
        foreach (int id in ids)
            if (!_map.TryGetEntity(id, out var w) || !repo.IsAlive(w) || !repo.HasComponent<IsEmbarkedTag>(w) || repo.GetComponentRO<IsEmbarkedTag>(w).VehicleEntity != man) return false;
        return true;
    }

    /// <summary>⭐ CE-3510 (§22.6 R-6) — the weapons made for <paramref name="station"/>'s trainee go when he dies (through the ONE network teardown); his devices and
    /// his evaluation stay until his check-out. A no-op for a game player (no weapons recorded).</summary>
    private void DespawnTraineeWeapons(EntityRepository repo, int station, string reason)
    {
        if (!_traineeWeapons.Remove(station, out var weapons)) return;
        foreach (int id in weapons)
            if (_map.TryGetEntity(id, out var w) && repo.IsAlive(w)
                && !Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(repo, w, "trainee weapon: " + reason)) repo.DestroyEntity(w);
    }

    private void Answer(in DeployRequestMessage r, bool accepted, string reason, int holder, int unitNetId, List<int>? devices = null, int vehicle = 0, bool vehicleCreated = false, int seatDevice = 0)
    {
        _answered.Add(r.StationNodeId);   // ⭐ the station's answer is durable (TransientLocal): deleted when the station leaves
        WriteAnswer(r, accepted, reason, holder, unitNetId, devices, vehicle, vehicleCreated, seatDevice);
    }

    private void WriteAnswer(in DeployRequestMessage r, bool accepted, string reason, int holder, int unitNetId, List<int>? devices = null, int vehicle = 0, bool vehicleCreated = false, int seatDevice = 0)
    {
        var status = new DeployStatusMessage
        {
            StationNodeId = r.StationNodeId, RequestId = r.RequestId ?? "", Accepted = accepted, Reason = reason, UnitNetId = unitNetId, HolderStation = holder,
            DeviceNetIds = devices!,   // ⭐ CE-4734 — the devices made with him, in the request's order (null = none asked)
            VehicleNetId = vehicle, VehicleCreated = vehicleCreated, SeatDeviceNetId = seatDevice,   // ⭐ CE-4750 — a cabin position's vehicle and the device his seat operates
        };
        var key = (r.StationNodeId, r.RequestId ?? "");
        if (_trainingAnswers.ContainsKey(key)) _trainingAnswers[key] = status;   // ⭐ CE-4732 (TST-7) — a retry of this trainee request repeats it
        _wire.Status?.Write(status);
    }

    // ── trainees (CE-4732, training stations §19 TST-4 / TST-7 / TST-8) ─────────────────────────────

    public const string NoSuchSeat = "NoSuchSeat", SeatTaken = "SeatTaken", NoVehicle = "NoVehicle";

    /// <summary>
    /// ⭐ CE-4750 (training stations §18 E-51, §19 TST-9) — where a cabin position's man goes: the cabin's ONE vehicle — this server's (made or found this run, reused
    /// even before it exists), else the world's (a query for <see cref="CabinOf"/>, so a failover server finds it), else one to MAKE (<paramref name="makeType"/> at the
    /// request's spawn point, or a random area of the side). His seat is the vehicle type's seat of the request's role (<c>VehicleSeat</c>: Driver, Gunner …).
    /// Null, or why not (<see cref="NoSuchSeat"/>, <see cref="SeatTaken"/>, <see cref="NoVehicle"/>, a spawn refusal).
    /// </summary>
    private string? CabinPlace(EntityRepository repo, in DeployRequestMessage r, ForceId side, string cabin, out int vehicleNetId, out long makeType, out SimTransform at, out int seat)
    {
        vehicleNetId = 0; makeType = 0; at = default; seat = -1;
        if (!Enum.TryParse<SeatRole>(r.VehicleSeat, true, out var role)) return $"{NoSuchSeat}: '{r.VehicleSeat}' is not a vehicle seat";
        Entity vehicle = Entity.Null;
        if (_cabins.TryGetValue(cabin, out var known))
        {
            if (_map.TryGetEntity(known.NetId, out var ve) && repo.IsAlive(ve)) { vehicle = ve; vehicleNetId = known.NetId; }
            else if (!_map.TryGetEntity(known.NetId, out _) && _nowMs() - known.SinceMs < SpawnTimeoutMs) vehicleNetId = known.NetId;   // made, not here yet: reuse it
            else _cabins.Remove(cabin);   // destroyed (E-53: the next request makes a new one)
        }
        if (vehicleNetId == 0 && repo.IsComponentTypeRegistered<CabinOf>())
            foreach (var e in repo.Query().With<CabinOf>().With<NetworkIdentity>().Build())
                if (repo.GetComponentRO<CabinOf>(e).Cabin.ToString() == cabin && repo.IsAlive(e))
                { vehicle = e; vehicleNetId = repo.GetComponentRO<NetworkIdentity>(e).Value; _cabins[cabin] = (vehicleNetId, false, _nowMs()); break; }
        long type = vehicleNetId != 0
            ? (!vehicle.IsNull && repo.HasComponent<TkbIdentity>(vehicle) ? (long)repo.GetComponentRO<TkbIdentity>(vehicle).TkbType : CabinTypeOf(vehicleNetId, r.VehicleType))
            : r.VehicleType;
        if (type == 0) return $"{NoVehicle}: cabin {cabin} has no vehicle and the request names no vehicle type";
        var carrier = repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t)
            ? t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>() : null;
        if (carrier is null) return $"{NoVehicle}: type {type} carries nobody";
        for (int i = 0; i < carrier.Seats.Count && i < PassengerBuffer.Capacity && seat < 0; i++) if (carrier.Seats[i].Role == role) seat = i;
        if (seat < 0) return $"{NoSuchSeat}: type {type} has no {role} seat";
        for (int i = 0; i < _pending.Count; i++)
            if (_pending[i].Cabin == cabin && _pending[i].Seat == seat && _pending[i].Station != r.StationNodeId) return $"{SeatTaken}: the {role} seat of cabin {cabin} is being taken by station {_pending[i].Station}";
        if (!vehicle.IsNull)
        {
            if (repo.HasComponent<PassengerBuffer>(vehicle) && !repo.GetComponentRO<PassengerBuffer>(vehicle).Passengers[seat].IsNull) return $"{SeatTaken}: the {role} seat of cabin {cabin} is occupied";
            at = repo.HasComponent<SimTransform>(vehicle) ? repo.GetComponentRO<SimTransform>(vehicle) : default;
            return null;
        }
        if (vehicleNetId != 0) { at = _cabinAt.TryGetValue(cabin, out var a) ? a : default; return null; }   // made this run, not here yet
        Vector3 pos; float yaw; string why;
        if (r.VehicleSpawnNetId != 0)
        {
            if (!_map.TryGetEntity(r.VehicleSpawnNetId, out var sp) || !repo.IsAlive(sp) || !repo.HasComponent<SimTransform>(sp)) return SpawnPoints.NoSuchArea;
            var st = repo.GetComponentRO<SimTransform>(sp);
            at = st; makeType = type; _cabinAt[cabin] = at;
            return null;
        }
        if (_reseed && !_rngInjected) { _rng = SeededFromRun(repo); _reseed = false; }
        if (!SpawnPoints.Pick(repo, side, _rng, out pos, out yaw, out why)) return why;
        at = new SimTransform { Position = pos, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw * (MathF.PI / 180f)) };
        makeType = type; _cabinAt[cabin] = at;
        return null;
    }

    [Fdp.Core.SessionState("where each cabin's vehicle was made this run (a second position boards there before it exists)")]
    private readonly Dictionary<string, SimTransform> _cabinAt = new(StringComparer.Ordinal);
    [Fdp.Core.SessionState("the vehicle type of each cabin vehicle this server made this run")]
    private readonly Dictionary<int, long> _cabinTypes = new();
    private long CabinTypeOf(int vehicleNetId, long requested) => _cabinTypes.TryGetValue(vehicleNetId, out var t) ? t : requested;

    /// <summary>⭐ CE-4750 — the man is aboard <paramref name="vehicleNetId"/> in <paramref name="seat"/>, and the device his seat OPERATES (a station whose
    /// <c>OperatedBy</c> is his seat, E-49) is there: <paramref name="seatDevice"/> = its network id (0 when his seat operates none).</summary>
    private bool Seated(EntityRepository repo, Entity man, int vehicleNetId, int seat, out int seatDevice)
    {
        seatDevice = 0;
        if (!_map.TryGetEntity(vehicleNetId, out var vehicle) || !repo.IsAlive(vehicle)
            || !repo.HasComponent<IsEmbarkedTag>(man) || repo.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity != vehicle) return false;
        if (!repo.IsComponentTypeRegistered<CarrierStations>() || !repo.HasComponent<CarrierStations>(vehicle)) return true;
        ref readonly var stations = ref repo.GetComponentRO<CarrierStations>(vehicle);
        // ⭐ CE-4750 (tr-cabin-checkin, measured) — a seat may operate SEVERAL stations (the cabin gunner: the roof-ring mount, EMPTY in a cabin, and the designator
        //   station): the seat device is the one that carries a device; wait only for a station its type STARTS WITH a device in. ⛔ Before, the first station
        //   operated by the seat decided: an empty mount read "not boarded yet" for ever and the gunner's answer never came.
        var carrier = repo.HasComponent<TkbIdentity>(vehicle) && repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db
                      && db.TryGetByType((long)repo.GetComponentRO<TkbIdentity>(vehicle).TkbType, out var t) ? t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>() : null;
        bool waiting = false;
        for (int i = 0; i < PassengerBuffer.Capacity; i++)
        {
            if (!stations.IsStation(i) || stations.Seats[i].OperatedBy != seat) continue;
            var device = repo.HasComponent<PassengerBuffer>(vehicle) ? repo.GetComponentRO<PassengerBuffer>(vehicle).Passengers[i] : Entity.Null;
            // ⭐ CE-4827 — the roof ring may hold a WEAPON (the fire-control cabin's RWS MG, type 123): aboard and alive, but not a DEVICE ⇒ not the seat's device, and nothing to wait for
            if (!device.IsNull && repo.IsAlive(device) && !Fdp.Toolkit.Behavior.Devices.DeviceMarker.IsDevice(repo, device)) continue;
            if (!device.IsNull && repo.IsAlive(device) && repo.HasComponent<NetworkIdentity>(device))
            {
                seatDevice = repo.GetComponentRO<NetworkIdentity>(device).Value;
                return true;
            }
            if (carrier is null || (i < carrier.Seats.Count && carrier.Seats[i].StartWith != 0)) waiting = true;   // created with the vehicle, not boarded yet
        }
        return !waiting;
    }

    /// <summary>⭐ CE-4750 (E-53) — the station's trainee leaves his cabin; when he was its LAST, a vehicle this server MADE is removed with the devices aboard it
    /// (a found one is left as it is).</summary>
    private void ReleaseCabin(EntityRepository repo, int station, string reason)
    {
        if (!_cabinOfStation.Remove(station, out var cabin)) return;
        foreach (var other in _cabinOfStation.Values) if (other == cabin) return;
        for (int i = 0; i < _pending.Count; i++) if (_pending[i].Cabin == cabin) return;   // a position still boarding keeps it
        if (!_cabins.Remove(cabin, out var v)) return;
        _cabinAt.Remove(cabin); _cabinTypes.Remove(v.NetId);
        if (!v.Created || !_map.TryGetEntity(v.NetId, out var vehicle) || !repo.IsAlive(vehicle)) return;
        if (repo.HasComponent<PassengerBuffer>(vehicle))
        {
            var aboard = repo.GetComponentRO<PassengerBuffer>(vehicle).Passengers;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var e = aboard[i];
                if (e.IsNull || !repo.IsAlive(e) || !Fdp.Toolkit.Behavior.Devices.DeviceMarker.IsDevice(repo, e)) continue;
                if (!Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(repo, e, "cabin " + reason)) repo.DestroyEntity(e);
            }
        }
        if (!Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(repo, vehicle, "cabin " + reason)) repo.DestroyEntity(vehicle);
    }

    public const string NoCheckIn = "NoCheckIn";
    public const string AlreadyDeployed = "AlreadyDeployed";

    /// <summary>
    /// ⭐ CE-4732 — a request carrying a <c>Trainee</c>: ① a RETRY (the same station and <c>RequestId</c>) repeats the first answer and spawns nothing (TST-7);
    /// ② a station already holding a man (a pending spawn, or a slot on a live unit) is refused <see cref="AlreadyDeployed"/>; ③ the request must name a check-in
    /// the SERVICE confirms open at this station for this trainee (TST-8) — asked off the frame (<see cref="PollValidations"/>), the answer cached for the
    /// check-in's life; ④ then the ONE role path spawns him with <see cref="TraineeOf"/> in his creation components (TST-4).
    /// </summary>
    private void HandleTrainee(EntityRepository repo, in DeployRequestMessage r)
    {
        var key = (r.StationNodeId, r.RequestId ?? "");
        if (_trainingAnswers.TryGetValue(key, out var previous))
        {
            if (previous is { } answered) _wire.Status?.Write(answered);   // the same answer again; in flight ⇒ the first will answer
            return;
        }
        _trainingAnswers[key] = null;
        if (StationHoldsAMan(repo, r.StationNodeId)) { Answer(r, false, AlreadyDeployed + ": this station already has a man deployed", 0, r.UnitNetId); return; }
        if (string.IsNullOrEmpty(r.CheckIn)) { Answer(r, false, NoCheckIn + ": the request names no check-in", 0, r.UnitNetId); return; }
        var service = _training?.Service;
        if (service is null) { Answer(r, false, NoCheckIn + ": training is not served here", 0, r.UnitNetId); return; }
        if (_checkIns.TryGetValue(r.CheckIn, out var known) && known.Station == r.StationNodeId && known.Trainee == r.Trainee) { SpawnTrainee(repo, r); return; }
        string? station = _training!.StationIdOf(r.StationNodeId);
        if (station is null) { Answer(r, false, NoCheckIn + ": this station is not a training station", 0, r.UnitNetId); return; }
        _validating.Add(new Validation { Request = r, Task = service.ValidateCheckInAsync(r.CheckIn, station), Frame = Fdp.Core.Jobs.StepLanding.FrameOf(repo) });
    }

    /// <summary>⭐ CE-4732 — each tick: the service's answers that arrived (never waited on — a check-in is IO, §12 A-2).</summary>
    private void PollValidations(EntityRepository repo)
    {
        for (int i = _validating.Count - 1; i >= 0; i--)
        {
            var v = _validating[i];
            // ⭐ CE-4794 (Time Architecture §17.y.1) — in Deterministic mode the answer lands by the next step, waited for there: the step he spawns at is the sim's
            if (!Fdp.Core.Jobs.StepLanding.MayLand(v.Task, v.Frame, repo)) continue;
            _validating.RemoveAt(i);
            var r = v.Request;
            if (!v.Task.IsCompletedSuccessfully) { Answer(r, false, NoCheckIn + ": the training service failed", 0, r.UnitNetId); continue; }
            var result = v.Task.Result;
            if (!result.Ok) { Answer(r, false, NoCheckIn + ": " + result.Refusal!.Message, 0, r.UnitNetId); continue; }
            if (!string.Equals(result.Value!.Trainee.Key, r.Trainee, StringComparison.Ordinal)) { Answer(r, false, NoCheckIn + ": the check-in is another trainee's", 0, r.UnitNetId); continue; }
            _checkIns[r.CheckIn] = (r.StationNodeId, r.Trainee);
            SpawnTrainee(repo, r);
        }
    }

    private void SpawnTrainee(EntityRepository repo, in DeployRequestMessage r)
    {
        var trainee = new TraineeOf { TraineeKey = new FixedString64(r.Trainee), CheckIn = new FixedString32(r.CheckIn) };
        HandleRole(repo, r, (ForceId)r.Side, trainee);
    }

    /// <summary>A station with a spawn in flight, or a slot on a live man (TakingControl / Playing).</summary>
    private bool StationHoldsAMan(EntityRepository repo, int station)
    {
        for (int i = 0; i < _pending.Count; i++) if (_pending[i].Station == station) return true;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (s.Station != station || s.UnitNetId == 0 || (s.State != PlayerSlotState.TakingControl && s.State != PlayerSlotState.Playing)) continue;
            if (_map.TryGetEntity(s.UnitNetId, out var unit) && repo.IsAlive(unit) && PossessionSystem.Alive(repo, unit)) return true;
        }
        return false;
    }

    public const string StationLost = "stationLost";

    /// <summary>
    /// ⭐ CE-4733 (TST-6 / TST-15) — ends what the server made for <paramref name="station"/>'s trainee: each live entity through the ONE network teardown
    /// (<c>NetworkEntityDestroy</c>; an offline world destroys at once), and — on a station's LOSS — reports each check-in's departure to the service (it closes
    /// the check-in and frees the replicas; idempotent, fire-and-forget: its answer changes nothing here). ⚠ Closing his evaluation instance (Aborted "station
    /// lost") waits for the per-instance close (coordinator CE-4742).
    /// </summary>
    private void DespawnTraineeMade(EntityRepository repo, int station, string reason, bool reportToService = false, string? closeReason = null)
    {
        ReleaseCabin(repo, station, reason);
        _traineeWeapons.Remove(station);   // ⭐ CE-3510 — despawned below with everything else he was given
        if (!_traineeMade.Remove(station, out var made)) return;
        foreach (var (netId, checkIn) in made)
        {
            // ⭐ CE-4733 (TST-15, data-and-rules §28) — a LOST station: his evaluation closes Aborted "station lost" while his man still lives (devices have none: false)
            if ((reportToService || closeReason is not null) && _training?.CloseEvaluation is { } close && _map.TryGetEntity(netId, out var live) && repo.IsAlive(live)) close(repo, live, reportToService ? "station lost" : closeReason!);
            if (_map.TryGetEntity(netId, out var e) && repo.IsAlive(e)
                && !Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(repo, e, "trainee " + reason)) repo.DestroyEntity(e);
            if (reportToService && _training?.Service is { } service) _ = service.ReportDepartureAsync(checkIn, reason);
        }
        _offersDirty = true;
    }

    private void ForgetTraining(int? station)
    {
        if (station is not { } st) { _validating.Clear(); _trainingAnswers.Clear(); _checkIns.Clear(); _traineeMade.Clear(); _traineeWeapons.Clear(); _cabins.Clear(); _cabinOfStation.Clear(); return; }
        for (int i = _validating.Count - 1; i >= 0; i--) if (_validating[i].Request.StationNodeId == st) _validating.RemoveAt(i);
        _scratchKeys.Clear();
        foreach (var k in _trainingAnswers.Keys) if (k.Station == st) _scratchKeys.Add(k);
        foreach (var k in _scratchKeys) _trainingAnswers.Remove(k);
        _scratchKeys.Clear();
        _scratchCheckIns.Clear();
        foreach (var (id, who) in _checkIns) if (who.Station == st) _scratchCheckIns.Add(id);
        foreach (var id in _scratchCheckIns) _checkIns.Remove(id);
    }

    [Fdp.Core.FrameScratch("keys removed when a station leaves: cleared before each use")]
    private readonly List<(int Station, string RequestId)> _scratchKeys = new();
    [Fdp.Core.FrameScratch("check-ins removed when a station leaves: cleared before each use")]
    private readonly List<string> _scratchCheckIns = new();

    // ── roles (S2) ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ S2-a/c/e — a request that names a ROLE: the role's side must match, its <c>MaxCount</c> not be reached, a free point must exist in a spawn area of the side — then ONE man is asked for through the
    /// creation path and the answer waits for him (a <see cref="PendingSpawn"/>). A role is a Deploy Role entity (its network id) or, where the side declares none, an implicit one: <c>-(person TKB type)</c>.
    /// </summary>
    private void HandleRole(EntityRepository repo, in DeployRequestMessage r, ForceId side, TraineeOf? trainee = null)
    {
        long personType; string roleName; int max; ForceId roleSide;
        if (r.UnitNetId < 0)
        {
            if (r.Kit != 0) { Answer(r, false, "NoSuchKit", 0, r.UnitNetId); return; }   // an implicit role carries ONE kit: its type
            personType = -(long)r.UnitNetId; max = 0; roleSide = side;
            if (SideDeclaresRoles(repo, side) || !PersonTypesOn(repo, side).Contains(personType)) { Answer(r, false, "NoSuchUnit", 0, r.UnitNetId); return; }
            roleName = TypeName(repo, personType);
        }
        else
        {
            _map.TryGetEntity(r.UnitNetId, out var roleEntity);
            var role = repo.GetComponentRO<DeployRole>(roleEntity);
            personType = role.KitTkb(r.Kit); max = role.MaxCount; roleSide = role.Side; roleName = role.Name.ToString();   // ⭐ S3-a — kit 0 = the role's own type, 1…3 its extra kits
            if (r.Kit > 3 || (r.Kit > 0 && personType == 0)) { Answer(r, false, "NoSuchKit", 0, r.UnitNetId); return; }
            if (personType == 0) { Answer(r, false, "the role has no person type", 0, r.UnitNetId); return; }
        }
        if (roleSide != side) { Answer(r, false, "WrongSide", 0, r.UnitNetId); return; }
        if (KitByWeapon(repo, r, side, roleName, ref personType) is { } kitWhy) { Answer(r, false, kitWhy, 0, r.UnitNetId); return; }   // ⭐ CE-4736 (TST-12) — the server picks the kit
        if (max > 0 && AliveOf(repo, r.UnitNetId) + PendingOf(r.UnitNetId, r.StationNodeId) >= max) { Answer(r, false, "RoleFull", 0, r.UnitNetId); return; }
        if (_spawner is null) { Answer(r, false, "spawning unavailable", 0, r.UnitNetId); return; }
        Vector3 pos; float yaw; string why;
        int pointNetId = 0;
        // ⭐ CE-4750 (training stations §18 E-51, §19 TST-9 / TST-10) — a CABIN position: the man goes into his seat of the cabin's ONE vehicle (found, or made by this request)
        string? cabin = trainee is not null && r.Cabin is { Length: > 0 } cabinName ? cabinName : null;
        int vehicleNetId = 0, seat = -1; long makeVehicle = 0; SimTransform vehicleAt = default;
        if (cabin is not null)
        {
            if (CabinPlace(repo, r, side, cabin, out vehicleNetId, out makeVehicle, out vehicleAt, out seat) is { } cabinWhy) { Answer(r, false, cabinWhy, 0, r.UnitNetId); return; }
            pos = vehicleAt.Position; yaw = 0f;
        }
        else
        {
        Entity? chosen = null;   // ⭐ S3-c — the Player's area, if it named one
        if (r.AreaNetId != 0)
        {
            if (!_map.TryGetEntity(r.AreaNetId, out var areaEntity)) { Answer(r, false, SpawnPoints.NoSuchArea, 0, r.UnitNetId); return; }
            chosen = areaEntity;
        }
        if (_reseed && !_rngInjected) { _rng = SeededFromRun(repo); _reseed = false; }
        pointNetId = chosen is { } c && SpawnPoints.IsPoint(repo, c) ? r.AreaNetId : 0;
        if (pointNetId != 0)
        {
            // ⭐ CE-4728 (stations §19 TST-1) — a named spawn POINT: exactly there, held by the man made for it while he stands on it (and by a spawn still pending for it)
            for (int i = 0; i < _pending.Count; i++)
                if (_pending[i].PointNetId == pointNetId && _pending[i].Station != r.StationNodeId) { Answer(r, false, SpawnPoints.SpawnTaken + ": the point is being taken by station " + _pending[i].Station, 0, r.UnitNetId); return; }
            _pointMen.Clear();
            for (int i = 0; i < _spawned.Count; i++) if (_spawned[i].Point == pointNetId) _pointMen.Add(_spawned[i].Unit);
            if (!SpawnPoints.PickPoint(repo, chosen!.Value, side, r.UnitNetId, _pointMen, out pos, out yaw, out why)) { Answer(r, false, why, 0, r.UnitNetId); return; }
        }
        else if (!SpawnPoints.Pick(repo, side, _rng, out pos, out yaw, out why, chosen)) { Answer(r, false, why, 0, r.UnitNetId); return; }
        }

        _spawnCounter.TryGetValue(r.UnitNetId, out int n);
        _spawnCounter[r.UnitNetId] = ++n;
        float rad = yaw * (MathF.PI / 180f);
        var at = new SimTransform { Position = pos, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, rad) };
        var info = new EntityInfo { Name = new FixedString64($"{roleName} {n}"), ForceId = side };
        object[] comps;
        // ⭐ CE-4792 (DESIGN_Scenario_Regression.md §10-3) — a TRAINEE's man, and everything made with him, carry an identity DERIVED from his check-in (ED-2's rule,
        //   EntityGuidDerivation), never the creation point's Guid.NewGuid: the same check-in gives the same man in every run, so a run after a review compares
        //   with the straight run. A check-in id is unique per exercise (random in production, sequential in a verify run); n = his deploys under it.
        Guid manGuid = Guid.Empty;
        if (trainee is { } tk)
        {
            string checkInKey = tk.CheckIn.ToString();
            _checkInDeploys.TryGetValue(checkInKey, out int deploys);
            _checkInDeploys[checkInKey] = ++deploys;
            manGuid = Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(Guid.Empty, "trainee-man:" + checkInKey + ":" + deploys.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        if (trainee is { } t)
        {
            // ⭐ CE-4732 (TST-4) — his TraineeOf WITH its final value, in his creation components; the site is his spawn point's (E-23)
            //   ⭐ CE-8335 — a CABIN man has no point of his own (he goes into a seat): his site is the CABIN's spawn point's (the request's VehicleSpawnNetId, found or made
            //   vehicle alike) — 📐 measured: without it TraineeOf.Site was 0 and no course's site evaluation (members "site") ever counted a cabin trainee
            int sitePoint = cabin is null ? pointNetId : r.VehicleSpawnNetId;
            if (sitePoint != 0 && _map.TryGetEntity(sitePoint, out var point) && repo.HasComponent<SpawnArea>(point)) t.Site = repo.GetComponentRO<SpawnArea>(point).Site.Ref;
            comps = cabin is null ? new object[] { info, t, new Fdp.Toolkit.Scenario.EntityGuid(manGuid) }
                : new object[] { info, t, new PresetSeatIntent { HostNetworkId = vehicleNetId, Seat = (byte)seat },   // ⭐ CE-4750 — into his seat, in the same batch
                                 new CabinPosition { Station = (StationId)r.StationNodeId },                          // ⭐ E-67 — his station operates his seat's device without a body
                                 new Fdp.Toolkit.Scenario.EntityGuid(manGuid) };
        }
        else comps = new object[] { info };
        // ⭐ CE-4734 (TST-3, E-30) — every requested device is CHECKED before the man is made: one that cannot be equipped refuses the WHOLE request
        var devices = r.Devices;
        int deviceCount = devices?.Count ?? 0;
        ushort used = 0;
        for (int d = 0; d < deviceCount; d++)
        {
            if (Hrot.Common.EntityCreation.DeviceEquip.EquipAtSpawn(repo, 0, personType, side, devices![d].TkbType, devices[d].Seat, null, null, ref used, out _, out _) is { } deviceWhy)
            { Answer(r, false, deviceWhy, 0, r.UnitNetId); return; }
            if (ParamsProblem(repo, devices[d]) is { } paramsWhy) { Answer(r, false, paramsWhy, 0, r.UnitNetId); return; }   // ⭐ CE-4735 (TST-14) — strict, before anything is made
            // ⭐ CE-3510 (training §22 RW-4) — the replica's WEAPON, checked by the same body: a carried weapon type, and free HANDS on his type
            if (devices[d].WeaponTkbType != 0
                && Hrot.Common.EntityCreation.DeviceEquip.EquipAtSpawn(repo, 0, personType, side, devices[d].WeaponTkbType, -1, null, null, ref used, out _, out _) is { } weaponWhy)
            { Answer(r, false, weaponWhy, 0, r.UnitNetId); return; }
        }
        // ⭐ CE-4737 (training §23 LK-2) — LINKED devices: every device's id is pre-allocated BEFORE the first is made, so each end's DeviceLinks names the other with its
        //   final value in the creation batch (never a later SetLink edit)
        int[]? deviceNet = null;
        for (int d = 0; d < deviceCount && deviceNet is null; d++)
            if (LinkPeers(devices!, d, out _, out _))
            {
                if (_allocateNetId is null) { Answer(r, false, "links unavailable: this node cannot pre-allocate device ids", 0, r.UnitNetId); return; }
                deviceNet = new int[deviceCount];
                for (int k = 0; k < deviceCount; k++)
                    if ((deviceNet[k] = _allocateNetId()) == 0) { Answer(r, false, "spawning unavailable", 0, r.UnitNetId); return; }
            }
        bool vehicleCreated = false;
        if (makeVehicle != 0)
        {
            // ⭐ CE-4750 (E-51) — the FIRST request for this cabin makes its vehicle, CabinOf with its final value; the man's seat intent names its pre-allocated id
            int made = _spawner(makeVehicle, vehicleAt, new object[] { new EntityInfo { Name = new FixedString64(cabin + " vehicle"), ForceId = side }, new CabinOf { Cabin = new FixedString32(cabin!) },
                                                                       new Fdp.Toolkit.Scenario.EntityGuid(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(manGuid, "cabin-vehicle:" + cabin)) });   // ⭐ CE-4792
            if (made == 0) { Answer(r, false, "spawning unavailable", 0, r.UnitNetId); return; }
            if (made != vehicleNetId)
            {
                vehicleNetId = made;
                comps[2] = new PresetSeatIntent { HostNetworkId = vehicleNetId, Seat = (byte)seat };
            }
            _cabins[cabin!] = (vehicleNetId, true, _nowMs());
            _cabinTypes[vehicleNetId] = makeVehicle;
            vehicleCreated = true;
        }
        int unitNetId = _spawner(personType, at, comps);   // ⭐ CE-4266 — the man's network id, fixed by the request (pre-allocated)
        if (unitNetId == 0) { Answer(r, false, "spawning unavailable", 0, r.UnitNetId); return; }
        List<int>? deviceIds = null, weaponIds = null;
        if (deviceCount > 0)
        {
            // ⭐ CE-4734 — the devices in the SAME batch, each pre-allocated by the spawner, boarded into his kit (PresetSeatIntent), ReplicaOf with its final value
            deviceIds = new List<int>(deviceCount);
            used = 0;
            for (int d = 0; d < deviceCount; d++)
            {
                var dev = devices![d];
                var extra = new List<object>(3);
                if (manGuid != Guid.Empty) extra.Add(new Fdp.Toolkit.Scenario.EntityGuid(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(manGuid, "device:" + d.ToString(System.Globalization.CultureInfo.InvariantCulture))));   // ⭐ CE-4792
                if (!string.IsNullOrEmpty(dev.Replica)) extra.Add(new Fdp.Toolkit.Behavior.Devices.ReplicaOf { ReplicaId = new FixedString32(dev.Replica) });
                if (deviceNet is not null && LinkPeers(devices!, d, out int peer0, out int peer1))   // ⭐ CE-4737 — this end's link, with the other's pre-allocated id
                    extra.Add(Fdp.Toolkit.Behavior.Devices.DeviceLinks.To(new Fdp.Toolkit.Replication.EntityRef(deviceNet[peer0]), peer1 >= 0 ? new Fdp.Toolkit.Replication.EntityRef(deviceNet[peer1]) : default));
                string? deviceParams = WithFireModes(repo, dev);   // ⭐ CE-3512 (RW-8, R-7) — the weapon's selector positions ride the device's params
                if (!string.IsNullOrWhiteSpace(deviceParams)) extra.Add(new Fdp.Toolkit.Behavior.Devices.DeviceParams { Json = deviceParams });   // ⭐ CE-4735 — its behaviour starts with them
                Hrot.Common.EntityCreation.DeviceEquip.EquipAtSpawn(repo, unitNetId, personType, side, dev.TkbType, dev.Seat, extra, at, ref used, out var deviceComps, out _);
                deviceIds.Add(_spawner(dev.TkbType, at, deviceComps, deviceNet?[d] ?? 0));
                if (dev.Controls != 0 && deviceIds[^1] != 0) _pairings.Add(new PendingPairing(deviceIds[^1], dev.Controls, _nowMs() + SpawnTimeoutMs));   // ⭐ CE-2522 PK-1c
                if (dev.WeaponTkbType != 0)
                {
                    // ⭐ CE-3510 (training §22 RW-4, R-3122) — the replica's real WEAPON in the SAME batch: pre-allocated, boarded into his HANDS (PresetSeatIntent),
                    //   so he CONTROLS it (a carried FireWhileCarried weapon — WeaponSystems.ControllerOf). ⛔ No device → weapon link (§22.6 R-1): the device
                    //   fires whatever weapon is in his hands (his primary, WeaponSystems.PrimaryMount)
                    var weaponExtra = manGuid == Guid.Empty ? null
                        : new List<object>(1) { new Fdp.Toolkit.Scenario.EntityGuid(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(manGuid, "weapon:" + d.ToString(System.Globalization.CultureInfo.InvariantCulture))) };   // ⭐ CE-4792
                    Hrot.Common.EntityCreation.DeviceEquip.EquipAtSpawn(repo, unitNetId, personType, side, dev.WeaponTkbType, -1, weaponExtra, at, ref used, out var weaponComps, out _);
                    (weaponIds ??= new List<int>(1)).Add(_spawner(dev.WeaponTkbType, at, weaponComps));
                }
            }
        }
        for (int i = _pending.Count - 1; i >= 0; i--) if (_pending[i].Station == r.StationNodeId) _pending.RemoveAt(i);   // a new request replaces the station's old one
        _pending.Add(new PendingSpawn { Station = r.StationNodeId, RequestId = r.RequestId ?? "", UnitNetId = unitNetId, RoleNetId = r.UnitNetId, Side = side, RoleName = roleName, DeadlineMs = _nowMs() + SpawnTimeoutMs, PointNetId = pointNetId,
                                     CheckIn = trainee is { } tr ? tr.CheckIn.ToString() : null, DeviceNetIds = deviceIds, WeaponNetIds = weaponIds,
                                     Cabin = cabin, VehicleNetId = vehicleNetId, VehicleCreated = vehicleCreated, Seat = seat });
    }

    /// <summary>
    /// ⭐ CE-4737 (training §23 LK-2) — device <paramref name="d"/>'s link peers: the indexes it names in <c>LinkTo</c> / <c>LinkTo2</c> that are another device of the request AND name it
    /// back (a link is written on BOTH ends by the station flow). ⚠ A one-sided or out-of-range name is no link: an unset <c>LinkTo</c> reads 0 on a struct nobody filled (every other
    /// writer of this wire), and a link must never appear from a default. <paramref name="peer1"/> is −1 when there is one peer; true when there is at least one.
    /// </summary>
    private static bool LinkPeers(List<DeployDeviceMessage> devices, int d, out int peer0, out int peer1)
    {
        peer0 = peer1 = -1;
        var dev = devices[d];
        for (int slot = 0; slot < 2; slot++)
        {
            int to = slot == 0 ? dev.LinkTo : dev.LinkTo2;
            if (to < 0 || to >= devices.Count || to == d) continue;
            var other = devices[to];
            if (other.LinkTo != d && other.LinkTo2 != d) continue;
            if (peer0 < 0) peer0 = to; else if (to != peer0) peer1 = to;
        }
        return peer0 >= 0;
    }

    /// <summary>
    /// ⭐⭐ CE-2522 (stations §24 PK-1c / PK-1d) — each tick while a pairing waits: its device does not exist yet ⇒ wait (dropped at the spawn timeout); it exists ⇒ resolve the drone
    /// (<see cref="DroneFor"/>) and send ONE <c>DeviceCommands.Control(device, 0, drone)</c> — the pairing write, never a second path to <c>ControlledEntities</c> (D-147a). No drone
    /// (an id that is not a live drone, no drone, two or more for −1) ⇒ no write: the check-in stands and the station is simply unpaired. Serial, 0 B when nothing waits.
    /// </summary>
    private void ResolvePairings(EntityRepository repo, long nowMs)
    {
        for (int i = _pairings.Count - 1; i >= 0; i--)
        {
            var p = _pairings[i];
            if (!_map.TryGetEntity(p.DeviceNet, out var device) || !Fdp.Toolkit.Behavior.Devices.DeviceMarker.IsDevice(repo, device))
            {
                if (nowMs >= p.DeadlineMs) _pairings.RemoveAt(i);   // the device never came
                continue;
            }
            _pairings.RemoveAt(i);
            var drone = DroneFor(repo, p.Controls);
            if (!drone.IsNull) PairingWrite(repo, device, drone);
        }
    }

    /// <summary>⭐ CE-2522 PK-1d — the drone a wire <c>Controls</c> names: &gt; 0 that network id when it is a live entity carrying <c>DroneLink</c>; −1 the ONLY live entity carrying it; else null.</summary>
    internal Entity DroneFor(EntityRepository repo, long controls)
    {
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.DroneLink>()) return Entity.Null;
        if (controls > 0)
            return controls <= int.MaxValue && _map.TryGetEntity((int)controls, out var named) && repo.IsAlive(named) && repo.HasComponent<Fdp.Toolkit.Motion.DroneLink>(named) ? named : Entity.Null;
        if (controls != -1) return Entity.Null;
        Entity only = Entity.Null; int n = 0;
        foreach (var e in repo.Query().With<Fdp.Toolkit.Motion.DroneLink>().Build())
            if (repo.IsAlive(e)) { only = e; if (++n > 1) return Entity.Null; }
        return n == 1 ? only : Entity.Null;
    }

    /// <summary>Each tick while a spawn is pending: the man exists (his pre-allocated network id is in the map, alive) ⇒ the slot is TakingControl on him and the Player is told; 10 s ⇒ refused.</summary>
    private void ResolveSpawns(EntityRepository repo, long nowMs)
    {
        if (_pending.Count == 0) return;
        double simNow = (_clock ??= SimClock.Of(repo)).TotalTime;
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            var p = _pending[i];
            int unitNet = _map.TryGetEntity(p.UnitNetId, out var man) && repo.IsAlive(man) && DevicesExist(repo, p.DeviceNetIds)
                          && WeaponsInHands(repo, man, p.WeaponNetIds) ? p.UnitNetId : 0;   // ⭐ CE-4734 — and every device (E-30) · ⭐ CE-3510 — and every weapon boarded in his hands (§22.6 R-9)
            int seatDevice = 0;
            if (unitNet != 0 && p.Cabin is not null && !Seated(repo, man, p.VehicleNetId, p.Seat, out seatDevice)) unitNet = 0;   // ⭐ CE-4750 — boarded, and his seat's device found
            var request = new DeployRequestMessage { RequestId = p.RequestId, StationNodeId = p.Station, UnitNetId = p.RoleNetId };
            if (unitNet != 0)
            {
                _pending.RemoveAt(i);
                _spawned.Add((p.RoleNetId, unitNet, p.PointNetId));
                if (p.CheckIn is { } ci)   // ⭐ CE-4733 — a trainee's man: remembered for his check-out and his station's loss
                {
                    if (!_traineeMade.TryGetValue(p.Station, out var made)) _traineeMade[p.Station] = made = new List<(int, string)>();
                    made.Add((unitNet, ci));
                    if (p.DeviceNetIds is { } ids) foreach (int id in ids) made.Add((id, ci));   // his devices go with him
                    if (p.WeaponNetIds is { } wids)   // ⭐ CE-3510 (§22.6 R-6) — and his weapons: at his check-out, and when he dies
                    {
                        if (!_traineeWeapons.TryGetValue(p.Station, out var held)) _traineeWeapons[p.Station] = held = new List<int>(wids.Count);
                        foreach (int id in wids) { made.Add((id, ci)); held.Add(id); }
                    }
                }
                if (p.Cabin is { } cab) _cabinOfStation[p.Station] = cab;   // ⭐ CE-4750 (E-53) — who sits in which cabin
                SetSlot(repo, p.Station, p.RoleName, p.Side, PlayerSlotState.TakingControl, unitNet, simNow + ReservationSeconds);
                Answer(request, true, "", 0, unitNet, p.DeviceNetIds, p.VehicleNetId, p.VehicleCreated, seatDevice);
                _offersDirty = true;
            }
            else if (nowMs >= p.DeadlineMs)
            {
                _pending.RemoveAt(i);
                Answer(request, false, SpawnTimedOut, 0, p.RoleNetId);
            }
        }
    }

    /// <summary>⭐ CE-11027 S12-3 (Q114 G) — the spawns of <paramref name="roleNetId"/> still waiting for their man (a station's own earlier request is replaced by its new one, so it does not count against it): a role with one place left must not be filled twice in one frame.</summary>
    private int PendingOf(int roleNetId, int exceptStation)
    {
        int n = 0;
        for (int i = 0; i < _pending.Count; i++)
            if (_pending[i].RoleNetId == roleNetId && _pending[i].Station != exceptStation) n++;
        return n;
    }

    /// <summary>How many of the men this server made for <paramref name="roleNetId"/> are alive now.</summary>
    private int AliveOf(EntityRepository repo, int roleNetId)
    {
        int n = 0;
        for (int i = 0; i < _spawned.Count; i++)
            if (_spawned[i].Role == roleNetId && _map.TryGetEntity(_spawned[i].Unit, out var e) && repo.IsAlive(e) && PossessionSystem.Alive(repo, e)) n++;
        return n;
    }

    private static bool SideDeclaresRoles(EntityRepository repo, ForceId side)
    {
        if (!repo.IsComponentTypeRegistered<DeployRole>()) return false;
        foreach (var e in repo.Query().With<DeployRole>().Build())
            if (repo.IsAlive(e) && repo.GetComponentRO<DeployRole>(e).Side == side) return true;
        return false;
    }

    /// <summary>The person TKB types alive on <paramref name="side"/> (the implicit roles) — "is a person" is <c>Locomotions.Of == Pedestrian</c>, the one test the engine has.</summary>
    private List<long> PersonTypesOn(EntityRepository repo, ForceId side)
    {
        _persons.Clear();
        if (!repo.IsComponentTypeRegistered<TkbIdentity>() || !repo.IsComponentTypeRegistered<EntityInfo>()) return _persons;
        foreach (var e in repo.Query().With<TkbIdentity>().With<EntityInfo>().Build())
        {
            if (!repo.IsAlive(e) || repo.GetComponentRO<EntityInfo>(e).ForceId != side) continue;
            if (Fdp.Toolkit.Motion.Locomotions.Of(repo, e) != Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian) continue;
            long t = repo.GetComponentRO<TkbIdentity>(e).TkbType.Value;
            if (!_persons.Contains(t)) _persons.Add(t);
        }
        return _persons;
    }

    private static string TypeName(EntityRepository repo, long tkbType)
        => repo.HasSingletonManaged<ITkbDatabase>() && repo.GetSingletonManaged<ITkbDatabase>() is { } db
           && db.TryGetByType((TkbTypeId)tkbType, out var t) && !string.IsNullOrWhiteSpace(t.Name) ? t.Name : $"Type {tkbType}";

    // ── slots ───────────────────────────────────────────────────────────────────────────────

    private void SetSlot(EntityRepository repo, int station, string name, ForceId side, PlayerSlotState state, int unitNetId, double until, double respawnAt = 0.0)
    {
        Slot? slot = null;
        foreach (var s in _slots) if (s.Station == station) { slot = s; break; }
        if (slot is null) { slot = new Slot { Station = station }; _slots.Add(slot); }
        slot.Name = name; slot.Side = side; slot.State = state; slot.UnitNetId = unitNetId; slot.Until = until; slot.RespawnAt = respawnAt;
        // The reservation is made HERE as well as by the slot reader (which will say the same a frame later): a second request for the unit in the SAME frame
        // must already see it reserved — the DDS round trip would let two stations both be accepted.
        StationReservations.Of(repo).Set(station, side, state is PlayerSlotState.Choosing or PlayerSlotState.Dead ? 0 : unitNetId);
        WriteSlot(slot);
    }

    private void WriteSlot(Slot s)
        => _wire.SlotWriter?.Write(new PlayerSlotMessage
        {
            StationNodeId = s.Station, Name = s.Name, Side = (byte)s.Side, State = (byte)s.State, UnitNetId = s.UnitNetId, ReservedUntilSim = s.Until, RespawnAtSim = s.RespawnAt,
        });

    private void DisposeSlotAt(EntityRepository repo, int index)
    {
        int station = _slots[index].Station;
        _slots.RemoveAt(index);
        StationReservations.Of(repo).Remove(station);
        _wire.SlotWriter?.DisposeInstance(new PlayerSlotMessage { StationNodeId = station });
        _offersDirty = true;
    }

    /// <summary>
    /// The slot life on the SERVER (§10.2): TakingControl → Playing (the unit is <c>PossessedBy</c> the station) or lapse; Playing → Dead (the unit died — or is gone) with <c>RespawnAtSim = now + delay</c>;
    /// Playing → Choosing (the station RELEASED it — closes §9.4's open gap); Dead → Choosing at <c>RespawnAtSim</c> (a delay of 0 stays Dead: the Player observes for good).
    /// </summary>
    private void Progress(EntityRepository repo, double simNow)
    {
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var s = _slots[i];
            switch (s.State)
            {
                case PlayerSlotState.TakingControl:
                    if (_map.TryGetEntity(s.UnitNetId, out var unit) && repo.IsAlive(unit) && CabinSeats.HeldBy(repo, unit, s.Station))
                    {
                        s.State = PlayerSlotState.Playing; s.Until = 0;
                        WriteSlot(s);
                        _offersDirty = true;
                    }
                    else if (simNow > s.Until) DisposeSlotAt(repo, i);   // the reservation lapsed untaken
                    break;
                case PlayerSlotState.Playing:
                    if (!_map.TryGetEntity(s.UnitNetId, out var man) || !repo.IsAlive(man) || !PossessionSystem.Alive(repo, man))
                    {
                        DespawnTraineeWeapons(repo, s.Station, "died");   // ⭐ CE-3510 (§22.6 R-6) — a training replica's weapon is no battlefield pick-up
                        float delay = RespawnDelay(repo);
                        SetSlot(repo, s.Station, s.Name, s.Side, PlayerSlotState.Dead, s.UnitNetId, 0, respawnAt: delay > 0f ? simNow + delay : 0.0);
                        _offersDirty = true;
                    }
                    else
                    {
                        // ⭐ CE-11099 — the Player moved to another seat of the vehicle he deployed (the DPS seat switch, G): still playing it.
                        // ⭐ CE-11102 — and the slot FOLLOWS the station's own possession inside one deployment: a man who gets out of the vehicle he was seated in is no longer a seat of it, but the station still holds HIM
                        //   (the same unit it held at the last tick), so the slot re-targets to him; it is released only when the station holds nothing of what it deployed (Esc, a release) - and a death ends it as ever
                        var held = Fdp.Toolkit.Behavior.Possession.StationBody.Driven(repo, s.Station, liveOnly: true);
                        int heldNet = !held.IsNull && _map.TryGetNetworkId(held, out int hn) ? hn : 0;
                        if (CabinSeats.HeldBy(repo, man, s.Station) || Hrot.Common.Orders.SeatSwitch.HoldsASeatOf(repo, man, s.Station)) s.LastHeldNet = heldNet;
                        else if (heldNet != 0 && heldNet == s.LastHeldNet)
                        {
                            SetSlot(repo, s.Station, s.Name, s.Side, PlayerSlotState.Playing, heldNet, 0);   // follows him: the man on foot
                            _slots[i].LastHeldNet = heldNet;
                            _offersDirty = true;
                        }
                        else
                        {
                            SetSlot(repo, s.Station, "", s.Side, PlayerSlotState.Choosing, 0, 0);   // released: the unit is free again
                            _offersDirty = true;
                        }
                    }
                    break;
                case PlayerSlotState.Dead:
                    if (s.RespawnAt > 0.0 && simNow >= s.RespawnAt)
                    {
                        SetSlot(repo, s.Station, "", s.Side, PlayerSlotState.Choosing, 0, 0);
                        _offersDirty = true;
                    }
                    break;
            }
        }
    }

    /// <summary>⭐ S2-d — the respawn delay: <c>GameplaySettings</c> on the World Environment, else 10 s. (Read on a death only.)</summary>
    private static float RespawnDelay(EntityRepository repo)
    {
        if (repo.IsComponentTypeRegistered<GameplaySettings>())
            foreach (var e in repo.Query().With<GameplaySettings>().WithLifecycle(EntityLifecycle.All).Build())
                return repo.GetComponentRO<GameplaySettings>(e).RespawnDelaySeconds;
        return GameplaySettings.DefaultRespawnDelaySeconds;
    }

    private void ReadDepartures(EntityRepository repo)
    {
        if ((_slots.Count == 0 && _answered.Count == 0 && _traineeMade.Count == 0) || !repo.Bus.IsRegistered<NodeDeparted>()) return;
        foreach (ref readonly var gone in repo.ReadEvents<NodeDeparted>())
        {
            // ⭐ CE-4733 (TST-15) — every trainee of a station on the departed node: his man despawned and the service told (it frees his replicas then)
            _departing.Clear();
            foreach (int st in _traineeMade.Keys) if (((Fdp.Core.StationId)st).Node == gone.NodeId) _departing.Add(st);
            foreach (int st in _departing) DespawnTraineeMade(repo, st, StationLost, reportToService: true);
            for (int i = _slots.Count - 1; i >= 0; i--)
                if (((Fdp.Core.StationId)_slots[i].Station).Node == gone.NodeId) DisposeSlotAt(repo, i);   // ⭐ CE-11027 A′ — every station on the node
            _departing.Clear();
            foreach (int a in _answered) if (((Fdp.Core.StationId)a).Node == gone.NodeId) _departing.Add(a);   // ⭐ CE-11027 A′ — the answer of every station on the node
            foreach (int a in _departing) DisposeAnswer(a);
        }
    }

    /// <summary>
    /// ⭐ CE-4270 ③ (found by the scripted full cycle, step 10) — the station left: its <c>DeployStatusTopic</c> (TransientLocal, keyed by
    /// station) is deleted too, slot or not (a refused station has an answer and no slot). 📐 Before, every departed station left its last
    /// answer ALIVE for every late joiner, one more per join.
    /// </summary>
    private void DisposeAnswer(int station)
    {
        if (_answered.Remove(station)) _wire.Status?.DisposeInstance(new DeployStatusMessage { StationNodeId = station });
    }

    /// <summary>
    /// ⭐ CE-11027 S12-3 (Q114 E) — a station left: its slot, its durable answer and its pending spawn go at once (as <see cref="ReadDepartures"/> does for a node), and <see cref="ReleaseStationEvent"/> is published on the world bus so
    /// the possession system releases every unit it holds. A station that joined nothing: a no-op, but the event is still sent (it may hold a unit from an earlier deploy).
    /// </summary>
    private void Leave(EntityRepository repo, int station)
    {
        for (int i = _slots.Count - 1; i >= 0; i--) if (_slots[i].Station == station) DisposeSlotAt(repo, i);
        DisposeAnswer(station);
        for (int i = _pending.Count - 1; i >= 0; i--) if (_pending[i].Station == station) _pending.RemoveAt(i);
        ForgetTraining(station);   // ⭐ CE-4732 — its trainee requests, validations and confirmed check-ins
        if (!repo.Bus.IsRegistered<ReleaseStationEvent>()) repo.Bus.Register<ReleaseStationEvent>();
        repo.Bus.Publish(new ReleaseStationEvent { StationNodeId = (Fdp.Core.StationId)station });
        _offersDirty = true;
    }

    // ── offers ──────────────────────────────────────────────────────────────────────────────

    private void PublishOffers(EntityRepository repo)
    {
        var writer = _wire.Offers;
        foreach (var o in _offered.Values) o.Seen = false;
        if (repo.IsComponentTypeRegistered<Playable>() && repo.IsComponentTypeRegistered<NetworkIdentity>())
        {
            foreach (var unit in repo.Query().With<Playable>().Build())
            {
                if (!repo.IsAlive(unit) || !repo.HasComponent<NetworkIdentity>(unit) || !PossessionSystem.Alive(repo, unit)) continue;
                int netId = repo.GetComponentRO<NetworkIdentity>(unit).Value;
                var playable = repo.GetComponentRO<Playable>(unit);
                if (!_offered.TryGetValue(netId, out var o)) _offered[netId] = o = new Offered { NameKey = default };
                if (!o.Seen && (o.Name.Length == 0 || !o.NameKey.Equals(playable.SlotName))) { o.NameKey = playable.SlotName; o.Name = playable.SlotName.ToString(); }
                o.Seen = true;
                int holder = PossessionSystem.HolderOf(repo, unit) ?? 0;
                if (holder == 0 && StationReservations.TryGet(repo, out var res) && res.TryReservedFor(netId, out int reservedFor)) holder = reservedFor;
                writer?.Write(new DeployOfferMessage { UnitNetId = netId, Side = (byte)playable.Side, SlotName = o.Name, HolderStation = holder, Kind = (byte)DeployOfferKind.Placed });
            }
        }
        PublishRoleOffers(repo, writer);
        PublishAreaOffers(repo, writer);
        _scratch.Clear();
        foreach (var kv in _offered) if (!kv.Value.Seen) _scratch.Add(kv.Key);
        foreach (int gone in _scratch)
        {
            _offered.Remove(gone);
            writer?.DisposeInstance(new DeployOfferMessage { UnitNetId = gone });
        }
    }

    /// <summary>⭐ S2-a — every Deploy Role entity is offered (Kind Role, its network id, Count alive / Max); a side that declares none gets one IMPLICIT role per person TKB type present on it (id <c>-(type)</c>, unlimited).</summary>
    private void PublishRoleOffers(EntityRepository repo, IGameplayOut<DeployOfferMessage>? writer)
    {
        var declared = new HashSet<ForceId>();
        if (repo.IsComponentTypeRegistered<DeployRole>() && repo.IsComponentTypeRegistered<NetworkIdentity>())
            foreach (var e in repo.Query().With<DeployRole>().Build())
            {
                if (!repo.IsAlive(e) || !repo.HasComponent<NetworkIdentity>(e)) continue;
                var role = repo.GetComponentRO<DeployRole>(e);
                declared.Add(role.Side);
                int netId = repo.GetComponentRO<NetworkIdentity>(e).Value;
                if (!_offered.TryGetValue(netId, out var o)) _offered[netId] = o = new Offered();
                if (!o.Seen && (o.Name.Length == 0 || !o.NameKey.Equals(role.Name))) { o.NameKey = role.Name; o.Name = role.Name.ToString(); }
                o.Seen = true;
                RefreshKits(o, role);
                writer?.Write(new DeployOfferMessage { UnitNetId = netId, Side = (byte)role.Side, SlotName = o.Name, HolderStation = 0, Kind = (byte)DeployOfferKind.Role, Count = AliveOf(repo, netId), Max = role.MaxCount, Kits = o.Kits });
            }
        foreach (var side in new[] { ForceId.Friend, ForceId.Hostile })
        {
            if (declared.Contains(side)) continue;
            var types = PersonTypesOn(repo, side);
            for (int i = 0; i < types.Count; i++)
            {
                int id = -(int)types[i];
                if (!_offered.TryGetValue(id, out var o)) { _offered[id] = o = new Offered { Name = TypeName(repo, types[i]), KeyedName = false }; o.Kits.Add(o.Name); }   // ⭐ S3 — an implicit role carries ONE kit: its type
                o.Seen = true;
                writer?.Write(new DeployOfferMessage { UnitNetId = id, Side = (byte)side, SlotName = o.Name, HolderStation = 0, Kind = (byte)DeployOfferKind.Role, Count = AliveOf(repo, id), Max = 0, Kits = o.Kits });
            }
        }
    }

    /// <summary>
    /// ⭐ S3-a — the role's kit labels by kit number, rebuilt only when a name changed: index 0 = the role's own name, 1…3 = <c>KitNName</c> (or "Kit n"), "" = an unset kit. Empty when no extra kit is set — a role
    /// with no kits offers none (the screen shows a plain row).
    /// </summary>
    private static void RefreshKits(Offered o, in DeployRole role)
    {
        bool any = role.Kit1Tkb != 0 || role.Kit2Tkb != 0 || role.Kit3Tkb != 0;
        if (o.Kits.Count > 0 == any && o.K1.Equals(role.Kit1Name) && o.K2.Equals(role.Kit2Name) && o.K3.Equals(role.Kit3Name) && o.K0.Equals(role.Name)) return;
        o.K0 = role.Name; o.K1 = role.Kit1Name; o.K2 = role.Kit2Name; o.K3 = role.Kit3Name;
        o.Kits = new List<string>(4);
        if (!any) return;
        o.Kits.Add(role.Name.ToString());
        o.Kits.Add(role.Kit1Tkb == 0 ? "" : KitLabel(role.Kit1Name, 1));
        o.Kits.Add(role.Kit2Tkb == 0 ? "" : KitLabel(role.Kit2Name, 2));
        o.Kits.Add(role.Kit3Tkb == 0 ? "" : KitLabel(role.Kit3Name, 3));
    }

    private static string KitLabel(FixedString32 name, int n) => name.IsEmpty ? $"Kit {n}" : name.ToString();

    /// <summary>⭐ S3 — every <see cref="SpawnArea"/> entity (of EVERY side) is offered as Kind Area: its network id, side and name, so the Player's screen can list the areas of the side it chose and its request can name one.</summary>
    private void PublishAreaOffers(EntityRepository repo, IGameplayOut<DeployOfferMessage>? writer)
    {
        if (!repo.IsComponentTypeRegistered<SpawnArea>() || !repo.IsComponentTypeRegistered<NetworkIdentity>()) return;
        foreach (var e in repo.Query().With<SpawnArea>().Build())
        {
            if (!repo.IsAlive(e) || !repo.HasComponent<NetworkIdentity>(e)) continue;
            int netId = repo.GetComponentRO<NetworkIdentity>(e).Value;
            var area = repo.GetComponentRO<SpawnArea>(e);
            var name = repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(e) ? repo.GetComponentRO<EntityInfo>(e).Name : default;
            if (!_offered.TryGetValue(netId, out var o)) _offered[netId] = o = new Offered();
            if (!o.Seen && (o.Name.Length == 0 || !o.NameKey64.Equals(name))) { o.NameKey64 = name; o.Name = name.IsEmpty ? "Spawn area" : name.ToString(); }
            o.Seen = true;
            writer?.Write(new DeployOfferMessage { UnitNetId = netId, Side = (byte)area.Side, SlotName = o.Name, HolderStation = 0, Kind = (byte)DeployOfferKind.Area, Count = 0, Max = 0, Kits = o.Kits });
        }
    }

    /// <summary>The salt that keeps the spawn choice's draws apart from every other <see cref="Fdp.Toolkit.Determinism.SimRng"/> call site (the rule on <c>SimRng.FromSim</c>).</summary>
    private const int SpawnSalt = 0x5A17;

    /// <summary>
    /// ⭐ CE-11027 S12-4 (Q114 J) — the spawn choice's <see cref="Random"/> for <paramref name="world"/>: seeded from the run seed the way the other deterministic systems read it (the world's
    /// recorded <c>RunSeed</c> singleton, else <c>SimRng.RunSeed</c> — <c>StochasticCombat.cs:300</c>), mixed through <see cref="Fdp.Toolkit.Determinism.SimRng"/>: the same seed ⇒ the same spawn points;
    /// another seed ⇒ (usually) others. <c>SimRng.Deterministic = false</c> (the soak escape hatch) restores an unseeded one.
    /// </summary>
    public static Random SeededFromRun(EntityRepository world)
    {
        if (!Fdp.Toolkit.Determinism.SimRng.Deterministic) return new Random();
        uint seed = world.HasSingleton<Fdp.Toolkit.Aggregate.RunSeed>() ? world.GetSingleton<Fdp.Toolkit.Aggregate.RunSeed>().Value : Fdp.Toolkit.Determinism.SimRng.RunSeed;
        return new Random((int)Fdp.Toolkit.Determinism.SimRng.FromSim(0, SpawnSalt, 0f, seed).NextUInt());
    }

    // ── standing down ───────────────────────────────────────────────────────────────────────

    /// <summary>A lower-id server appeared: retract everything this one published, so the new server is the only voice (it re-offers the units itself).</summary>
    private void ForgetWorld(EntityRepository repo)
    {
        StandDown(repo);          // slots, answers and offers: gone from the wire
        _pending.Clear();         // a spawn in flight belongs to the world that ended
        _pairings.Clear();
        _reseed = true;           // ⭐ S12-4 (Q114 J): the next world's spawn choice starts from ITS seed
        _spawned.Clear();         // so do the men this server made
        ForgetTraining(null);     // ⭐ CE-4732 — and every trainee ledger
        _offersDirty = true;
    }

    private void StandDown(EntityRepository repo)
    {
        for (int i = _slots.Count - 1; i >= 0; i--) DisposeSlotAt(repo, i);
        foreach (int station in _answered) _wire.Status?.DisposeInstance(new DeployStatusMessage { StationNodeId = station });
        _answered.Clear();
        foreach (int netId in _offered.Keys) _scratch.Add(netId);
        foreach (int netId in _scratch) _wire.Offers?.DisposeInstance(new DeployOfferMessage { UnitNetId = netId });
        _scratch.Clear();
        _offered.Clear();
    }
}

using Hrot.Map.Common;
using Fdp.Toolkit.Behavior.Components;
using System;
using System.Collections.Generic;
using System.Threading;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Scheduling;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common.Components;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Replication.Messages;
using Fdp.Toolkit.Replication.Services;
using Hrot.Common;
using Hrot.Common.Infrastructure;
using Hrot.Gameplay;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ Player Join §9 (S1 part A) — the gameplay SERVER over a REAL DDS participant on its own test domain: the deploy processor (accept / refuse / slot life), the
    /// slot reader that fills <see cref="StationReservations"/>, and the WIRE rail — a node with the pack composed and the feature OFF creates no gameplay topic.
    /// Each test is its own instance ⇒ its own DDS domain (the station is a SECOND participant on it, as a Player node is).
    /// </summary>
    ///
    /// <para>⭐ CE-11027 S12-2 — <b>ONE fixture over BOTH transports</b> (Q114 D): this abstract class holds every rail; <see cref="GameplayDeployServerOverDdsTests"/> runs them on DDS and <see cref="GameplayDeployServerOverLocalHubTests"/> on the
    /// editor's in-process <see cref="LocalGameplayHub"/>. The station is the CLIENT end of whichever transport (<see cref="IGameplayWire"/>); the few rails that are about DDS itself live in the DDS subclass.</para>
    public abstract class GameplayDeployServerTests : IDisposable
    {
        protected static int _domain = 140;

        private const int Server = 5, StationA = 20, StationB = 21;
        private const int Rifleman = 100, Plane = 101;

        protected IGameplayWire _wire = null!;      // the SERVER's end
        protected IGameplayWire _station = null!;   // the STATION's (client) end
        private readonly EntityRepository _w = new();
        private readonly NetworkEntityMap _map = new();
        private readonly DeployProcessorSystem _proc;
        private readonly ServerPlayerSlotReaderSystem _slots;
        private readonly List<GameplaySample<DeployStatusMessage>> _takenStatus = new();
        private readonly List<GameplaySample<PlayerSlotMessage>> _takenSlots = new();
        private readonly List<GameplaySample<DeployOfferMessage>> _takenOffers = new();
        private readonly List<DeployStatusMessage> _statuses = new();
        private readonly List<int> _statusDisposed = new();
        private readonly List<(bool valid, PlayerSlotMessage slot)> _slotLog = new();
        private readonly Dictionary<int, DeployOfferMessage> _offersSeen = new();
        private readonly List<(long Tkb, SimTransform At, object[] Components, int NetId)> _spawnCalls = new();
        private int _allocated;   // ⭐ CE-4737 — the allocator's counter (ids 900…)
        private readonly List<(Entity Man, bool Alive, string Reason)> _closed = new();   // ⭐ CE-4733 — the gate's evaluation closes
        // ⭐ CE-4732 — the training service the server asks (H-1's fake): station A is "lane-1", station B "lane-2"; one trainee
        protected readonly Hrot.Training.Testing.FakeTrainingService _training = new(new Hrot.Training.Hosting.AdjustableTrainingClock(),
            new Hrot.Training.Testing.FakeSeed(
                new[] { new Hrot.Training.Testing.FakeTrainee("CZ-1", "7f3c", "Pvt. Kral", "1st", "123456"), new Hrot.Training.Testing.FakeTrainee("CZ-2", "9a11", "Pvt. Novak", "1st", "123456") },
                new[] { new Hrot.Training.Testing.FakeStation("lane-1"), new Hrot.Training.Testing.FakeStation("lane-2") },
                Array.Empty<Hrot.Training.Testing.FakeReplica>()));
        private double _now = 100;
        private long _wallMs = 1_000;

        /// <summary>Makes the transport: the server's wire and the station's wire (each a field of the subclass assigned here).</summary>
        protected abstract void CreateTransport(out IGameplayWire server, out IGameplayWire station);

        /// <summary>DDS: waits until the station's volatile request writer has matched the server's reader. A hub has nothing to match.</summary>
        protected virtual void AwaitStationMatched() { }

        /// <summary>A writer of SLOT samples that plays the SERVER for the slot reader (the reader's own rail).</summary>
        protected abstract IGameplayOut<PlayerSlotMessage> SlotWriterPlayingTheServer();

        private static readonly Lazy<Fdp.Toolkit.Behavior.BehaviorRegistry> Registry = new(() =>
        {
            var r = new Fdp.Toolkit.Behavior.BehaviorRegistry();
            Hrot.CGF.Configuration.CgfBehaviorSetup.LoadFromAiAssembly(r);
            return r;
        });

        protected GameplayDeployServerTests()
        {
            CreateTransport(out _wire, out _station);
            _w.RegisterComponent<Playable>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<PossessedBy>();
            _w.RegisterComponent<Health>();
            _w.RegisterEvent<NodeDeparted>();
            _w.RegisterComponent<DeployRole>(); _w.RegisterComponent<SpawnArea>(); _w.RegisterComponent<GameplaySettings>();
            _w.RegisterComponent<EntityInfo>(); _w.RegisterComponent<TkbIdentity>(); _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<SimTransform>(); _w.RegisterManagedComponent<EditablePolyline>();
            SetTime(_now);
            _proc = new DeployProcessorSystem(_wire, _map, Server, election: null, nowMs: () => _wallMs,
                spawner: (tkb, at, comps, pre) => { int id = pre != 0 ? pre : 200 + _spawnCalls.Count; _spawnCalls.Add((tkb, at, comps.ToArray(), id)); return id; }, rng: new Random(7),
                allocateNetId: () => 900 + _allocated++,   // ⭐ CE-4737 — a linked device's id, before it is spawned
                training: new TrainingGate(_training, station => station == StationA ? "lane-1" : station == StationB ? "lane-2" : null)
                {
                    ValidateParams = (behavior, json) => Fdp.Toolkit.Behavior.BehaviorParamsValidation.Validate(Registry.Value, behavior, json),   // ⭐ CE-4735 — the production registry's strict check
                    CloseEvaluation = (w, man, reason) => { _closed.Add((man, w.IsAlive(man), reason)); return true; },                                 // ⭐ CE-4733 (TST-15) — recorded
                });
            _slots = new ServerPlayerSlotReaderSystem(_wire);
            _ = _station.RequestWriter; _ = _station.StatusReader; _ = _station.SlotReader; _ = _station.OfferReader;   // the station's ends exist from the start (DDS: created, and matched below)
            Tick();   // creates the server's request reader (the wire is lazy) so the station's volatile writer can match it
            AwaitStationMatched();
        }

        public virtual void Dispose()
        {
            _w.Dispose();
        }

        // ── helpers ─────────────────────────────────────────────────────────────────────────

        private void SetTime(double t) { _now = t; _w.SetSingleton(new GlobalTime { TotalTime = t }); }

        private Entity Unit(int netId, ForceId side, string slot = "Rifleman", float health = 100f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new NetworkIdentity { Value = netId });
            _w.AddComponent(e, new Playable { Side = side, SlotName = new FixedString32(slot) });
            _w.AddComponent(e, new Health { Current = health, Max = 100f });
            _map.Register(netId, e);
            return e;
        }

        private void Hold(Entity unit, int station)
            => _w.AddComponent(unit, new PossessedBy { StationNodeId = (Fdp.Core.StationId)station, Mode = PossessionMode.Fps, Epoch = 1 });

        private void Tick()
        {
            _wallMs += 1_100;   // each tick is past the 1 s cadences
            _w.Bus.SwapBuffers();
            _proc.Execute(_w, 0.016f);
            _slots.Execute(_w, 0.016f);
            Drain();
        }

        private void Drain()
        {
            _takenOffers.Clear(); _station.OfferReader!.TakeInto(_takenOffers);
            foreach (var o in _takenOffers)
                if (o.Alive) _offersSeen[o.Data.UnitNetId] = o.Data; else _offersSeen.Remove(o.Data.UnitNetId);
            _takenStatus.Clear(); _station.StatusReader!.TakeInto(_takenStatus);
            foreach (var st in _takenStatus)
                if (st.Alive) _statuses.Add(st.Data); else _statusDisposed.Add(st.Data.StationNodeId);
            _takenSlots.Clear(); _station.SlotReader!.TakeInto(_takenSlots);
            foreach (var sl in _takenSlots) _slotLog.Add((sl.Alive, sl.Data));
        }

        private void Until(Func<bool> done, string what, int timeoutMs = 15_000)
        {
            var end = Environment.TickCount64 + timeoutMs;
            while (!done())
            {
                Assert.True(Environment.TickCount64 < end, "timed out: " + what);
                Thread.Sleep(5);
                if (done()) return;
                Drain();
            }
        }

        protected void PumpUntilPublic(Func<bool> done, string what) => Until(done, what);

        private void PumpUntil(Func<bool> done, string what, int timeoutMs = 15_000)
        {
            var end = Environment.TickCount64 + timeoutMs;
            while (!done())
            {
                Assert.True(Environment.TickCount64 < end, "timed out: " + what);
                Tick();
                Thread.Sleep(5);
            }
        }

        private DeployStatusMessage Request(int station, ForceId side, int unitNetId, bool observe = false)
        {
            string id = Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = station, Side = (byte)side, UnitNetId = unitNetId, Observe = observe });
            DeployStatusMessage answer = default;
            PumpUntil(() => { foreach (var s in _statuses) if (s.RequestId == id) { answer = s; return true; } return false; }, "a status for the request");
            return answer;
        }

        // ── S2 helpers ──────────────────────────────────────────────────────────────────────────

        private Entity Area(ForceId side, float facing, Vector3 origin, float half = 20f, Vector2[]? shape = null, int netId = 0, string? name = null)
        {
            var e = _w.CreateEntity();
            if (netId != 0) { _w.AddComponent(e, new NetworkIdentity { Value = netId }); _map.Register(netId, e); }
            if (name is not null) _w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side });
            _w.AddComponent(e, new SimTransform { Position = origin, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SpawnArea { Side = side, FacingDeg = facing });
            _w.SetManagedComponent(e, new EditablePolyline { Points = shape ?? new[] { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(half, half), new Vector2(-half, half) } });
            return e;
        }

        private Entity RoleEntity(int netId, ForceId side, long tkb, string name, byte max, long kit1 = 0, string kit1Name = "", long kit2 = 0, long kit3 = 0)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new NetworkIdentity { Value = netId });
            _w.AddComponent(e, new DeployRole { Side = side, PersonTkbType = (Fdp.Core.TkbTypeId)(tkb), Name = new FixedString32(name), MaxCount = max,
                Kit1Tkb = (Fdp.Core.TkbTypeId)(kit1), Kit1Name = new FixedString32(kit1Name), Kit2Tkb = (Fdp.Core.TkbTypeId)(kit2), Kit3Tkb = (Fdp.Core.TkbTypeId)(kit3) });
            _map.Register(netId, e);
            return e;
        }

        /// <summary>What the creation path would do: the man exists under the network id the spawner pre-allocated (CE-4266).</summary>
        private Entity Materialise(int call)
        {
            var c = _spawnCalls[call];
            int netId = c.NetId;
            var e = _w.CreateEntity();
            _w.AddComponent(e, c.At);
            _w.AddComponent(e, (EntityInfo)c.Components.First(x => x is EntityInfo));
            _w.AddComponent(e, new NetworkIdentity { Value = netId });
            _w.AddComponent(e, new Health { Current = 100f, Max = 100f });
            _map.Register(netId, e);
            return e;
        }

        private string Ask(int station, ForceId side, int unitNetId, byte kit = 0, int areaNetId = 0)
        {
            string id = Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = station, Side = (byte)side, UnitNetId = unitNetId, Kit = kit, AreaNetId = areaNetId });
            return id;
        }

        private DeployStatusMessage Answer(string id)
        {
            DeployStatusMessage answer = default;
            PumpUntil(() => { foreach (var s in _statuses) if (s.RequestId == id) { answer = s; return true; } return false; }, "a status for the request");
            return answer;
        }

        private PlayerSlotMessage LastSlot(int station, Func<PlayerSlotMessage, bool>? where = null)
        {
            PlayerSlotMessage found = default;
            PumpUntil(() =>
            {
                for (int i = _slotLog.Count - 1; i >= 0; i--)
                    if (_slotLog[i].valid && _slotLog[i].slot.StationNodeId == station && (where is null || where(_slotLog[i].slot))) { found = _slotLog[i].slot; return true; }
                return false;
            }, "the slot sample");
            return found;
        }

        // ── the processor ───────────────────────────────────────────────────────────────────

        /// <summary>A request for a free playable unit of the station's side is ACCEPTED: the status says so, the slot is TakingControl on that unit reserved 30 s of SIM time ahead, and the
        /// reservation is in this world's <see cref="StationReservations"/>. ✅ Red-proof: the processor never writing the slot (or the status) ⇒ red.</summary>
        [Fact]
        public void APlayableUnitOfTheStationsSide_IsAccepted_AndReservedFor30SecondsOfSimTime()
        {
            Unit(Rifleman, ForceId.Friend, "Rifleman 1");
            var status = Request(StationA, ForceId.Friend, Rifleman);
            Assert.True(status.Accepted, status.Reason);
            Assert.Equal(Rifleman, status.UnitNetId);
            PumpUntil(() => _slotLog.Exists(s => s.valid && s.slot.StationNodeId == StationA), "the slot sample");
            var slot = _slotLog.Find(s => s.valid && s.slot.StationNodeId == StationA).slot;
            Assert.Equal((byte)PlayerSlotState.TakingControl, slot.State);
            Assert.Equal(Rifleman, slot.UnitNetId);
            Assert.Equal((byte)ForceId.Friend, slot.Side);
            Assert.Equal("Rifleman 1", slot.Name);
            Assert.Equal(100 + DeployProcessorSystem.ReservationSeconds, slot.ReservedUntilSim, 3);
            Assert.True(StationReservations.Of(_w).TryReservedFor(Rifleman, out int holder)); Assert.Equal(StationA, holder);
        }

        /// <summary>
        /// ⭐ CE-4731 (training stations §19 TST-5) — THE WIRE ROUND-TRIP of the appended training fields, over the generated IDL marshalling (the DDS subclass) and the
        /// in-process hub: a request carrying a trainee, a check-in, two devices (one with a replica and parameters) and a cabin seat arrives with every field; a status
        /// carrying device ids and the cabin's vehicle comes back with every field. The game's own fields keep their values beside them (appended, R-42).
        /// 🔴 Mutations: a field dropped from the generated struct (or a nested <see cref="DeployDeviceMessage"/> member) ⇒ that assert red.
        /// </summary>
        [Fact]
        public void TheTrainingFields_RoundTripTheWire_RequestAndStatus()
        {
            var sent = new DeployRequestMessage
            {
                RequestId = "dr-5b81", StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = -70011, Kit = 2, AreaNetId = 20483,
                Trainee = "7f3c1e2a-5b0d-4c51-9e3e-1f2a4b6c8d90", CheckIn = "ci-0042",
                Devices = new List<DeployDeviceMessage>
                {
                    new() { TkbType = 650, Replica = "R-0417", ParamsJson = "{\"zeroM\":100}", Seat = -1, WeaponTkbType = 625, LinkTo = 1, LinkTo2 = -1, Controls = 7007 },   // ⭐ CE-2522 — the drone it commands · ⭐ CE-3510 — the replica's weapon, appended · ⭐ CE-4737 — and its link, appended
                    new() { TkbType = 641, Replica = "", ParamsJson = "", Seat = 2, LinkTo = 0, LinkTo2 = 0, Controls = -1 },
                },
                Cabin = "cabin-1", VehicleType = 512, VehicleSpawnNetId = 20500, VehicleSeat = "Gunner",
            };
            _station.RequestWriter!.Write(sent);
            var took = new List<GameplaySample<DeployRequestMessage>>();
            Until(() => { _wire.Requests!.TakeInto(took); return took.Exists(s => s.Alive && s.Data.RequestId == "dr-5b81"); }, "the server must read the training request");
            var got = took.Find(s => s.Alive && s.Data.RequestId == "dr-5b81").Data;
            Assert.Equal((StationA, (byte)ForceId.Friend, -70011, (byte)2, 20483, false), (got.StationNodeId, got.Side, got.UnitNetId, got.Kit, got.AreaNetId, got.Leave));
            Assert.Equal("7f3c1e2a-5b0d-4c51-9e3e-1f2a4b6c8d90", got.Trainee);
            Assert.Equal("ci-0042", got.CheckIn);
            Assert.NotNull(got.Devices);
            Assert.Equal(2, got.Devices.Count);
            Assert.Equal((650L, "R-0417", "{\"zeroM\":100}", (sbyte)-1), (got.Devices[0].TkbType, got.Devices[0].Replica, got.Devices[0].ParamsJson, got.Devices[0].Seat));
            Assert.Equal((641L, (sbyte)2), (got.Devices[1].TkbType, got.Devices[1].Seat));
            Assert.Equal((625L, 0L), (got.Devices[0].WeaponTkbType, got.Devices[1].WeaponTkbType));   // ⭐ CE-3510 (RW-3) — the appended weapon field crosses the wire
            Assert.True(string.IsNullOrEmpty(got.Devices[1].Replica));
            Assert.Equal(((sbyte)1, (sbyte)-1, (sbyte)0, (sbyte)0), (got.Devices[0].LinkTo, got.Devices[0].LinkTo2, got.Devices[1].LinkTo, got.Devices[1].LinkTo2));   // ⭐ CE-4737 (LK-2) — the appended link fields cross the wire
            Assert.Equal((7007L, -1L), (got.Devices[0].Controls, got.Devices[1].Controls));   // ⭐ CE-2522 (stations §24 PK-1b) — the appended pairing field crosses the wire (a drone's id, −1 = the only drone)
            Assert.Equal(("cabin-1", 512L, 20500, "Gunner"), (got.Cabin, got.VehicleType, got.VehicleSpawnNetId, got.VehicleSeat));

            _wire.Status!.Write(new DeployStatusMessage
            {
                StationNodeId = StationA, RequestId = "dr-5b81", Accepted = true, Reason = "", UnitNetId = 80112,
                DeviceNetIds = new List<int> { 80113, 80114 }, VehicleNetId = 80100, VehicleCreated = true, SeatDeviceNetId = 80101,
            });
            DeployStatusMessage back = default;
            Until(() => { foreach (var s in _statuses) if (s.RequestId == "dr-5b81") { back = s; return true; } return false; }, "the station must read the training status");
            Assert.True(back.Accepted);
            Assert.Equal(80112, back.UnitNetId);
            Assert.Equal(new[] { 80113, 80114 }, back.DeviceNetIds);
            Assert.Equal((80100, true, 80101), (back.VehicleNetId, back.VehicleCreated, back.SeatDeviceNetId));
        }

        /// <summary>A game request (no training field set) round-trips with the training fields EMPTY — what an older station's request reads as.</summary>
        [Fact]
        public void AGameRequest_CarriesNoTrainingFields()
        {
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "game-1", StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = Rifleman });
            var took = new List<GameplaySample<DeployRequestMessage>>();
            Until(() => { _wire.Requests!.TakeInto(took); return took.Exists(s => s.Alive && s.Data.RequestId == "game-1"); }, "the server must read the game request");
            var got = took.Find(s => s.Alive && s.Data.RequestId == "game-1").Data;
            Assert.True(string.IsNullOrEmpty(got.Trainee));
            Assert.True(string.IsNullOrEmpty(got.CheckIn));
            Assert.True(got.Devices is null || got.Devices.Count == 0);
            Assert.True(string.IsNullOrEmpty(got.Cabin));
            Assert.Equal((0L, 0), (got.VehicleType, got.VehicleSpawnNetId));
        }

        /// <summary>A request naming the OTHER side than the unit's is refused <c>WrongSide</c>; a missing unit, a non-playable one and a dead one are refused by name; no slot is made.
        /// ✅ Red-proof: the side comparison removed ⇒ the wrong-side request is accepted ⇒ red.</summary>
        [Fact]
        public void AWrongSide_ANonPlayable_AMissingAndADeadUnit_AreRefusedByName()
        {
            Unit(Rifleman, ForceId.Friend);
            var plain = _w.CreateEntity(); _w.AddComponent(plain, new NetworkIdentity { Value = 102 }); _map.Register(102, plain);
            Unit(103, ForceId.Friend, health: 0f);

            var wrong = Request(StationA, ForceId.Hostile, Rifleman);
            Assert.False(wrong.Accepted); Assert.Equal("WrongSide", wrong.Reason);
            Assert.Equal("NotPlayable", Request(StationA, ForceId.Friend, 102).Reason);
            Assert.Equal("NoSuchUnit", Request(StationA, ForceId.Friend, 999).Reason);
            Assert.Equal("Dead", Request(StationA, ForceId.Friend, 103).Reason);
            Assert.Equal(0, _proc.SlotCount);
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));
        }

        /// <summary>A unit another station HOLDS is refused <c>HeldByAnotherStation</c> with that station named; a unit RESERVED for another station (accepted a moment ago, not yet possessed) is refused
        /// <c>ReservedForAnother</c> with the reserving station named — the second Player of UC-26. ✅ Red-proof: <c>StationClaims.ForPossess</c> not consulted ⇒ both accepted ⇒ red.</summary>
        [Fact]
        public void AUnitHeldOrReservedByAnotherStation_IsRefused_NamingTheHolder()
        {
            var held = Unit(Rifleman, ForceId.Friend);
            Unit(Plane, ForceId.Friend, "A-10");
            Hold(held, 77);
            var a = Request(StationA, ForceId.Friend, Rifleman);
            Assert.False(a.Accepted); Assert.Equal("HeldByAnotherStation", a.Reason); Assert.Equal(77, a.HolderStation);

            Assert.True(Request(StationA, ForceId.Friend, Plane).Accepted);
            var b = Request(StationB, ForceId.Friend, Plane);
            Assert.False(b.Accepted); Assert.Equal("ReservedForAnother", b.Reason); Assert.Equal(StationA, b.HolderStation);
        }

        /// <summary>The slot goes TakingControl → Playing once the unit is <c>PossessedBy</c> that station — and the offer shows the holder. ✅ Red-proof: the Progress step removed ⇒ it stays TakingControl ⇒ red.</summary>
        [Fact]
        public void TheSlotBecomesPlaying_WhenTheUnitIsPossessedByTheStation()
        {
            var unit = Unit(Rifleman, ForceId.Friend);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman).Accepted);
            Assert.True(_proc.TryGetSlot(StationA, out var state, out _)); Assert.Equal(PlayerSlotState.TakingControl, state);
            Hold(unit, StationA);
            PumpUntil(() => _slotLog.Exists(s => s.valid && s.slot.State == (byte)PlayerSlotState.Playing), "a Playing slot sample");
            Assert.True(_proc.TryGetSlot(StationA, out state, out int u)); Assert.Equal(PlayerSlotState.Playing, state); Assert.Equal(Rifleman, u);
        }

        /// <summary>A reservation not taken within 30 s of SIM time lapses: the slot is gone, a DISPOSE reaches the station, and the unit is free again for another station. ✅ Red-proof: the lapse comparison
        /// removed (or against wall time) ⇒ the slot stays ⇒ red.</summary>
        [Fact]
        public void AReservationNotTaken_LapsesAfter30SecondsOfSimTime_AndTheUnitIsFreeAgain()
        {
            Unit(Rifleman, ForceId.Friend);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman).Accepted);
            SetTime(100 + 29); Tick();
            Assert.Equal(1, _proc.SlotCount);                      // not yet
            SetTime(100 + 31);
            PumpUntil(() => _proc.SlotCount == 0, "the lapse");
            PumpUntil(() => _slotLog.Exists(s => !s.valid && s.slot.StationNodeId == StationA), "a dispose sample");
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));
            Assert.True(Request(StationB, ForceId.Friend, Rifleman).Accepted);
        }

        /// <summary>A station whose node DEPARTED (<c>NodeDeparted</c> on the world bus) loses its slot — a dispose is sent and the reservation is released. ✅ Red-proof: the departure read removed ⇒ the slot stays ⇒ red.</summary>
        [Fact]
        public void ADepartedStation_HasItsSlotDisposed()
        {
            Unit(Rifleman, ForceId.Friend);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman).Accepted);
            _w.Bus.Publish(new NodeDeparted { NodeId = (NodeId)StationA });
            _w.Bus.SwapBuffers();
            _proc.Execute(_w, 0.016f);
            Assert.Equal(0, _proc.SlotCount);
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));
            PumpUntil(() => _slotLog.Exists(s => !s.valid && s.slot.StationNodeId == StationA), "a dispose sample");
        }

        /// <summary>
        /// ⭐ CE-4270 ③ (the scripted full cycle's step 10) — a station that LEAVES has its answer (<c>DeployStatusTopic</c>, durable) deleted
        /// too, with a slot or without one (a refused station). 🔴 Red-proof: drop <c>DisposeAnswer</c> from the departure read ⇒ no dispose.
        /// </summary>
        [Fact]
        public void ADepartedStation_HasItsAnswerDeleted_WithOrWithoutASlot()
        {
            Unit(Rifleman, ForceId.Friend);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman).Accepted);
            Assert.False(Request(StationB, ForceId.Friend, Rifleman).Accepted);   // refused: an answer, no slot
            _w.Bus.Publish(new NodeDeparted { NodeId = (NodeId)StationA });
            _w.Bus.Publish(new NodeDeparted { NodeId = (NodeId)StationB });
            _w.Bus.SwapBuffers();
            _proc.Execute(_w, 0.016f);
            PumpUntil(() => _statusDisposed.Contains(StationA) && _statusDisposed.Contains(StationB), "both stations' answers deleted");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11027</c> S12-1 (Q114 A′) — a departed NODE frees EVERY station on it: three stations <c>Of(node, 0..2)</c> each hold a slot and an answer; <c>NodeDeparted(node)</c> disposes all three slots and
        /// all three answers, and a station of ANOTHER node keeps its slot. 🔴 Mutation: the departure compares the whole station with the node id ⇒ only station 0 goes.
        /// </summary>
        [Fact]
        public void CE11027_ADepartedNode_FreesEveryStationOnIt_SlotsAndAnswers()
        {
            const int node = 9;
            var seats = new[] { (int)Fdp.Core.StationId.Of((NodeId)node, 0), (int)Fdp.Core.StationId.Of((NodeId)node, 1), (int)Fdp.Core.StationId.Of((NodeId)node, 2) };
            for (int i = 0; i < seats.Length; i++) Unit(Rifleman + 10 + i, ForceId.Friend);
            Unit(Rifleman + 20, ForceId.Friend);
            for (int i = 0; i < seats.Length; i++) Assert.True(Request(seats[i], ForceId.Friend, Rifleman + 10 + i).Accepted);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman + 20).Accepted);
            Assert.Equal(4, _proc.SlotCount);

            _w.Bus.Publish(new NodeDeparted { NodeId = (NodeId)node });
            _w.Bus.SwapBuffers();
            _proc.Execute(_w, 0.016f);

            Assert.Equal(1, _proc.SlotCount);                                   // only StationA's remains
            Assert.True(_proc.TryGetSlot(StationA, out _, out _));
            foreach (int seat in seats) Assert.False(_proc.TryGetSlot(seat, out _, out _));
            PumpUntil(() => seats.All(seat => _statusDisposed.Contains(seat)), "the answers of all three stations deleted");
            Assert.DoesNotContain(StationA, _statusDisposed);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11027</c> S12-3 (Q114 E) — a station that LEAVES (<c>Leave</c> request): its slot is disposed, its durable answer deleted and a <c>ReleaseStationEvent</c> for it is published on the world bus at once; another
        /// station's slot stays. 🔴 Mutation: the leave frees the slot but publishes no <c>ReleaseStationEvent</c> ⇒ the event assertion fails.
        /// </summary>
        [Fact]
        public void CE11027_ALeavingStation_LosesItsSlotAndAnswer_AndTheReleaseIsPublished()
        {
            Unit(Rifleman, ForceId.Friend); Unit(Rifleman + 1, ForceId.Friend);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman).Accepted);
            Assert.True(Request(StationB, ForceId.Friend, Rifleman + 1).Accepted);
            Assert.Equal(2, _proc.SlotCount);

            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "leave", StationNodeId = StationA, Leave = true });
            PumpUntil(() => _proc.SlotCount == 1, "the slot freed");
            // the release is on the bus: published by the Execute that freed the slot (no swap since), readable after the next swap
            _w.Bus.SwapBuffers();
            var released = _w.Bus.Read<ReleaseStationEvent>().ToArray();
            Assert.Contains(released, e => e.StationNodeId == StationA);
            Assert.DoesNotContain(released, e => e.StationNodeId == StationB);
            Assert.False(_proc.TryGetSlot(StationA, out _, out _));
            Assert.True(_proc.TryGetSlot(StationB, out _, out _));
            PumpUntil(() => _statusDisposed.Contains(StationA) && _slotLog.Exists(s => !s.valid && s.slot.StationNodeId == StationA), "the answer and the slot disposed");
            Assert.DoesNotContain(StationB, _statusDisposed);
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));
            Assert.True(StationReservations.Of(_w).TryReservedFor(Rifleman + 1, out _));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11027</c> S12-3 (Q114 G) — two stations ask for a role with ONE place left in ONE frame: exactly one spawn happens, the other is refused <c>RoleFull</c> (the pending spawn counts against the Max, per role).
        /// 🔴 Mutation: <c>RoleFull</c> ignores the pending spawns ⇒ two spawns.
        /// </summary>
        [Fact]
        public void CE11027_TwoStationsAskForTheLastPlaceOfARole_InOneFrame_OneSpawnHappens()
        {
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 5f));
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 1);
            string a = Ask(StationA, ForceId.Friend, 300);
            string b = Ask(StationB, ForceId.Friend, 300);   // both written before the server runs a frame: both are read in ONE ReadRequests
            PumpUntil(() => _spawnCalls.Count >= 1, "a spawn");
            PumpUntil(() => _statuses.Exists(x => !x.Accepted), "the refusal");
            var refused = _statuses.Find(x => !x.Accepted);
            Assert.Equal("RoleFull", refused.Reason);
            Assert.Contains(refused.RequestId, new[] { a, b });
            Assert.Equal(1, _spawnCalls.Count);
            for (int i = 0; i < 3; i++) Tick();
            Assert.Equal(1, _spawnCalls.Count);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11027</c> S12-3 (Q114 H) — a LOAD (the world epoch moves) clears the server's tables: slots, answers, offers and pending spawns are forgotten and DISPOSED on the wire; a stale slot from before is gone, also from
        /// the reservations. 🔴 Mutation: no forgetting at <c>WorldEpoch.Moved</c> ⇒ the slot stays.
        /// </summary>
        [Fact]
        public void CE11027_ALoad_ClearsTheServersTables_AndDisposesThemOnTheWire()
        {
            var unit = Unit(Rifleman, ForceId.Friend);
            Assert.True(Request(StationA, ForceId.Friend, Rifleman).Accepted);
            PumpUntil(() => _offersSeen.ContainsKey(Rifleman), "the offer");
            Assert.Equal(1, _proc.SlotCount);

            Fdp.Toolkit.Replication.Services.WorldEpoch.Advance(_w);   // a load: the world was replaced
            PumpUntil(() => _proc.SlotCount == 0, "the slot forgotten");
            PumpUntil(() => _slotLog.Exists(s => !s.valid && s.slot.StationNodeId == StationA) && _statusDisposed.Contains(StationA), "the slot and the answer disposed on the wire");
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));
            Assert.False(_proc.TryGetSlot(StationA, out _, out _));
        }

        /// <summary>
        /// ⭐ <c>CE-11027</c> S12-3 (Q114 H) — while a REPLAY restores (<c>IReplayRestoreGated.IsReplayRestoring</c>) the server publishes no offer and no slot and takes no request; when it ends it offers again. 🔴 Mutation: the gate
        /// inverted ⇒ an offer is published during the replay (and none after).
        /// </summary>
        [Fact]
        public void CE11027_DuringAReplayRestore_NoOfferAndNoSlotIsPublished_AndAfterItTheServerOffersAgain()
        {
            bool replaying = true;
            _proc.IsReplayRestoring = () => replaying;
            Unit(Rifleman, ForceId.Friend);
            for (int i = 0; i < 6; i++) Tick();
            Assert.Empty(_offersSeen);
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "r", StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = Rifleman });
            for (int i = 0; i < 6; i++) Tick();
            Assert.Equal(0, _proc.SlotCount);                       // the request of a live Player is not taken against the recording
            Assert.Empty(_slotLog); Assert.Empty(_statuses);

            replaying = false;
            PumpUntil(() => _offersSeen.ContainsKey(Rifleman), "offers again after the replay");
            Assert.Equal(0, _proc.SlotCount);                       // and the dropped request stays dropped
        }

        /// <summary>An observer request (<c>Observe</c>) makes a Choosing slot of the side with no unit. ✅ Red-proof: the observe branch removed ⇒ the request is refused as no such unit ⇒ red.</summary>
        [Fact]
        public void AnObserveRequest_MakesAChoosingSlotWithNoUnit()
        {
            var status = Request(StationA, ForceId.Hostile, 0, observe: true);
            Assert.True(status.Accepted);
            Assert.True(_proc.TryGetSlot(StationA, out var state, out int unit)); Assert.Equal(PlayerSlotState.Choosing, state); Assert.Equal(0, unit);
            PumpUntil(() => _slotLog.Exists(s => s.valid && s.slot.State == (byte)PlayerSlotState.Choosing && s.slot.Side == (byte)ForceId.Hostile), "a Choosing slot sample");
        }

        // ── the reader ──────────────────────────────────────────────────────────────────────

        /// <summary>The slot reader FILLS <see cref="StationReservations"/> from the slot topic (Choosing ⇒ a side only, a unit slot ⇒ side + unit) and CLEARS it when the slot is disposed. A station's own
        /// writer plays the server here. ✅ Red-proof: the Remove on a not-alive sample removed ⇒ the reservation survives the dispose ⇒ red.</summary>
        [Fact]
        public void TheSlotReader_FillsAndClearsTheReservations()
        {
            var writer = SlotWriterPlayingTheServer();
            writer.Write(new PlayerSlotMessage { StationNodeId = StationA, Name = "x", Side = (byte)ForceId.Friend, State = (byte)PlayerSlotState.TakingControl, UnitNetId = Rifleman });
            writer.Write(new PlayerSlotMessage { StationNodeId = StationB, Name = "y", Side = (byte)ForceId.Hostile, State = (byte)PlayerSlotState.Choosing });
            var res = StationReservations.Of(_w);
            PumpUntil(() => res.Count == 2, "both slots");
            Assert.True(res.TryOf(StationA, out var a)); Assert.Equal(new StationReservations.Reservation(ForceId.Friend, Rifleman), a);
            Assert.True(res.TryOf(StationB, out var b)); Assert.Equal(new StationReservations.Reservation(ForceId.Hostile, 0), b);
            Assert.True(res.TryReservedFor(Rifleman, out int st)); Assert.Equal(StationA, st);

            writer.DisposeInstance(new PlayerSlotMessage { StationNodeId = StationA });
            PumpUntil(() => res.Count == 1, "the dispose");
            Assert.False(res.TryOf(StationA, out _));
            Assert.False(res.TryReservedFor(Rifleman, out _));
        }

        /// <summary>The election: the lowest node id that advertises the feature AND reports it ON serves; a candidate with a LOWER id stands this one down, one that reports it OFF does not. ✅ Red-proof: the
        /// <c>featureOn</c> test dropped ⇒ the OFF peer stands us down ⇒ red; the id comparison reversed ⇒ red.</summary>
        [Fact]
        public void OnlyTheLowestNodeWithTheFeatureOn_Serves()
        {
            var on = new HashSet<int> { 3 }; var supports = new HashSet<int> { 3, 4 };
            var e = new DeployServerElection(() => new[] { 3, 4, 9 }, (n, _) => supports.Contains(n), (n, _) => on.Contains(n));
            Assert.False(e.IsServer(9));    // 3 has it ON and is lower
            Assert.True(e.IsServer(3));     // nobody lower
            Assert.True(e.IsServer(2));
            on.Clear();                     // 3 now reports it OFF (advertises, does not serve)
            Assert.True(e.IsServer(9));
        }

        // ── ⭐ S2 — roles, spawn areas, death and respawn ─────────────────────────────────────────

        /// <summary>A request that names a ROLE makes ONE man through the creation path: at a point INSIDE a spawn area of the side, ≥ 3 m from anyone, on the ground (the area's own Z here — no terrain), facing the area's
        /// angle, as the person type of the role, named "&lt;role&gt; &lt;n&gt;" on the side — and the answer waits until he EXISTS (Accepted with HIS network id, the slot TakingControl on him). ✅ Red-proof: the answer sent
        /// at once (not waiting for the man) ⇒ no unit id ⇒ red; the clearance dropped ⇒ the blocker case red.</summary>
        [Fact]
        public void ARoleRequest_SpawnsAManInTheArea_ThenAnswersWithHisNetId()
        {
            Area(ForceId.Friend, 90f, new Vector3(100f, 200f, 5f));
            var blocker = _w.CreateEntity(); _w.AddComponent(blocker, new SimTransform { Position = new Vector3(100f, 200f, 0f), Rotation = Quaternion.Identity });
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 4);

            string id = Ask(StationA, ForceId.Friend, 300);
            PumpUntil(() => _spawnCalls.Count == 1, "the spawn request");
            var call = _spawnCalls[0];
            Assert.Equal(2002L, call.Tkb);
            Assert.InRange(call.At.Position.X, 80f, 120f); Assert.InRange(call.At.Position.Y, 180f, 220f);
            Assert.True(Vector2.Distance(new Vector2(call.At.Position.X, call.At.Position.Y), new Vector2(100f, 200f)) >= 3f, "3 m clear of the blocker");
            Assert.Equal(5f, call.At.Position.Z);
            Assert.Equal(90f, 2f * MathF.Atan2(call.At.Rotation.Z, call.At.Rotation.W) * 180f / MathF.PI, 1);   // facing the area's angle, about Z
            var info = (EntityInfo)call.Components.First(x => x is EntityInfo);
            Assert.Equal("Rifleman 1", info.Name.ToString()); Assert.Equal(ForceId.Friend, info.ForceId);
            Assert.DoesNotContain(_statuses, st => st.RequestId == id);   // not answered before the man exists
            Assert.True(_proc.TryGetSlot(StationA, out _, out _) == false);

            Materialise(0);
            var status = Answer(id);
            Assert.True(status.Accepted, status.Reason); Assert.Equal(200, status.UnitNetId);
            Assert.True(_proc.TryGetSlot(StationA, out var state, out int unit)); Assert.Equal(PlayerSlotState.TakingControl, state); Assert.Equal(200, unit);
        }

        /// <summary>A role whose Max is reached is refused <c>RoleFull</c> (alive men this server made for it); a role of the OTHER side is refused <c>WrongSide</c>; a side with no spawn area is refused
        /// "no spawn area for &lt;side&gt;" — nothing is spawned in any of them. ✅ Red-proof: the Max comparison dropped ⇒ the second man is made ⇒ red.</summary>
        [Fact]
        public void ARoleThatIsFull_AWrongSide_OrASideWithNoArea_IsRefused_AndNothingIsSpawned()
        {
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 5f));
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 1);
            RoleEntity(301, ForceId.Hostile, 2003, "Insurgent", 0);
            RoleEntity(302, ForceId.Friend, 2004, "Grenadier", 0);

            string first = Ask(StationA, ForceId.Friend, 300);
            PumpUntil(() => _spawnCalls.Count == 1, "the first spawn");
            Materialise(0);
            Assert.True(Answer(first).Accepted);

            var full = Answer(Ask(StationB, ForceId.Friend, 300));
            Assert.False(full.Accepted); Assert.Equal("RoleFull", full.Reason);
            var wrong = Answer(Ask(StationB, ForceId.Friend, 301));
            Assert.False(wrong.Accepted); Assert.Equal("WrongSide", wrong.Reason);
            Assert.Equal(1, _spawnCalls.Count);

            var noArea = Answer(Ask(StationB, ForceId.Hostile, 301 ));   // a Hostile role, Friend-only areas
            Assert.False(noArea.Accepted); Assert.Equal("no spawn area for Hostile", noArea.Reason);
            Assert.Equal(1, _spawnCalls.Count);
        }

        /// <summary>A spawn whose man never appears is refused "spawn timed out" after 10 s. ✅ Red-proof: the deadline check dropped ⇒ it waits forever ⇒ red.</summary>
        [Fact]
        public void ASpawnThatNeverArrives_IsRefusedAfter10Seconds()
        {
            Area(ForceId.Friend, 0f, new Vector3(0f, 0f, 0f));
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 0);
            var status = Answer(Ask(StationA, ForceId.Friend, 300));
            Assert.False(status.Accepted); Assert.Equal(DeployProcessorSystem.SpawnTimedOut, status.Reason);
            Assert.Equal(1, _spawnCalls.Count);
        }

        /// <summary>With NO Deploy Role declared on a side, the server offers ONE implicit role per person TKB type present on it (id <c>-(type)</c>, unlimited, Kind Role) — and a request for it spawns that type; a side that
        /// DECLARES roles offers those only (Kind Role, its entity id, Count alive / Max). ✅ Red-proof: the declared-side test dropped ⇒ the implicit offer shows beside a declared role ⇒ red.</summary>
        [Fact]
        public void ImplicitRoles_AreOfferedWhenNoneDeclared_AndDeclaredRolesCarryTheirCountAndMax()
        {
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f));
            var man = _w.CreateEntity();
            _w.AddComponent(man, new TkbIdentity { TkbType = (TkbTypeId)2002L });
            _w.AddComponent(man, new EntityInfo { Name = new FixedString64("Joe"), ForceId = ForceId.Friend });
            _w.AddComponent(man, new Locomotion { Class = LocomotionClass.Pedestrian });
            _w.AddComponent(man, new SimTransform { Position = new Vector3(500f, 500f, 0f), Rotation = Quaternion.Identity });

            PumpUntil(() => _offersSeen.ContainsKey(-2002), "the implicit offer");
            var o = _offersSeen[-2002];
            Assert.Equal((byte)DeployOfferKind.Role, o.Kind); Assert.Equal((byte)ForceId.Friend, o.Side); Assert.Equal(0, o.Max);
            string id = Ask(StationA, ForceId.Friend, -2002);
            PumpUntil(() => _spawnCalls.Count == 1, "the implicit role's spawn");
            Assert.Equal(2002L, _spawnCalls[0].Tkb);
            Materialise(0); Assert.True(Answer(id).Accepted);

            RoleEntity(300, ForceId.Friend, 2004, "Grenadier", 3);   // now the side DECLARES a role: the implicit offer goes
            PumpUntil(() => !_offersSeen.ContainsKey(-2002) && _offersSeen.ContainsKey(300), "the declared offer replaces the implicit one");
            Assert.Equal(3, _offersSeen[300].Max); Assert.Equal(0, _offersSeen[300].Count);
        }

        private Entity Playing(int station, ForceId side, int netId)
        {
            var unit = Unit(netId, side);
            Assert.True(Request(station, side, netId).Accepted);
            Hold(unit, station);
            PumpUntil(() => _proc.TryGetSlot(station, out var st, out _) && st == PlayerSlotState.Playing, "Playing");
            return unit;
        }

        /// <summary>
        /// ⭐ CE-11102 — the slot FOLLOWS the station inside one deployment only: a Playing slot whose unit the station no longer holds is released (Choosing, no unit) when the station holds NOTHING, and ALSO when it holds a unit
        /// it did not hold at the last tick (a different unit is another matter - a new deploy goes through a request). (The follow itself - the man who gets out of the vehicle he was seated in - is railed with the vehicle on the
        /// gateway's real-rig <c>PlayerStationDeployTests</c>.) 🔴 Mutation: the follow taking ANY held unit ⇒ the second row stays Playing on the stranger.
        /// </summary>
        [Fact]
        public void ThePlayingSlot_IsReleased_WhenTheStationHoldsNothingOrAUnitItDidNotHold()
        {
            var unit = Playing(StationA, ForceId.Friend, Rifleman);
            _w.RemoveComponent<PossessedBy>(unit);                                   // Esc: nothing held
            Tick();
            Assert.True(_proc.TryGetSlot(StationA, out var st, out int u)); Assert.Equal((PlayerSlotState.Choosing, 0), (st, u));

            var first = Playing(StationA, ForceId.Friend, 101);
            var stranger = Unit(102, ForceId.Friend);
            _w.RemoveComponent<PossessedBy>(first);                                  // he took another unit the same moment (a menu possess): not a get-out, not followed
            Hold(stranger, StationA);
            Tick();
            Assert.True(_proc.TryGetSlot(StationA, out st, out u)); Assert.Equal((PlayerSlotState.Choosing, 0), (st, u));
        }

        /// <summary>Death (§10.2): a Playing slot whose unit dies becomes Dead with <c>RespawnAtSim = now + 10 s</c> (no GameplaySettings ⇒ 10), the reservation drops to the side only; at that sim time it is Choosing again and the
        /// unit's seat is free for another station. ✅ Red-proof: the death check dropped ⇒ it stays Playing ⇒ red; the respawn comparison dropped ⇒ it stays Dead ⇒ red.</summary>
        [Fact]
        public void ADeadUnit_MakesTheSlotDead_ThenChoosingAtTheRespawnTime()
        {
            var unit = Playing(StationA, ForceId.Friend, Rifleman);
            _w.GetComponentRW<Health>(unit).Current = 0f;
            Tick();
            Assert.True(_proc.TryGetSlot(StationA, out var st, out _)); Assert.Equal(PlayerSlotState.Dead, st);
            var dead = LastSlot(StationA, x => x.State == (byte)PlayerSlotState.Dead);
            Assert.Equal(110.0, dead.RespawnAtSim, 3);
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));   // the dead man is no claim

            SetTime(109.5); Tick();
            Assert.True(_proc.TryGetSlot(StationA, out st, out _)); Assert.Equal(PlayerSlotState.Dead, st);
            SetTime(110.0); Tick();
            Assert.True(_proc.TryGetSlot(StationA, out st, out int u)); Assert.Equal(PlayerSlotState.Choosing, st); Assert.Equal(0, u);
            Assert.True(StationReservations.Of(_w).TryOf(StationA, out var r)); Assert.Equal(ForceId.Friend, r.Side);   // its side stays
        }

        /// <summary>The delay is <c>GameplaySettings.RespawnDelaySeconds</c> of the World Environment: 4 ⇒ <c>RespawnAtSim = now + 4</c>; 0 ⇒ the slot stays Dead for good (RespawnAtSim 0 = never). ✅ Red-proof: the settings
        /// ignored ⇒ 10 s ⇒ the first assertion red.</summary>
        [Fact]
        public void TheRespawnDelayComesFromTheWorldEnvironment_AndZeroMeansDeadForGood()
        {
            var env = _w.CreateEntity(); _w.AddComponent(env, new GameplaySettings { RespawnDelaySeconds = 4f });
            var unit = Playing(StationA, ForceId.Friend, Rifleman);
            _w.GetComponentRW<Health>(unit).Current = 0f; Tick();
            Assert.Equal(104.0, LastSlot(StationA, x => x.State == (byte)PlayerSlotState.Dead).RespawnAtSim, 3);
            SetTime(104.0); Tick();
            Assert.True(_proc.TryGetSlot(StationA, out var st, out _)); Assert.Equal(PlayerSlotState.Choosing, st);

            _w.GetComponentRW<GameplaySettings>(env).RespawnDelaySeconds = 0f;
            var second = Playing(StationA, ForceId.Friend, 102);
            _w.GetComponentRW<Health>(second).Current = 0f; Tick();
            Assert.Equal(0.0, LastSlot(StationA, x => x.State == (byte)PlayerSlotState.Dead && x.UnitNetId == 102).RespawnAtSim);
            SetTime(1000.0); Tick(); Tick();
            Assert.True(_proc.TryGetSlot(StationA, out st, out _)); Assert.Equal(PlayerSlotState.Dead, st);   // for good
        }

        /// <summary>The station RELEASING its unit (no longer <c>PossessedBy</c> it) sends the Playing slot back to Choosing and frees the reservation — §9.4's open gap. ✅ Red-proof: the release check dropped ⇒ it stays Playing ⇒ red.</summary>
        [Fact]
        public void AReleasedUnit_SendsThePlayingSlotBackToChoosing_AndFreesTheUnit()
        {
            var unit = Playing(StationA, ForceId.Friend, Rifleman);
            _w.RemoveComponent<PossessedBy>(unit); Tick();
            Assert.True(_proc.TryGetSlot(StationA, out var st, out int u)); Assert.Equal(PlayerSlotState.Choosing, st); Assert.Equal(0, u);
            Assert.False(StationReservations.Of(_w).TryReservedFor(Rifleman, out _));
            Assert.True(Request(StationB, ForceId.Friend, Rifleman).Accepted);   // free for another station
        }

        /// <summary>HOT PATH (R-2084): a steady server frame with slots in Playing allocates nothing — measured on this thread across 200 frames (the 1 s cadences do not fire: the wall clock stands still). ✅ Red-proof: a
        /// per-frame <c>new</c>/LINQ in <c>Progress</c> ⇒ red.</summary>
        [Fact]
        public void ASteadyFrame_WithPlayingSlots_AllocatesNothing()
        {
            Playing(StationA, ForceId.Friend, Rifleman);
            for (int i = 0; i < 50; i++) { _proc.Execute(_w, 0.016f); }   // warm-up (JIT, DDS take buffers)
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) _proc.Execute(_w, 0.016f);
            long used = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(used == 0, $"a steady frame allocated {used} bytes over 200 frames");
        }

        // ── ⭐ S3 — kits and the chosen spawn area ────────────────────────────────────────────────

        /// <summary>A KIT spawns ITS person type (kit 1 ⇒ Kit1Tkb) yet the man is named after the ROLE ("Rifleman 1", the kit label is not in it); an unset kit (2) and an out-of-range one (5) are refused <c>NoSuchKit</c>;
        /// kits SHARE the role's Max — kit 1 then kit 0 on a max-1 role ⇒ the second is <c>RoleFull</c>. ✅ Red-proof: the kit ignored (always the role's own type) ⇒ the Tkb assertion red; the unset-kit check dropped ⇒ red;
        /// the Max counted per kit ⇒ the RoleFull assertion red.</summary>
        [Fact]
        public void AKitSpawnsItsOwnPersonType_AnUnsetKitIsRefused_AndKitsShareTheRolesMax()
        {
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 5f));
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 1, kit1: 2004, kit1Name: "Grenadier");

            Assert.Equal("NoSuchKit", Answer(Ask(StationB, ForceId.Friend, 300, kit: 2)).Reason);
            Assert.Equal("NoSuchKit", Answer(Ask(StationB, ForceId.Friend, 300, kit: 5)).Reason);
            Assert.Empty(_spawnCalls);

            string id = Ask(StationA, ForceId.Friend, 300, kit: 1);
            PumpUntil(() => _spawnCalls.Count == 1, "the kit's spawn");
            Assert.Equal(2004L, _spawnCalls[0].Tkb);
            Assert.Equal("Rifleman 1", ((EntityInfo)_spawnCalls[0].Components.First(x => x is EntityInfo)).Name.ToString());
            Materialise(0); Assert.True(Answer(id).Accepted);

            var full = Answer(Ask(StationB, ForceId.Friend, 300, kit: 0));   // the role's own kit: the SAME role, already at its max of 1
            Assert.False(full.Accepted); Assert.Equal("RoleFull", full.Reason);
        }

        /// <summary>A request that NAMES an area spawns the man inside THAT area only (two areas of the side, far apart — asserted for each in turn); another side's area ⇒ <c>WrongSide</c>; an entity that is not a spawn area, or an
        /// unknown id ⇒ <c>NoSuchArea</c>; 0 ⇒ some area of the side. ✅ Red-proof: the named area ignored ⇒ the "which" assertions red; the side check dropped ⇒ the WrongSide case red.</summary>
        [Fact]
        public void ANamedArea_IsTheOnlyOneUsed_WithItsRefusals()
        {
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400, name: "North gate");
            Area(ForceId.Friend, 0f, new Vector3(1000f, 2000f, 0f), netId: 401, name: "Church");
            Area(ForceId.Hostile, 0f, new Vector3(5000f, 5000f, 0f), netId: 402, name: "Enemy camp");
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 0);

            int call = 0;
            foreach (var (areaId, cx, cy) in new[] { (400, 100f, 200f), (401, 1000f, 2000f), (400, 100f, 200f) })
            {
                Ask(StationA, ForceId.Friend, 300, areaNetId: areaId);
                PumpUntil(() => _spawnCalls.Count == call + 1, "a spawn in the named area");
                var p = _spawnCalls[call].At.Position;
                Assert.InRange(p.X, cx - 20f, cx + 20f); Assert.InRange(p.Y, cy - 20f, cy + 20f);
                call++;
            }
            Assert.Equal("WrongSide", Answer(Ask(StationB, ForceId.Friend, 300, areaNetId: 402)).Reason);
            Assert.Equal("NoSuchArea", Answer(Ask(StationB, ForceId.Friend, 300, areaNetId: 300)).Reason);   // the ROLE entity is no area
            Assert.Equal("NoSuchArea", Answer(Ask(StationB, ForceId.Friend, 300, areaNetId: 9999)).Reason);
            Assert.Equal(3, _spawnCalls.Count);

            Ask(StationB, ForceId.Friend, 300, areaNetId: 0);                                                 // any area of the side
            PumpUntil(() => _spawnCalls.Count == 4, "a spawn in any area");
            var any = _spawnCalls[3].At.Position;
            Assert.True((Math.Abs(any.X - 100f) <= 20f && Math.Abs(any.Y - 200f) <= 20f) || (Math.Abs(any.X - 1000f) <= 20f && Math.Abs(any.Y - 2000f) <= 20f));
        }

        private Entity SpawnPointEntity(int netId, ForceId side, Vector3 at, float facing, string name, int role = 0)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new NetworkIdentity { Value = netId }); _map.Register(netId, e);
            _w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side });
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SpawnArea { Side = side, FacingDeg = facing, Mode = SpawnAreaMode.Point, Role = new Fdp.Toolkit.Replication.EntityRef(role) });
            return e;
        }

        /// <summary>
        /// ⭐ CE-4728 (training stations §19 TST-1) — a request naming a spawn POINT spawns the man EXACTLY there, facing the point; two lanes a metre apart both serve; a second
        /// station asking for a point whose man still stands on it is refused <c>SpawnTaken</c> naming him (only that request: the first man is untouched); once he walks off
        /// the point is free again; a point that accepts another role refuses <c>SpawnRefusesRole</c>.
        /// 🔴 Mutations: the point taking the area pick ⇒ NoSuchArea (no outline); the hold check dropped ⇒ the SpawnTaken assert red; the 3 m crowd rule used ⇒ lane 2 refused.
        /// </summary>
        [Fact]
        public void ANamedSpawnPoint_IsExact_HeldByItsMan_AndTwoLanesDoNotRefuseEachOther()
        {
            RoleEntity(300, ForceId.Friend, 2002, "Trainee", 0);
            RoleEntity(301, ForceId.Friend, 2002, "Gunner", 0);
            SpawnPointEntity(410, ForceId.Friend, new Vector3(214f, -88f, 3f), 90f, "Lane1FP");
            SpawnPointEntity(411, ForceId.Friend, new Vector3(215f, -88f, 3f), 90f, "Lane2FP");
            SpawnPointEntity(412, ForceId.Friend, new Vector3(300f, 0f, 3f), 0f, "Alpha2", role: 301);

            var a = Ask(StationA, ForceId.Friend, 300, areaNetId: 410);
            PumpUntil(() => _spawnCalls.Count == 1, "the spawn at lane 1's point");
            { var q = _spawnCalls[0].At.Position; Assert.Equal((214.0, -88.0, 3.0), ((double)q.X, (double)q.Y, (double)q.Z)); }
            float yaw = 2f * MathF.Atan2(_spawnCalls[0].At.Rotation.Z, _spawnCalls[0].At.Rotation.W) * 180f / MathF.PI;
            Assert.Equal(90f, yaw, 2);
            var manA = Materialise(0);
            Assert.True(Answer(a).Accepted);

            var lane2 = Ask(StationB, ForceId.Friend, 300, areaNetId: 411);   // a metre away: never the 3 m crowd rule
            PumpUntil(() => _spawnCalls.Count == 2, "the spawn at lane 2's point");
            { var q = _spawnCalls[1].At.Position; Assert.Equal((215.0, -88.0, 3.0), ((double)q.X, (double)q.Y, (double)q.Z)); }
            Materialise(1);
            Assert.True(Answer(lane2).Accepted);

            var taken = Answer(Ask(StationB, ForceId.Friend, 300, areaNetId: 410));
            Assert.False(taken.Accepted);
            Assert.StartsWith(SpawnPoints.SpawnTaken, taken.Reason);
            Assert.Contains("Trainee 1", taken.Reason);   // the reason names the man who holds it
            Assert.Equal(2, _spawnCalls.Count);
            Assert.True(_w.IsAlive(manA));

            var walked = _w.GetComponentRO<SimTransform>(manA); walked.Position += new Vector3(0f, 5f, 0f); _w.SetComponent(manA, walked);
            Ask(StationB, ForceId.Friend, 300, areaNetId: 410);
            PumpUntil(() => _spawnCalls.Count == 3, "lane 1's point is free once its man walked off");

            var role = Answer(Ask(StationB, ForceId.Friend, 300, areaNetId: 412));
            Assert.False(role.Accepted);
            Assert.StartsWith(SpawnPoints.SpawnRefusesRole, role.Reason);
        }

        // ── ⭐ CE-4732 (training stations §19 TST-4 / TST-7 / TST-8) — trainee requests ──

        private string CheckIn(string militaryId, string station)
        {
            var r = _training.CheckInAsync(new Hrot.Training.Contracts.CheckInRequest(Guid.NewGuid().ToString("N"), station, militaryId, null, Array.Empty<string>(), null,
                Hrot.Training.Contracts.CheckInMode.SelfTraining)).Result;
            Assert.True(r.Ok, r.Refusal?.Message);
            return r.Value!.CheckIn;
        }

        private string AskAsTrainee(int station, int unitNetId, string trainee, string checkIn, int areaNetId = 0, string? requestId = null)
        {
            string id = requestId ?? Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = station, Side = (byte)ForceId.Friend, UnitNetId = unitNetId,
                AreaNetId = areaNetId, Trainee = trainee, CheckIn = checkIn });
            return id;
        }

        /// <summary>
        /// ⭐ TST-8 + TST-4 (`tr-checkin-spawn` ②): a trainee's request for a check-in the service confirms OPEN AT THIS STATION spawns his man through the one role
        /// path, with <see cref="TraineeOf"/> {his key, the check-in, the spawn point's site} in his CREATION components; the server asked the service once
        /// (<c>ValidateCheckIn ci-… @lane-1</c>). 🔴 Mutation: TraineeOf not added to the comps ⇒ red.
        /// </summary>
        [Fact]
        public void ATraineesRequest_ForAnOpenCheckIn_SpawnsHim_WithTraineeOfStampedAtCreation()
        {
            RoleEntity(300, ForceId.Friend, 2002, "Trainee", 0);
            var range = Unit(990, ForceId.Friend, "Range 1");   // stands in for the training site (any entity with a network id)
            var point = SpawnPointEntity(410, ForceId.Friend, new Vector3(214f, -88f, 3f), 90f, "Lane1FP");
            var sp = _w.GetComponentRO<SpawnArea>(point); sp.Site = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(990)); _w.SetComponent(point, sp);
            string ci = CheckIn("CZ-1", "lane-1");

            var id = AskAsTrainee(StationA, 300, "7f3c", ci, areaNetId: 410);
            PumpUntil(() => _spawnCalls.Count == 1, "his man is spawned");
            var stamp = (TraineeOf)_spawnCalls[0].Components.First(c => c is TraineeOf);
            Assert.Equal(("7f3c", ci, 990), (stamp.TraineeKey.ToString(), stamp.CheckIn.ToString(), stamp.Site.NetworkId));
            Materialise(0);
            Assert.True(Answer(id).Accepted);
            Assert.Contains($"ValidateCheckIn {ci} @lane-1", _training.Calls);
        }

        /// <summary>
        /// ⭐ TST-8 (`tr-checkin-unauthenticated`): a trainee request with NO check-in, an unknown one, one OPEN AT ANOTHER STATION, or one that is another trainee's
        /// is refused <c>NoCheckIn</c> and no man is spawned. 🔴 Mutation: the trainee-key comparison dropped ⇒ the borrowed check-in spawns ⇒ red.
        /// </summary>
        [Fact]
        public void ATraineesRequest_WithoutAnOpenCheckInHere_IsRefusedNoCheckIn_AndSpawnsNothing()
        {
            RoleEntity(300, ForceId.Friend, 2002, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ciB = CheckIn("CZ-1", "lane-2");                      // open at lane-2, not lane-1
            foreach (var (checkIn, trainee) in new[] { ("", "7f3c"), ("ci-9999", "7f3c"), (ciB, "7f3c") })
            {
                var answer = Answer(AskAsTrainee(StationA, 300, trainee, checkIn));
                Assert.False(answer.Accepted);
                Assert.StartsWith(DeployProcessorSystem.NoCheckIn, answer.Reason);
            }
            var other = Answer(AskAsTrainee(StationB, 300, "9a11", ciB));   // the right station, another trainee's check-in
            Assert.False(other.Accepted);
            Assert.StartsWith(DeployProcessorSystem.NoCheckIn, other.Reason);
            Assert.Empty(_spawnCalls);
        }

        /// <summary>
        /// ⭐ TST-7 (`tr-checkin-retry`): the SAME request sent twice (same station, same RequestId) spawns ONE man and the second answer repeats the first; a NEW
        /// request from a station that already holds a man is refused <c>AlreadyDeployed</c>. A game request is untouched by all of it. 🔴 Mutation: the retry
        /// ledger dropped ⇒ two spawns ⇒ red.
        /// </summary>
        [Fact]
        public void ATraineesRetry_RepeatsTheAnswer_AndASecondManIsRefused()
        {
            RoleEntity(300, ForceId.Friend, 2002, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            AskAsTrainee(StationA, 300, "7f3c", ci, requestId: "dr-1");
            PumpUntil(() => _spawnCalls.Count == 1, "his man is spawned");
            Materialise(0);
            var first = Answer("dr-1");
            Assert.True(first.Accepted);
            int answers = _statuses.Count;
            AskAsTrainee(StationA, 300, "7f3c", ci, requestId: "dr-1");   // the retry
            PumpUntil(() => _statuses.Count > answers, "the retry is answered");
            var again = _statuses[^1];
            Assert.Equal(("dr-1", true, first.UnitNetId), (again.RequestId, again.Accepted, again.UnitNetId));
            Assert.Single(_spawnCalls);

            var second = Answer(AskAsTrainee(StationA, 300, "7f3c", ci));   // a NEW request while his man lives
            Assert.False(second.Accepted);
            Assert.StartsWith(DeployProcessorSystem.AlreadyDeployed, second.Reason);
            Assert.Single(_spawnCalls);
        }

        /// <summary>
        /// ⭐ CE-4733 (TST-6, `tr-checkout-despawn` / `tr-game-leave-unchanged`): a TRAINING leave (it carries the trainee) DESPAWNS the man made for him; a game
        /// player's leave keeps him (released, today's rule); ⭐ and the check-out drops the cached validation of his check-in (E-68). 🔴 Mutations: the trainee despawn dropped ⇒ his
        /// man lives on ⇒ red; ForgetTraining keeping the station's confirmed check-ins ⇒ the closed check-in spawns him again ⇒ red.
        /// </summary>
        [Fact]
        public void ATraineesCheckOut_DespawnsHisMan_AGamePlayersLeaveKeepsHis()
        {
            RoleEntity(300, ForceId.Friend, 2002, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            var id = AskAsTrainee(StationA, 300, "7f3c", ci);
            PumpUntil(() => _spawnCalls.Count == 1, "his man is spawned");
            var man = Materialise(0);
            Assert.True(Answer(id).Accepted);

            var game = Unit(Rifleman, ForceId.Friend, "Rifleman 1");      // a game player at station B
            Assert.True(Request(StationB, ForceId.Friend, Rifleman).Accepted);

            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "out-1", StationNodeId = StationA, Leave = true, Trainee = "7f3c", CheckIn = ci });
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "out-2", StationNodeId = StationB, Leave = true });
            PumpUntil(() => !_w.IsAlive(man), "the trainee's man is despawned at his check-out");
            Assert.Contains(_closed, c => c.Man == man && c.Alive && c.Reason == "left");   // ⭐ CE-4776 (§43) — a check-out closes his evaluation "left" while he lives (was: none, before the episode path — red at base since fa82b9640, fixed with CE-3510)
            for (int i = 0; i < 5; i++) Tick();
            Assert.True(_w.IsAlive(game), "a game player's leave releases his man, never despawns him");

            // ⭐ E-68 (R-4304) — the check-out also drops the server's cached validation of that check-in (every Leave → ForgetTraining(station)): the service has
            //   closed it, so a request naming it again is asked afresh and refused
            Assert.True(_training.CheckOutAsync(ci, "done").Result.Ok);
            var reused = Answer(AskAsTrainee(StationA, 300, "7f3c", ci));
            Assert.False(reused.Accepted);
            Assert.StartsWith(DeployProcessorSystem.NoCheckIn, reused.Reason);
            Assert.Single(_spawnCalls.Where(c => c.Tkb == 2002 && c.Components.Any(x => x is Hrot.Common.TraineeOf)));
        }

        /// <summary>
        /// ⭐ CE-4733 (TST-15, `tr-station-lost`): a trainee's STATION departs (<c>NodeDeparted</c>) ⇒ his man is despawned and the service is told
        /// (<c>ReportDeparture ci-… stationLost</c> — it frees his replicas then, never while the station lives). 🔴 Mutation: the departure loop dropped ⇒ red.
        /// </summary>
        [Fact]
        public void ATraineesStationLost_DespawnsHisMan_AndReportsTheDeparture()
        {
            RoleEntity(300, ForceId.Friend, 2002, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            var id = AskAsTrainee(StationA, 300, "7f3c", ci);
            PumpUntil(() => _spawnCalls.Count == 1, "his man is spawned");
            var man = Materialise(0);
            Assert.True(Answer(id).Accepted);
            Assert.DoesNotContain(_training.Calls, c => c.StartsWith("ReportDeparture"));   // never while the station lives

            _w.Bus.Publish(new NodeDeparted { NodeId = (NodeId)StationA });
            _w.Bus.SwapBuffers();
            _proc.Execute(_w, 0.016f);
            Assert.False(_w.IsAlive(man));
            Assert.Contains($"ReportDeparture {ci} {DeployProcessorSystem.StationLost}", _training.Calls);
            // ⭐ TST-15 (data-and-rules §28) — his evaluation instance was closed "station lost" while he still lived (🔴 Mutation: the close dropped ⇒ red)
            Assert.Contains(_closed, c => c.Man == man && c.Alive && c.Reason == "station lost");
        }

        /// <summary>
        /// ⭐ CE-4734 (TST-3, E-30, `tr-device-equip-at-spawn` ①②): a trainee's request with two devices makes the man AND both devices in the same batch — each
        /// device pre-allocated by the spawner, boarded into HIS kit (<c>PresetSeatIntent</c> naming his id, kit seats 4 and 5), the replica's id on it as
        /// <c>ReplicaOf</c> — and the answer waits until the man and EVERY device exist, carrying their ids in the request's order. 🔴 Mutation: the answer not
        /// waiting for the devices ⇒ accepted with the devices missing ⇒ red.
        /// </summary>
        [Fact]
        public void ATraineesDevices_AreMadeWithHim_InHisKit_AndTheAnswerWaitsForThemAll()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            string id = Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V01", Seat = -1 }, new() { TkbType = TkbEntityTypes.Device_LaserRangefinder, Replica = "", Seat = -1 } } });
            PumpUntil(() => _spawnCalls.Count == 3, "the man and his two devices");
            Assert.Equal(TkbEntityTypes.Infantry_Rifleman, _spawnCalls[0].Tkb);
            int man = _spawnCalls[0].NetId;
            var seat1 = (PresetSeatIntent)_spawnCalls[1].Components.First(c => c is PresetSeatIntent);
            var seat2 = (PresetSeatIntent)_spawnCalls[2].Components.First(c => c is PresetSeatIntent);
            Assert.Equal((man, (byte)4, man, (byte)5), (seat1.HostNetworkId, seat1.Seat, seat2.HostNetworkId, seat2.Seat));
            Assert.Equal("B-V01", ((Fdp.Toolkit.Behavior.Devices.ReplicaOf)_spawnCalls[1].Components.First(c => c is Fdp.Toolkit.Behavior.Devices.ReplicaOf)).ReplicaId.ToString());
            Assert.DoesNotContain(_spawnCalls[2].Components, c => c is Fdp.Toolkit.Behavior.Devices.ReplicaOf);

            Materialise(0);
            for (int i = 0; i < 5; i++) Tick();
            Assert.DoesNotContain(_statuses, s => s.RequestId == id);   // the man alone is not the answer (E-30)
            Materialise(1); Materialise(2);
            var answer = Answer(id);
            Assert.True(answer.Accepted, answer.Reason);
            Assert.Equal(new[] { _spawnCalls[1].NetId, _spawnCalls[2].NetId }, answer.DeviceNetIds);
        }

        /// <summary>
        /// ⭐ CE-4792 (DESIGN_Scenario_Regression.md §10-3) — a trainee's man and the devices made with him carry identities DERIVED from his check-in (ED-2's rule),
        /// never the creation point's random mint: the man is <c>Derive(nil, "trainee-man:&lt;check-in&gt;:1")</c>, each device <c>Derive(man, "device:&lt;i&gt;")</c> ⇒ the same
        /// check-in gives the same identities in every run (a run after a review compares with the straight run). 🔴 Mutation: the man's EntityGuid not added ⇒ red.
        /// </summary>
        [Fact]
        public void CE4792_ATraineesManAndHisDevices_CarryIdentitiesDerivedFromHisCheckIn()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = Guid.NewGuid().ToString("N"), StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V01", Seat = -1 }, new() { TkbType = TkbEntityTypes.Device_LaserRangefinder, Replica = "", Seat = -1 } } });
            PumpUntil(() => _spawnCalls.Count == 3, "the man and his two devices");
            Guid GuidOf(int call) => ((Fdp.Toolkit.Scenario.EntityGuid)_spawnCalls[call].Components.First(c => c is Fdp.Toolkit.Scenario.EntityGuid)).Value;
            var man = Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(Guid.Empty, "trainee-man:" + ci + ":1");
            Assert.Equal(man, GuidOf(0));
            Assert.Equal(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(man, "device:0"), GuidOf(1));
            Assert.Equal(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(man, "device:1"), GuidOf(2));
        }

        /// <summary>
        /// ⭐⭐ CE-4737 (training stations §23 LK-2) — a request whose devices NAME each other (<c>LinkTo</c> on both ends) is made in ONE batch with each end's
        /// <c>DeviceLinks</c> already naming the OTHER's pre-allocated id (never a later edit): the rangefinder's Peer0 is the binoculars' id and the binoculars' is the
        /// rangefinder's; a device with no link (−1) gets no <c>DeviceLinks</c>; a one-sided or unset name (a struct nobody filled reads 0) is no link. 🔴 Mutation: the DeviceLinks write dropped from the batch ⇒ red.
        /// </summary>
        [Fact]
        public void ALinkedPairOfDevices_IsMadeWithItsLinksOnBothEnds_InTheOneBatch()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            string id = Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage>
                {
                    new() { TkbType = TkbEntityTypes.Device_LaserRangefinder, Replica = "RF-V01", Seat = -1, LinkTo = 1, LinkTo2 = -1 },
                    new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V01", Seat = -1, LinkTo = 0, LinkTo2 = -1 },
                    new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V02", Seat = -1, LinkTo = -1, LinkTo2 = -1 },
                    new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V03", Seat = -1, LinkTo = 0, LinkTo2 = -1 },   // names device 0, which does not name it back: ONE-SIDED
                } });
            PumpUntil(() => _spawnCalls.Count == 5, "the man and his four devices");
            Fdp.Toolkit.Behavior.Devices.DeviceLinks? LinksOf(int call) => _spawnCalls[call].Components.OfType<Fdp.Toolkit.Behavior.Devices.DeviceLinks>().Cast<Fdp.Toolkit.Behavior.Devices.DeviceLinks?>().FirstOrDefault();
            int rf = _spawnCalls[1].NetId, bin = _spawnCalls[2].NetId, loose = _spawnCalls[3].NetId;
            Assert.All(new[] { rf, bin, loose }, n => Assert.True(n >= 900, "the devices' ids were pre-allocated by the server"));
            Assert.Equal(bin, LinksOf(1)!.Value.Peer0.Ref.NetworkId);    // the rangefinder sends to the binoculars
            Assert.Equal(rf, LinksOf(2)!.Value.Peer0.Ref.NetworkId);     // and the binoculars to the rangefinder, both from their creation
            Assert.True(LinksOf(1)!.Value.Peer1.IsNone && LinksOf(2)!.Value.Peer1.IsNone);
            Assert.Null(LinksOf(3));                                      // LinkTo −1: no DeviceLinks at all
            Assert.Null(LinksOf(4));                                      // a one-sided name (also what an unset struct reads as) is no link
            Assert.Null(LinksOf(0));                                      // the man
        }

        // ── ⭐ CE-2522 (stations §24 PK-1c / PK-1d) — a drone station's pairing ────────────────────────────────────────────────────

        private Entity DroneAt(int netId)
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.DroneLink>()) _w.RegisterComponent<Fdp.Toolkit.Motion.DroneLink>();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new NetworkIdentity { Value = netId });
            _w.AddComponent(e, new Fdp.Toolkit.Motion.DroneLink());
            _map.Register(netId, e);
            return e;
        }

        private Entity DeviceMade(int netId)
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInfo>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new NetworkIdentity { Value = netId });
            _w.AddComponent(e, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = TkbEntityTypes.Device_DroneStation });
            _map.Register(netId, e);
            return e;
        }

        /// <summary>A trainee request with ONE drone-station device carrying <paramref name="controls"/>; the pairing writes the server sends are recorded (never applied).</summary>
        private List<(Entity Device, Entity Drone)> StationRequest(long controls, out int deviceNet)
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.DroneLink>()) _w.RegisterComponent<Fdp.Toolkit.Motion.DroneLink>();
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            var writes = new List<(Entity, Entity)>();
            _proc.PairingWrite = (w, device, drone) => { writes.Add((device, drone)); return null; };
            string ci = CheckIn("CZ-1", "lane-1");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = Guid.NewGuid().ToString("N"), StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_DroneStation, Replica = "DS-V01", Seat = -1, LinkTo = -1, LinkTo2 = -1, Controls = controls } } });
            PumpUntil(() => _spawnCalls.Count == 2, "the man and his station");
            deviceNet = _spawnCalls[1].NetId;
            return writes;
        }

        /// <summary>
        /// ⭐⭐ CE-2522 (stations §24 PK-1c) — a pairing WAITS for its device: while the device does not exist the server sends nothing; the frame it exists the server sends exactly ONE pairing write, naming the drone the
        /// wire named (not the other one), and never again. 🔴 Mutations: the device-alive wait dropped ⇒ a write before the device exists ⇒ red; the entry never removed ⇒ the second write ⇒ red.
        /// </summary>
        [Fact]
        public void APairing_WaitsForItsDevice_ThenSendsOneWrite_ToTheNamedDrone()
        {
            var first = DroneAt(501); var second = DroneAt(502);
            var writes = StationRequest(502, out int deviceNet);
            Tick(); Tick(); Tick();
            Assert.Empty(writes);                                   // the device is not alive yet: nothing is sent
            var device = DeviceMade(deviceNet);
            Tick();
            var (d, drone) = Assert.Single(writes);
            Assert.Equal((device, second), (d, drone));              // THAT drone, never the first
            Assert.NotEqual(first, drone);
            Tick(); Tick(); Tick();
            Assert.Single(writes);                                  // once
        }

        /// <summary>
        /// ⭐⭐ CE-2522 (PK-1d) — "the scenario's only drone" (−1): exactly ONE live entity carrying <c>DroneLink</c> ⇒ one write; NONE or TWO ⇒ no write (the check-in stands, the station is simply unpaired); a named id
        /// that is not a drone ⇒ no write. 🔴 Mutation: −1 taking the first drone of two ⇒ the 2-drone row sends ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0, -1L, 0)]
        [InlineData(1, -1L, 1)]
        [InlineData(2, -1L, 0)]
        [InlineData(2, 600L, 0)]    // 600 names an entity that is no drone
        [InlineData(2, 0L, 0)]      // nothing asked
        public void TheOnlyDrone_IsPaired_NoneOrTwoIsNot(int drones, long controls, int expectedWrites)
        {
            for (int i = 0; i < drones; i++) DroneAt(501 + i);
            var notADrone = _w.CreateEntity(); _w.AddComponent(notADrone, new NetworkIdentity { Value = 600 }); _map.Register(600, notADrone);
            var writes = StationRequest(controls, out int deviceNet);
            DeviceMade(deviceNet);
            Tick(); Tick();
            Assert.Equal(expectedWrites, writes.Count);
        }

        /// <summary>
        /// ⭐ CE-3510 (training §22 RW-4 / §22.6 R-6 / R-9, `tr-replica-weapon-spawn`) — a replica's device entry naming a WEAPON (<c>WeaponTkbType</c> = the M4A1) makes
        /// the man (an unarmed trainee body), his device (a kit seat) AND the weapon in the same batch: the weapon pre-allocated and boarded into his HANDS (seat 1,
        /// <c>PresetSeatIntent</c>). The answer waits until the weapon STANDS in his hands (boarded), and carries the device ids only (the weapon is his primary, no
        /// link). When he DIES his weapon is despawned (a training replica's weapon is no pick-up); his device stays until his check-out.
        /// 🔴 Mutations: the answer not waiting for the weapon boarded ⇒ accepted early ⇒ red; the death despawn dropped ⇒ the weapon lives ⇒ red.
        /// </summary>
        [Fact]
        public void AReplicasWeapon_IsMadeInHisHands_TheAnswerWaitsForItBoarded_AndItGoesWhenHeDies()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            _w.RegisterComponent<IsEmbarkedTag>();
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Urban_TraineeBody, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            string id = Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Rifle, Replica = "R-V01", Seat = -1, WeaponTkbType = TkbEntityTypes.WeaponSystem_M4A1 } } });
            PumpUntil(() => _spawnCalls.Count == 3, "the man, his device and his weapon");
            Assert.Equal(((long)TkbEntityTypes.Urban_TraineeBody, TkbEntityTypes.Device_Rifle, TkbEntityTypes.WeaponSystem_M4A1),
                         (_spawnCalls[0].Tkb, _spawnCalls[1].Tkb, _spawnCalls[2].Tkb));
            int manNet = _spawnCalls[0].NetId;
            var deviceSeat = (PresetSeatIntent)_spawnCalls[1].Components.First(c => c is PresetSeatIntent);
            var weaponSeat = (PresetSeatIntent)_spawnCalls[2].Components.First(c => c is PresetSeatIntent);
            Assert.Equal((manNet, (byte)4, manNet, (byte)1), (deviceSeat.HostNetworkId, deviceSeat.Seat, weaponSeat.HostNetworkId, weaponSeat.Seat));   // kit 1 · the HANDS
            Assert.DoesNotContain(_spawnCalls[2].Components, c => c is Fdp.Toolkit.Behavior.Devices.ReplicaOf);   // the replica is the DEVICE's

            var man = Materialise(0); Materialise(1); var weapon = Materialise(2);
            for (int i = 0; i < 5; i++) Tick();
            Assert.DoesNotContain(_statuses, s => s.RequestId == id);   // made, not yet in his hands: not the answer (§22.6 R-9)
            _w.AddComponent(weapon, new IsEmbarkedTag { VehicleEntity = man, Seat = 1 });   // SeatPresetSystem boards it
            var answer = Answer(id);
            Assert.True(answer.Accepted, answer.Reason);
            Assert.Equal(new[] { _spawnCalls[1].NetId }, answer.DeviceNetIds);   // the device only — the weapon is his primary

            Hold(man, StationA);
            PumpUntil(() => _proc.TryGetSlot(StationA, out var st, out _) && st == PlayerSlotState.Playing, "Playing");
            _w.GetComponentRW<Health>(man).Current = 0f;
            Tick();
            Assert.False(_w.IsAlive(weapon), "his weapon goes when he dies (§22.6 R-6)");
            Assert.True(_w.IsAlive(_map.TryGetEntity(_spawnCalls[1].NetId, out var device) ? device : Entity.Null), "his device stays until his check-out");
        }

        /// <summary>⭐ CE-3512 (training §22 RW-8, §22.6 R-7) — the SERVER writes the weapon's fire modes into its device's params at creation: an M4A1 entry (Safe | Semi | Auto = 11) merges
        /// <c>"fireModes": 11</c> into the replica's own params (<c>sightHeightM</c> kept); a Glock 17 entry with NO params gets <c>{"fireModes":2}</c> (semi only).
        /// 🔴 Mutation: the merge dropped (the device gets the authored params) ⇒ red.</summary>
        [Theory]
        [InlineData(TkbEntityTypes.WeaponSystem_M4A1, "{\"sightHeightM\":0.065}", 11, true)]
        [InlineData(TkbEntityTypes.WeaponSystem_Glock17, "", 2, false)]
        public void AReplicasWeaponsFireModes_AreWrittenIntoTheDevicesParams(long weapon, string authored, int modes, bool keepsSight)
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Urban_TraineeBody, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = Guid.NewGuid().ToString("N"), StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Rifle, Replica = "R-1", ParamsJson = authored, Seat = -1, WeaponTkbType = weapon } } });
            PumpUntil(() => _spawnCalls.Count == 3, "the man, his device and his weapon");
            var p = (Fdp.Toolkit.Behavior.Devices.DeviceParams)_spawnCalls[1].Components.First(c => c is Fdp.Toolkit.Behavior.Devices.DeviceParams);
            var json = System.Text.Json.Nodes.JsonNode.Parse(p.Json)!.AsObject();
            Assert.Equal(modes, (int)json["fireModes"]!);
            Assert.Equal(keepsSight, json.ContainsKey("sightHeightM"));
        }

        /// <summary>⭐ CE-3510 (RW-4): a weapon that is not a carried weapon, or a body whose hands cannot take it, refuses the WHOLE request before anything is made.
        /// 🔴 Mutation: the weapon's pre-check dropped ⇒ the man is spawned ⇒ red.</summary>
        [Fact]
        public void AReplicasWeapon_ThatCannotBeCarried_RefusesTheWholeRequest_BeforeTheManIsMade()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Urban_TraineeBody, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            DeployStatusMessage Ask(long weapon)
            {
                string id = Guid.NewGuid().ToString("N");
                _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                    Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Rifle, Replica = "R-V01", Seat = -1, WeaponTkbType = weapon } } });
                return Answer(id);
            }
            var tripod = Ask(TkbEntityTypes.WeaponSystem_M2Hmg);   // a crewed gun: never carried in the hands
            Assert.False(tripod.Accepted); Assert.StartsWith("DeviceTypeUnknown", tripod.Reason); Assert.Contains("carried weapon", tripod.Reason);
            Assert.Empty(_spawnCalls);
        }

        /// <summary>⭐ CE-4734 (E-30): a device type that is not a device, or more devices than his kit holds, refuses the WHOLE request before anything is made.
        /// 🔴 Mutation: the pre-check dropped ⇒ the man is spawned ⇒ red.</summary>
        [Fact]
        public void AnUnequippableDevice_RefusesTheWholeRequest_BeforeTheManIsMade()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            DeployStatusMessage Ask(List<DeployDeviceMessage> devices)
            {
                string id = Guid.NewGuid().ToString("N");
                _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci, Devices = devices });
                return Answer(id);
            }
            var unknown = Ask(new List<DeployDeviceMessage> { new() { TkbType = 99999, Seat = -1 } });
            Assert.False(unknown.Accepted); Assert.StartsWith("DeviceTypeUnknown", unknown.Reason);
            var five = new List<DeployDeviceMessage>();
            for (int i = 0; i < 5; i++) five.Add(new() { TkbType = TkbEntityTypes.Device_Binoculars, Seat = -1 });
            var full = Ask(five);
            Assert.False(full.Accepted); Assert.StartsWith("DeviceNotEquippable", full.Reason);
            Assert.Empty(_spawnCalls);
        }

        /// <summary>
        /// ⭐ CE-4735 (TST-14, `tr-device-params-typo` / `-range`): a device's params are checked STRICTLY against its behaviour before anything is made — a typo or
        /// an out-of-range value refuses the WHOLE request <c>InvalidParams</c> naming the problem; valid params ride on the device as <see cref="Fdp.Toolkit.Behavior.Devices.DeviceParams"/>.
        /// 🔴 Mutation: the server's params check dropped ⇒ the typo spawns ⇒ red.
        /// </summary>
        [Fact]
        public void ADevicesParams_AreCheckedBeforeTheMan_AndRideOnTheDevice()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            DeployStatusMessage Ask(string json)
            {
                string id = Guid.NewGuid().ToString("N");
                _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                    Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V01", ParamsJson = json, Seat = -1 } } });
                return Answer(id);
            }
            var typo = Ask("{\"zooom\": 10}");
            Assert.False(typo.Accepted); Assert.StartsWith(DeployProcessorSystem.InvalidParams, typo.Reason); Assert.Contains("zooom", typo.Reason);
            var range = Ask("{\"zoom\": 99}");
            Assert.False(range.Accepted); Assert.Contains("5, 7, 10", range.Reason);
            Assert.Empty(_spawnCalls);

            string ok = Guid.NewGuid().ToString("N");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = ok, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = "7f3c", CheckIn = ci,
                Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Binoculars, Replica = "B-V01", ParamsJson = "{\"zoom\": 10}", Seat = -1 } } });
            PumpUntil(() => _spawnCalls.Count == 2, "the man and his binoculars");
            var p = (Fdp.Toolkit.Behavior.Devices.DeviceParams)_spawnCalls[1].Components.First(c => c is Fdp.Toolkit.Behavior.Devices.DeviceParams);
            Assert.Equal("{\"zoom\": 10}", p.Json);
        }

        /// <summary>
        /// ⭐ CE-3513 (training §22 RW-5 / R-4, RW-S4) — THE KIT IS THE BODY: a replica's weapon is carried, so the SERVER picks the role's first kit with NO weapon of its
        /// own and free hands. A role whose kit 0 is an armed rifleman and kit 1 the unarmed trainee body spawns kit 1 (the request's kit byte 0 ignored); a role whose
        /// kits are all armed is refused <c>NoMatchingKit</c>, naming the role and the weapon, before anything is made.
        /// 🔴 Mutation: the qualify check ignoring "no weapon of its own" ⇒ the armed rifleman (kit 0) spawns with a second rifle ⇒ red.
        /// </summary>
        [Fact]
        public void AReplicasWeapon_PicksTheRolesUnarmedKitWithFreeHands_OrIsRefused()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Trainee", 0, kit1: TkbEntityTypes.Urban_TraineeBody, kit1Name: "Body");
            RoleEntity(301, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Armed", 0, kit1: TkbEntityTypes.Infantry_AutomaticRifleman, kit1Name: "AR");
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            DeployStatusMessage Ask(int role, long weapon)
            {
                string id = Guid.NewGuid().ToString("N");
                _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = role, Kit = 0, Trainee = "7f3c", CheckIn = ci,
                    Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Rifle, Replica = "R-1", Seat = -1, WeaponTkbType = weapon } } });
                return Answer(id);
            }
            var refused = Ask(301, TkbEntityTypes.WeaponSystem_M4A1);   // every kit of "Armed" carries a rifle of its own
            Assert.False(refused.Accepted);
            Assert.StartsWith(DeployProcessorSystem.NoMatchingKit, refused.Reason); Assert.Contains("Armed", refused.Reason); Assert.Contains("M4A1", refused.Reason);
            Assert.Empty(_spawnCalls);

            // the unarmed body: kit 1 is chosen though the request said kit 0
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = Guid.NewGuid().ToString("N"), StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 300, Kit = 0,
                Trainee = "7f3c", CheckIn = ci, Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Rifle, Replica = "R-1", Seat = -1, WeaponTkbType = TkbEntityTypes.WeaponSystem_M4A1 } } });
            PumpUntil(() => _spawnCalls.Count == 3, "the trainee body, his device and his M4A1");
            Assert.Equal(TkbEntityTypes.Urban_TraineeBody, _spawnCalls[0].Tkb);   // kit 1, though the request said kit 0
        }

        /// <summary>⭐ CE-3513 (RW-5) — a device entry WITHOUT a weapon on an armed role: the kit logic does not touch it, the request's kit stands (today's behaviour).
        /// 🔴 Mutation: KitByWeapon applied without a weapon ⇒ an armed-only role refused NoMatchingKit ⇒ red.</summary>
        [Fact]
        public void ADeviceWithoutAWeapon_LeavesTheRequestsKitAlone()
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            RoleEntity(301, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Armed", 0);
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            string ci = CheckIn("CZ-1", "lane-1");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = Guid.NewGuid().ToString("N"), StationNodeId = StationA, Side = (byte)ForceId.Friend, UnitNetId = 301, Kit = 0,
                Trainee = "7f3c", CheckIn = ci, Devices = new List<DeployDeviceMessage> { new() { TkbType = TkbEntityTypes.Device_Rifle, Replica = "R-1", Seat = -1 } } });
            PumpUntil(() => _spawnCalls.Count == 2, "the armed man and his device");
            Assert.Equal(TkbEntityTypes.Infantry_Rifleman, _spawnCalls[0].Tkb);
        }

        /// <summary>
        /// ⭐ CE-4750 (training stations §18 E-51 / E-53, §19 TST-9 / TST-10) — a CABIN: the FIRST position's request makes the cabin's vehicle (type 122, <c>CabinOf</c>
        /// with its final value, at the request's spawn point) and the man in his role's seat (<c>PresetSeatIntent</c> naming the vehicle's pre-allocated id,
        /// <c>CabinPosition</c> naming his station); the answer waits until he is aboard AND the device his seat operates is there (E-49), and carries the vehicle,
        /// <c>VehicleCreated</c> and that device. A second station asking for the taken Driver seat is refused <c>SeatTaken</c>; its Gunner request boards the SAME
        /// vehicle (nothing new made). The first one out leaves the vehicle; the LAST one out removes it with its devices.
        /// 🔴 Mutations: the answer not waiting for the seat device ⇒ red; the second position making a second vehicle ⇒ red; the first leave removing the vehicle ⇒ red.
        /// </summary>
        [Fact]
        public void ACabin_FirstPositionMakesTheVehicle_TheSecondBoardsIt_TheLastOutRemovesIt() => CabinFlow(TkbEntityTypes.Truck_HMMWV_Cabin, gunnerDeviceType: 650, rwsMgInRing: false);

        /// <summary>
        /// ⭐ CE-4827 (training stations §20a E-4798, R-4313) — the FIRE-CONTROL cabin (type 123, <c>cabin-fc</c>): the same check-in flow, the Gunner trainee seated in seat 3 with the
        /// RWS CONSOLE (645) at station 7 operated by him as his seat device — although the roof ring (4) beside it holds the uncrewed RWS MG (a weapon aboard, alive, NOT his seat's
        /// device). 🔴 Mutation: the seat device read from the first alive occupant (the MG), not the first DEVICE ⇒ the console assert red. (The type's uncrewed gunner seat is pinned by <c>CabinDriverControlsTests</c>.)
        /// </summary>
        [Fact]
        public void AFireControlCabin_SeatsTheGunnerTraineeAtTheRwsConsole_NotAtTheRingsWeapon() => CabinFlow(TkbEntityTypes.Truck_HMMWV_CabinRws, gunnerDeviceType: TkbEntityTypes.Device_RwsConsole, rwsMgInRing: true);

        private void CabinFlow(long vehicleType, long gunnerDeviceType, bool rwsMgInRing)
        {
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            foreach (var reg in new Action[] { () => _w.RegisterComponent<PassengerBuffer>(), () => _w.RegisterComponent<IsEmbarkedTag>(), () => _w.RegisterComponent<CarrierStations>(),
                                               () => _w.RegisterComponent<Hrot.Common.CabinOf>(), () => _w.RegisterComponent<Hrot.Common.CabinPosition>(), () => _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>() })
                reg();
            RoleEntity(300, ForceId.Friend, TkbEntityTypes.Infantry_Rifleman, "Crew", 0);
            var cabinSpawn = Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400);
            // ⭐ CE-8335 — the cabin's spawn point names its lane's SITE: both cabin men carry it in TraineeOf (a course's members "site" evaluation counts them)
            Unit(990, ForceId.Friend, "Range 1");
            var csp = _w.GetComponentRO<SpawnArea>(cabinSpawn); csp.Site = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(990)); _w.SetComponent(cabinSpawn, csp);
            string ciA = CheckIn("CZ-1", "lane-1"), ciB = CheckIn("CZ-2", "lane-2");
            string Cab(int station, string trainee, string ci, string seat)
            {
                string id = Guid.NewGuid().ToString("N");
                _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = id, StationNodeId = station, Side = (byte)ForceId.Friend, UnitNetId = 300, Trainee = trainee, CheckIn = ci,
                    Cabin = "cabin-1", VehicleType = vehicleType, VehicleSpawnNetId = 400, VehicleSeat = seat });
                return id;
            }

            string a = Cab(StationA, "7f3c", ciA, "Driver");
            PumpUntil(() => _spawnCalls.Count == 2, "the cabin's vehicle and the driver");
            Assert.Equal(vehicleType, _spawnCalls[0].Tkb);
            Assert.Equal("cabin-1", ((Hrot.Common.CabinOf)_spawnCalls[0].Components.First(c => c is Hrot.Common.CabinOf)).Cabin.ToString());
            int vehicleId = _spawnCalls[0].NetId;
            var intent = (PresetSeatIntent)_spawnCalls[1].Components.First(c => c is PresetSeatIntent);
            Assert.Equal((vehicleId, (byte)5), (intent.HostNetworkId, intent.Seat));   // the Driver seat of the cabin type
            Assert.Equal(990, ((TraineeOf)_spawnCalls[1].Components.First(c => c is TraineeOf)).Site.NetworkId);   // ⭐ CE-8335 — the cabin spawn point's site
            Assert.Equal((Fdp.Core.StationId)StationA, ((Hrot.Common.CabinPosition)_spawnCalls[1].Components.First(c => c is Hrot.Common.CabinPosition)).Station);

            // what creation + SeatPresetSystem would do: the vehicle with its two device stations (6 ← Driver 5, 7 ← Gunner 3), the driver aboard
            var vehicle = Materialise(0);
            _w.AddComponent(vehicle, new Hrot.Common.CabinOf { Cabin = new FixedString32("cabin-1") });
            // ⭐ and the roof-ring MOUNT (4 ← Gunner 3), EMPTY in a cabin (type 122 starts it with nothing): the gunner's seat operates TWO stations — his answer must
            //   find the designator at 7, not wait for ever on the empty 4 (📐 tr-cabin-checkin found it; ⛔ before, the first station operated by the seat decided)
            var st = new CarrierStations { StationMask = (ushort)((1 << 4) | (1 << 6) | (1 << 7)) };
            st.Seats[4] = new Fdp.Toolkit.Behavior.Components.StationSeat { OperatedBy = 3 };
            st.Seats[6] = new Fdp.Toolkit.Behavior.Components.StationSeat { OperatedBy = 5 }; st.Seats[7] = new Fdp.Toolkit.Behavior.Components.StationSeat { OperatedBy = 3 };
            _w.AddComponent(vehicle, st);
            _w.AddComponent(vehicle, new PassengerBuffer());
            Entity Aboard(Entity e, int seat) { _w.GetComponentRW<PassengerBuffer>(vehicle).Passengers[seat] = e; _w.AddComponent(e, new IsEmbarkedTag { VehicleEntity = vehicle, Seat = (byte)seat }); return e; }
            Entity Device(int netId, int seat) { var d = _w.CreateEntity(); _w.AddComponent(d, new NetworkIdentity { Value = netId }); _w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = netId == 901 ? gunnerDeviceType : 650 }); _map.Register(netId, d); return Aboard(d, seat); }
            var driverMan = Aboard(Materialise(1), 5);
            _w.AddComponent(driverMan, (Hrot.Common.CabinPosition)_spawnCalls[1].Components.First(c => c is Hrot.Common.CabinPosition));   // as creation applies it
            for (int i = 0; i < 5; i++) Tick();
            Assert.DoesNotContain(_statuses, s => s.RequestId == a);   // his seat's device is not there yet (E-49)
            var driverDevice = Device(900, 6); var gunnerDevice = Device(901, 7);
            if (rwsMgInRing)   // ⭐ CE-4827 — the roof ring's RWS MG (4 ← Gunner 3): a networked WEAPON aboard, not a device — it must not be taken for the gunner's seat device
            {
                var mg = _w.CreateEntity(); _w.AddComponent(mg, new NetworkIdentity { Value = 902 }); _map.Register(902, mg); Aboard(mg, 4);
            }
            var ansA = Answer(a);
            Assert.True(ansA.Accepted, ansA.Reason);
            Assert.Equal((vehicleId, true, 900), (ansA.VehicleNetId, ansA.VehicleCreated, ansA.SeatDeviceNetId));
            // ⭐ TST-10 — his slot is PLAYING though nobody possesses him: his cabin position names the station (CabinSeats.HeldBy)
            PumpUntil(() => _proc.TryGetSlot(StationA, out var slotState, out _) && slotState == PlayerSlotState.Playing, "the cabin driver's slot Playing without a body hold");

            var taken = Answer(Cab(StationB, "9a11", ciB, "Driver"));
            Assert.False(taken.Accepted); Assert.StartsWith(DeployProcessorSystem.SeatTaken, taken.Reason);
            string b = Cab(StationB, "9a11", ciB, "Gunner");
            PumpUntil(() => _spawnCalls.Count == 3, "the gunner");
            var intentB = (PresetSeatIntent)_spawnCalls[2].Components.First(c => c is PresetSeatIntent);
            Assert.Equal((vehicleId, (byte)3), (intentB.HostNetworkId, intentB.Seat));   // the SAME vehicle, nothing new made
            Assert.Equal(990, ((TraineeOf)_spawnCalls[2].Components.First(c => c is TraineeOf)).Site.NetworkId);   // ⭐ CE-8335 — a FOUND vehicle's man too
            Aboard(Materialise(2), 3);
            var ansB = Answer(b);
            Assert.True(ansB.Accepted, ansB.Reason);
            Assert.Equal((vehicleId, false, 901), (ansB.VehicleNetId, ansB.VehicleCreated, ansB.SeatDeviceNetId));

            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "out-a", StationNodeId = StationA, Leave = true, Trainee = "7f3c", CheckIn = ciA });
            for (int i = 0; i < 10; i++) Tick();
            Assert.True(_w.IsAlive(vehicle), "the gunner is still aboard: the vehicle stays");
            _station.RequestWriter!.Write(new DeployRequestMessage { RequestId = "out-b", StationNodeId = StationB, Leave = true, Trainee = "9a11", CheckIn = ciB });
            PumpUntil(() => !_w.IsAlive(vehicle), "the last one out removes the vehicle");
            Assert.False(_w.IsAlive(driverDevice)); Assert.False(_w.IsAlive(gunnerDevice));
        }

        /// <summary>Every <c>SpawnArea</c> is offered as Kind Area (all sides; its id, side, name) and a role WITH kits carries its labels by kit number — the role's name for kit 0, the kit's name or "Kit n", "" for an unset
        /// kit. ✅ Red-proof: the area offers dropped ⇒ red; the labels dropped ⇒ red.</summary>
        [Fact]
        public void EverySpawnAreaIsOffered_AndARoleCarriesItsKitLabels()
        {
            Area(ForceId.Friend, 0f, new Vector3(100f, 200f, 0f), netId: 400, name: "North gate");
            Area(ForceId.Hostile, 0f, new Vector3(5000f, 5000f, 0f), netId: 402, name: "Enemy camp");
            RoleEntity(300, ForceId.Friend, 2002, "Rifleman", 4, kit1: 2004, kit1Name: "Grenadier", kit3: 2005);

            PumpUntil(() => _offersSeen.ContainsKey(400) && _offersSeen.ContainsKey(402) && _offersSeen.ContainsKey(300), "the area and role offers");
            Assert.Equal((byte)DeployOfferKind.Area, _offersSeen[400].Kind); Assert.Equal("North gate", _offersSeen[400].SlotName); Assert.Equal((byte)ForceId.Friend, _offersSeen[400].Side);
            Assert.Equal((byte)DeployOfferKind.Area, _offersSeen[402].Kind); Assert.Equal((byte)ForceId.Hostile, _offersSeen[402].Side);
            Assert.Equal(new[] { "Rifleman", "Grenadier", "", "Kit 3" }, _offersSeen[300].Kits);
        }

        /// <summary>The kit fields are AUTHORED world state: a <c>DeployRole</c> with kits saves into the scenario and loads back with all three pairs. ✅ Red-proof: a kit field not serialised ⇒ red.</summary>
        [Fact]
        public void ADeployRoleWithKits_RoundTripsThroughTheScenario()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<DeployRole>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new DeployRole { Side = ForceId.Hostile, PersonTkbType = (Fdp.Core.TkbTypeId)(2003), Name = new FixedString32("Insurgent"), MaxCount = 3,
                Kit1Tkb = (Fdp.Core.TkbTypeId)(2004), Kit1Name = new FixedString32("Grenadier"), Kit2Tkb = (Fdp.Core.TkbTypeId)(2005), Kit2Name = new FixedString32("Mortar"), Kit3Tkb = (Fdp.Core.TkbTypeId)(2006), Kit3Name = new FixedString32("Javelin") });
            var serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Hrot.SimHost").Build();
            var dom = serializer.Serialize(repo, new Fdp.Toolkit.Scenario.ScenarioHeader("Hrot.SimHost"));
            using var fresh = new EntityRepository();
            fresh.RegisterComponent<DeployRole>();
            serializer.Deserialize(fresh, dom);
            DeployRole back = default; bool found = false;
            for (int i = 0; i <= fresh.MaxEntityIndex && !found; i++)
            {
                var c = new Entity(i, fresh.GetEntityIndex().GetMetadata(i).Generation);
                if (fresh.IsAlive(c) && fresh.HasComponent<DeployRole>(c)) { back = fresh.GetComponentRO<DeployRole>(c); found = true; }
            }
            Assert.True(found);
            Assert.Equal((ForceId.Hostile, 2003L, "Insurgent", (byte)3), (back.Side, back.PersonTkbType, back.Name.ToString(), back.MaxCount));
            Assert.Equal((2004L, "Grenadier", 2005L, "Mortar", 2006L, "Javelin"), (back.Kit1Tkb, back.Kit1Name.ToString(), back.Kit2Tkb, back.Kit2Name.ToString(), back.Kit3Tkb, back.Kit3Name.ToString()));
        }
    }

    /// <summary>⭐ CE-11027 S12-2 — every <see cref="GameplayDeployServerTests"/> rail over a REAL DDS pair: the server on one participant, the station on a second, on a domain of its own per test.</summary>
    public sealed class GameplayDeployServerOverDdsTests : GameplayDeployServerTests
    {
        private DdsParticipant _serverP = null!, _stationP = null!;
        private GameplayWire _serverWire = null!, _stationWire = null!;

        protected override void CreateTransport(out IGameplayWire server, out IGameplayWire station)
        {
            uint domain = (uint)Interlocked.Increment(ref _domain);
            _serverP = new DdsParticipant(domain);
            _stationP = new DdsParticipant(domain);
            _serverWire = new GameplayWire(_serverP); _stationWire = new GameplayWire(_stationP);
            server = _serverWire; station = _stationWire;
        }

        protected override void AwaitStationMatched()
            => PumpUntilPublic(() => _stationWire.RequestWriter!.CurrentStatus.CurrentCount > 0, "the station's request writer must match the server's reader");

        protected override IGameplayOut<PlayerSlotMessage> SlotWriterPlayingTheServer() => ((IGameplayWire)_stationWire).SlotWriter!;   // the station's own slot writer plays the server

        public override void Dispose() { _stationWire.Dispose(); _serverWire.Dispose(); _stationP.Dispose(); _serverP.Dispose(); base.Dispose(); }

        // ── the wire (about DDS itself: only this transport has endpoints to count) ──

        /// <summary>⭐ THE WIRE RAIL (§9, "no gameplay topic on the wire"): a node with the pack COMPOSED and its feature OFF creates NO reader or writer of any gameplay topic — asserted on
        /// <see cref="GameplayWire"/>'s created flags AND on a second participant that watches every gameplay topic and sees no peer. With the feature ON the same node creates them and the
        /// observer's endpoints match (so the probe CAN see them). ✅ Red-proof (compiles): <c>[NodeFeature]</c> removed from <c>DeployProcessorSystem</c> (or the wire made eager) ⇒ the OFF half sees a request
        /// reader ⇒ red.</summary>
        [Fact]
        public void APackComposedWithTheFeatureOff_PutsNoGameplayTopicOnTheWire_AndWithItOn_It_Does()
        {
            uint domain = (uint)Interlocked.Increment(ref _domain);
            using var node = new DdsParticipant(domain);
            using var watcher = new DdsParticipant(domain);   // a second participant on the node's domain, holding the OPPOSITE end of the node's endpoints (request writer, status reader, slot writer, offer reader — one end per topic, so they never match each other)
            using var reqW = new DdsWriter<DeployRequestTopic>(watcher);
            using var stR = new DdsReader<DeployStatusTopic>(watcher);
            using var slW = new DdsWriter<PlayerSlotTopic>(watcher);
            using var ofR = new DdsReader<DeployOfferTopic>(watcher);
            int PeersSeen() => (int)(reqW.CurrentStatus.CurrentCount + stR.CurrentStatus.CurrentCount + slW.CurrentStatus.CurrentCount + ofR.CurrentStatus.CurrentCount);

            var features = new NodeFeatures(new FeatureRegistry(new[] { GameplayFeatures.DeployServer }), NodeRole.Brain);
            Assert.True(features.On(GameplayFeatures.DeployServerId));          // ON by default (R-4115)
            var pack = new GameplayServerPack();
            Assert.Equal(new[] { GameplayFeatures.DeployServer }, pack.Features);
            var systems = new List<IEcsModuleSystem>();
            var world = new EntityRepository();
            world.RegisterComponent<Playable>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<PossessedBy>();
            var map = new NetworkEntityMap();
            var unit = world.CreateEntity();
            world.AddComponent(unit, new NetworkIdentity { Value = 7 }); world.AddComponent(unit, new Playable { Side = ForceId.Friend, SlotName = new FixedString32("p") }); map.Register(7, unit);
            pack.Compose(new GameplayWire(node), map, nodeId: 9, election: null, systems);   // ⭐ CE-3943 — the DDS wire is the network assembly's; the rail builds it
            var wire = Assert.IsType<GameplayWire>(pack.Wire);
            Assert.Equal(2, systems.Count);

            var sch = new SystemScheduler { FeatureGate = features };
            foreach (var s in systems) sch.RegisterSystem(s);
            sch.BuildExecutionOrders();
            void Frames(int n) { for (int i = 0; i < n; i++) { world.Bus.SwapBuffers(); sch.ExecutePhase(SystemPhase.Input, world, 0.016f); Thread.Sleep(20); } }

            features.SetNodeOverride(GameplayFeatures.DeployServerId, "{\"Enabled\":false}");
            Frames(60);                                                         // ~1.2 s: far more than DDS discovery needs on loopback
            Assert.Equal(0, wire.CreatedCount);
            Assert.False(wire.RequestsCreated || wire.SlotReaderCreated || wire.OffersCreated || wire.StatusCreated || wire.SlotWriterCreated);
            Assert.Equal(0, PeersSeen());

            features.SetNodeOverride(GameplayFeatures.DeployServerId, "{\"Enabled\":true}");
            var end = Environment.TickCount64 + 15_000;
            while ((reqW.CurrentStatus.CurrentCount == 0 || ofR.CurrentStatus.CurrentCount == 0 || slW.CurrentStatus.CurrentCount == 0) && Environment.TickCount64 < end) Frames(1);
            Assert.True(wire.RequestsCreated); Assert.True(wire.SlotReaderCreated); Assert.True(wire.OffersCreated);
            Assert.True(reqW.CurrentStatus.CurrentCount > 0, "the node's request reader must match the watcher's request writer");
            Assert.True(ofR.CurrentStatus.CurrentCount > 0, "the node's offer writer must match the watcher's offer reader");
            Assert.True(slW.CurrentStatus.CurrentCount > 0, "the node's slot reader must match the watcher's slot writer");
            wire.Dispose(); world.Dispose();
        }

        /// <summary>⭐ CE-3943 (DESIGN_Player_Join §9.6, R-134) — the engine's gameplay messages and their DDS twins are TWO copies of one struct, kept
        /// equal by this rail: the same fields in the same order (the wire appends, R-42), the topics in the network assembly under their old namespace (so
        /// the DDS type and topic names did not change), the messages in the engine — and a value with EVERY field set survives
        /// message → topic → message. ✅ Red-proof (compiles): drop <c>VehicleSeat</c> from <c>GameplayWireConvert.ToTopic</c> ⇒ the round trip loses it ⇒ red.</summary>
        [Fact]
        public void EveryGameplayMessage_MatchesItsTopic_FieldForField_AndSurvivesTheWireCopy()
        {
            var pairs = new (Type Msg, Type Topic)[]
            {
                (typeof(DeployRequestMessage), typeof(DeployRequestTopic)), (typeof(DeployDeviceMessage), typeof(DeployDeviceWire)),
                (typeof(DeployStatusMessage), typeof(DeployStatusTopic)), (typeof(PlayerSlotMessage), typeof(PlayerSlotTopic)),
                (typeof(DeployOfferMessage), typeof(DeployOfferTopic)),
            };
            static System.Reflection.FieldInfo[] Fields(Type t) => t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).OrderBy(f => f.MetadataToken).ToArray();
            foreach (var (msg, topic) in pairs)
            {
                Assert.Equal("Hrot.Network.Gameplay", topic.Assembly.GetName().Name);
                Assert.Equal("Hrot.Gameplay." + topic.Name, topic.FullName);              // the DDS names are the type's full name — unchanged by the move
                Assert.Equal("Hrot.Core", msg.Assembly.GetName().Name);
                Assert.Equal(Fields(topic).Select(f => f.Name), Fields(msg).Select(f => f.Name));
                var mapped = Fields(msg).Select(f => f.FieldType == typeof(List<DeployDeviceMessage>) ? typeof(List<DeployDeviceWire>) : f.FieldType);
                Assert.Equal(Fields(topic).Select(f => f.FieldType), mapped);
            }

            // every field set to a value no default equals
            static object Filled(Type t, int seed)
            {
                object o = Activator.CreateInstance(t)!;
                int i = seed;
                foreach (var f in Fields(t))
                {
                    i++;
                    var ft = f.FieldType;
                    object v = ft == typeof(int) ? i : ft == typeof(long) ? (object)(1000L + i) : ft == typeof(byte) ? (byte)i : ft == typeof(sbyte) ? (sbyte)i
                             : ft == typeof(bool) ? true : ft == typeof(double) ? 0.5 + i : ft == typeof(string) ? "s" + i
                             : ft == typeof(List<int>) ? new List<int> { i, i + 1 } : ft == typeof(List<string>) ? new List<string> { "k" + i }
                             : ft == typeof(List<DeployDeviceMessage>) ? new List<DeployDeviceMessage> { (DeployDeviceMessage)Filled(typeof(DeployDeviceMessage), 50), (DeployDeviceMessage)Filled(typeof(DeployDeviceMessage), 70) }
                             : throw new InvalidOperationException($"the rail does not know how to fill {t.Name}.{f.Name} ({ft.Name}) — extend it");
                    f.SetValue(o, v);
                }
                return o;
            }
            static string Shape(object o) => string.Join("|", Fields(o.GetType()).Select(f => f.GetValue(o) switch
            {
                System.Collections.IEnumerable e when f.FieldType != typeof(string) => "[" + string.Join(",", e.Cast<object>().Select(x => x.GetType().IsValueType && !x.GetType().IsPrimitive ? Shape(x) : x.ToString())) + "]",
                var v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture),
            }));

            var request = (DeployRequestMessage)Filled(typeof(DeployRequestMessage), 0);
            var device = (DeployDeviceMessage)Filled(typeof(DeployDeviceMessage), 10);
            var status = (DeployStatusMessage)Filled(typeof(DeployStatusMessage), 20);
            var slot = (PlayerSlotMessage)Filled(typeof(PlayerSlotMessage), 30);
            var offer = (DeployOfferMessage)Filled(typeof(DeployOfferMessage), 40);
            Assert.Equal(Shape(request), Shape(GameplayWireConvert.ToMessage(GameplayWireConvert.ToTopic(request))));
            Assert.Equal(Shape(device), Shape(GameplayWireConvert.ToMessage(GameplayWireConvert.ToTopic(device))));
            Assert.Equal(Shape(status), Shape(GameplayWireConvert.ToMessage(GameplayWireConvert.ToTopic(status))));
            Assert.Equal(Shape(slot), Shape(GameplayWireConvert.ToMessage(GameplayWireConvert.ToTopic(slot))));
            Assert.Equal(Shape(offer), Shape(GameplayWireConvert.ToMessage(GameplayWireConvert.ToTopic(offer))));
            Assert.Contains("|s15", Shape(request));   // the last field (VehicleSeat) really was set — the round trip compares something
        }

    }

    /// <summary>⭐ CE-11027 S12-2 — every <see cref="GameplayDeployServerTests"/> rail over the editor's in-process <see cref="LocalGameplayHub"/>: the server end and ONE client end (the station).</summary>
    public sealed class GameplayDeployServerOverLocalHubTests : GameplayDeployServerTests
    {
        private LocalGameplayHub _hub = null!;
        private LocalGameplayEnd _serverEnd = null!, _clientEnd = null!;

        protected override void CreateTransport(out IGameplayWire server, out IGameplayWire station)
        {
            _hub = new LocalGameplayHub();
            _serverEnd = _hub.ServerEnd(); _clientEnd = _hub.ClientEnd();
            server = _serverEnd; station = _clientEnd;
        }

        protected override IGameplayOut<PlayerSlotMessage> SlotWriterPlayingTheServer() => _serverEnd.SlotWriter!;

        public override void Dispose() { _clientEnd.Dispose(); _serverEnd.Dispose(); base.Dispose(); }
    }
}

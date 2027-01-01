using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Squad.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13111</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §10.11; D-1 / D-2 approved by the user <c>2026-12-22</c>) — SHIP TO SHORE: a ship answers a
    /// <see cref="RequestKind.Lift"/> from a unit subordinated to it (D-1: the landing force's top unit, under its ship by the ORBAT) by launching a WAVE — one boat per
    /// stowed squad of the requester, the squad's men created IN it, named as the squad's own (D-2), the squad's <see cref="StowedAboard"/> removed (A6) — through the
    /// drone HQ's ONE launch path (<see cref="DroneStrikeGroups.Launch"/>: the carrier stock, the group unit, the play). The wave's group runs <see cref="BoatWaveBehavior"/>.
    /// </summary>
    public static class ShipToShore
    {
        /// <summary>The most boats one wave launches (one per squad; the requester's first squads first).</summary>
        public const int MaxWaveBoats = 8;

        /// <summary>A boat back within this far (m, flat) of its ship's launch point, empty, is taken back into the stock (NV-18).</summary>
        public const float RecoverMetres = 60f;

        /// <summary>⭐ <c>CE-13124</c> (Raids SR-12) — how far off the beach (m, flat, back along the run in) an empty boat HOLDS on call: out of the beach's small-arms
        /// fight, still minutes from the beach for an extraction. ⛔ Boats do not wait on the beach (SR-12); nor do they go back aboard while the landing may call them.</summary>
        public const float HoldingMetres = 400f;

        /// <summary>⭐ <c>CE-13124</c> — the wave's HOLDING point: <see cref="HoldingMetres"/> back from the lane toward the ship's launch point — the water the boats ran in
        /// over. A ship nearer than that plus <see cref="RecoverMetres"/> holds them at its launch point (aboard, on call there).</summary>
        public static Vector3 HoldingPoint(Vector3 lane, Vector3 launch)
        {
            float d = Flat(lane, launch);
            if (d <= HoldingMetres + RecoverMetres) return launch;
            float k = HoldingMetres / d;
            return new Vector3(lane.X + (launch.X - lane.X) * k, lane.Y + (launch.Y - lane.Y) * k, launch.Z);
        }

        /// <summary>The wave's name: "&lt;ship&gt; W&lt;n&gt;". ⚠ n is the ship's launch count + 1 — unique and the same on every node, not consecutive per wave.</summary>
        public static string WaveName(string ship, int n)
        {
            string h = ship ?? "";
            if (h.Length > 36) h = h.Substring(0, 36);
            return h + " W" + n.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>A boat's name: "&lt;wave&gt; &lt;type label&gt; &lt;k&gt;" (NV-20, C — e.g. <i>Raider Ship W1 RHIB 2</i>).</summary>
        public static string BoatName(string wave, long type, int k) => wave + " " + LabelOf(type) + " " + k.ToString(CultureInfo.InvariantCulture);

        /// <summary>The short name of a boat type in a wave's names.</summary>
        public static string LabelOf(long type) => type switch
        {
            Hrot.Map.Common.TkbEntityTypes.Boat_AssaultRhib => "RHIB",
            Hrot.Map.Common.TkbEntityTypes.Boat_Crrc => "Boat",
            _ => "Boat" + type.ToString(CultureInfo.InvariantCulture),
        };

        /// <summary>Is <paramref name="name"/> a wave group's ("… W" and digits)?</summary>
        public static bool IsWaveName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            int w = name.LastIndexOf(" W", StringComparison.Ordinal);
            if (w < 0 || w + 2 >= name.Length) return false;
            for (int i = w + 2; i < name.Length; i++) if (!char.IsDigit(name[i])) return false;
            return true;
        }

        /// <summary>Is <paramref name="squad"/> stowed aboard <paramref name="ship"/>?</summary>
        public static bool StowedOn(EntityRepository world, Entity squad, Entity ship)
            => world.IsComponentTypeRegistered<StowedAboard>() && world.HasComponent<StowedAboard>(squad)
               && world.GetComponentRO<StowedAboard>(squad).Ship.Ref.Resolve(world) == ship;

        /// <summary>
        /// The ship's answer to a Lift from <paramref name="requester"/> to <paramref name="lane"/>: a boat per stowed squad of the requester (as the stock allows). True when a
        /// wave was launched; false, with nothing changed, when this node cannot create, the ship cannot launch, nothing of the requester's is stowed aboard, or no boat is left.
        /// </summary>
        public static bool Answer(EntityRepository world, Entity ship, Entity requester, Vector3 lane)
        {
            if (!world.Bus.IsRegisteredManaged<EntityCreationRequest>() || !world.HasComponent<UnitRoster>(requester)) return false;
            if (!DroneStocks.TryRead(world, ship, out var stock) || !world.HasComponent<SimTransform>(ship) || !world.HasComponent<EntityInfo>(ship)) return false;
            Fdp.Toolkit.Tkb.Domain.DroneHqDto? hqType = null;
            if (Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, ship, out var template)) hqType = template.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>();
            if (!DroneHqs.CanLaunch(world, ship, OneManCommand.Now(world), hqType)) return false;
            int shipNid = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, ship);
            if (shipNid == 0 || !world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return false;
            var db = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (db == null) return false;

            string wave = WaveName((string)world.GetComponentRO<EntityInfo>(ship).Name, stock.Launched + 1);
            var names = new List<string>();
            var types = new List<long>();
            var loads = new List<object?>();
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(requester);
            for (int i = 0; i < roster.Count && names.Count < MaxWaveBoats; i++)
            {
                var squad = roster.SubordinateEntities[i];
                if (squad.IsNull || !world.IsAlive(squad) || !StowedOn(world, squad, ship) || !world.HasComponent<TkbIdentity>(squad)) continue;
                long boat = FirstBoat(in stock);
                if (boat == 0) break;   // short stock: the rest stay stowed and the request is asked again (A5)
                int squadNid = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, squad);
                if (squadNid == 0) continue;
                if (!db.TryGetByType((long)world.GetComponentRO<TkbIdentity>(squad).TkbType, out var squadType)
                    || squadType?.GetDescriptor<Hrot.Map.Definitions.Tkb.TkbCompositionDef>() is not { } comp) continue;
                var members = Hrot.Map.Definitions.Tkb.CompositeMembers.Of(comp, (string)world.GetComponentRO<EntityInfo>(squad).Name);
                var men = new long[members.Count];
                var manNames = new string[members.Count];
                for (int m = 0; m < members.Count; m++) { men[m] = members[m].TkbType; manNames[m] = members[m].Name; }
                // ⭐ CE-19048 — a squad too big for one boat goes in as many as it needs, evenly, all of it or none. ⛔ Before, the men past the last seat were silently never created
                int seats = PassengerSeats(db, boat), need = Math.Max(1, (men.Length + seats - 1) / seats);
                if (names.Count + need > MaxWaveBoats || !DroneStocks.TryTake(ref stock, boat, need)) break;
                for (int b = 0, at = 0; b < need; b++)
                {
                    int n = (men.Length - at + need - b - 1) / (need - b);
                    names.Add(BoatName(wave, boat, names.Count + 1));
                    types.Add(boat);
                    loads.Add(new Hrot.Common.EntityCreation.CarriedLoad(men[at..(at + n)], squadNid, manNames[at..(at + n)]));
                    at += n;
                }
                world.RemoveComponent<StowedAboard>(squad);   // ⭐ A6 — the men are asked for: a save from now on holds them, never the squad stowed twice
            }
            if (names.Count == 0) return false;
            var home = HoldingPoint(lane, DroneHqs.LaunchPointOf(world, ship, hqType?.LaunchForwardM ?? 6f, hqType?.LaunchSideM ?? 0f));   // ⭐ CE-13124 SR-12 — empty, they hold offshore
            string json = JsonSerializer.Serialize(new BoatWaveParamsJsonDto { Lane = lane, Home = home }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            DroneStrikeGroups.Launch(world, ship, shipNid, hqType, ref stock, wave, names.ToArray(), types.ToArray(), loads.ToArray(), BehaviorNames.BoatWave, json);
            return true;
        }

        /// <summary>⭐ <c>CE-13122</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7b, SR-9) — the landing's own fires: a wave group of <paramref name="ship"/>'s has settled (its boats are
        /// its roster, its network id exists now) ⇒ a FREE gunboat of the ship's (<see cref="SupportAsset.Gunboat"/>, not running a superior's task) supports by fire on the landing site
        /// (<see cref="LandingSiteMetres"/> inland of the lane) and shifts off it when a boat of THIS wave nears the beach. Serial (the drone HQ system's settle). The lane is the wave's own
        /// params (<paramref name="waveJson"/>). False when the ship has no free gunboat.</summary>
        public static bool CoverLanding(EntityRepository world, Entity ship, Entity group, string waveJson)
        {
            if (string.IsNullOrEmpty(waveJson) || !world.HasComponent<UnitRoster>(ship) || !world.HasComponent<SimTransform>(ship) || !world.Bus.IsRegisteredManaged<Fdp.Toolkit.Behavior.Events.AssignBehaviorEvent>()) return false;
            int waveNid = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, group);
            if (waveNid == 0) return false;
            var wave = JsonSerializer.Deserialize<BoatWaveParamsJsonDto>(waveJson, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            if (wave.Lane == Vector3.Zero) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(ship);
            for (int i = 0; i < roster.Count; i++)
            {
                var boat = roster.SubordinateEntities[i];
                if (boat.IsNull || !world.IsAlive(boat) || SupportCommandBehavior.KindOf(world, boat) != SupportAsset.Gunboat) continue;
                if (world.HasComponent<BehaviorState>(boat) && world.GetComponentRO<BehaviorState>(boat).Origin == BehaviorOrigin.Superior
                    && world.GetComponentRO<BehaviorState>(boat).ActiveBehaviorHash != BehaviorIds.None) continue;   // busy with a superior's task
                var d = wave.Lane - (Vector3)world.GetComponentRO<SimTransform>(ship).Position; d.Z = 0f;
                var inland = d.LengthSquared() < 1f ? Vector3.UnitY : Vector3.Normalize(d);
                string json = JsonSerializer.Serialize(new BoatSupportByFireParamsJsonDto
                {
                    Target = wave.Lane + inland * LandingSiteMetres, Seconds = LandingFiresSeconds, Lane = wave.Lane, Wave = waveNid,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
                world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignBehaviorEvent { Entity = boat, BehaviorName = BehaviorNames.BoatSupportByFire, JsonParams = json, Origin = BehaviorOrigin.Superior });
                return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13122</c> — the landing site lies this far (m) inland of the lane · the landing fires last this long (s).</summary>
        public const float LandingSiteMetres = 150f, LandingFiresSeconds = 600f;

        /// <summary>⭐ <c>CE-19048</c> — how many men of a load a boat type seats (the seats <c>SeatPresets.LoadSeats</c> fills); a type that states none takes them all.</summary>
        private static int PassengerSeats(Fdp.Interfaces.ITkbDatabase db, long boat)
        {
            if (!db.TryGetByType(boat, out var t) || t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>() is not { } carrier) return int.MaxValue / 2;
            int n = 0;
            foreach (var seat in carrier.Seats) if (seat.Role == SeatRole.Passenger && seat.StartWith == 0) n++;
            return n > 0 ? n : int.MaxValue / 2;
        }

        /// <summary>The first type the stock still holds (a ship's stock holds boats; ⏳ a mixed stock picks by type later).</summary>
        private static long FirstBoat(in DroneStock stock)
        {
            for (int i = 0; i < DroneStock.Slots; i++)
                if (stock.TypeAt(i) != 0 && stock.CountAt(i) > 0) return stock.TypeAt(i);
            return 0;
        }

        /// <summary>The ship's side of one frame: every open Lift in its picture answered (or left open while nothing can be launched).</summary>
        public static void AnswerLifts(EntityRepository world, Entity ship)
        {
            for (int guard = 0; guard < CommandPicture.MaxRequests; guard++)
            {
                int idx = CommandPictureOps.FirstRequest(world, ship, RequestKind.Lift);
                if (idx < 0) return;
                var request = world.GetComponentRO<CommandPicture>(ship).Requests.Items[idx];
                var from = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, request.FromNetId);
                if (from.IsNull || !Answer(world, ship, from, request.At))
                {
                    // nothing launched: drop it — the requester asks again while its squads are still stowed (A5: the wave waits for boats)
                    CommandPictureOps.Answered(world, ship, idx);
                    continue;
                }
                CommandPictureOps.Answered(world, ship, idx);
            }
        }

        /// <summary>
        /// A boat of a wave, back home and empty: taken back into its ship's stock and removed with its crew (NV-18). A damaged boat is not taken back (R-6). Its
        /// way home is its wave's last order (a move to the launch point), so a boat just launched beside the ship — empty for the frames before its men are seated —
        /// is never taken back.
        /// <para>⭐ <c>CE-13295</c> (Urban Incident §19.3) — the same rule for a STATION's vehicle (its HQ's type carries <c>StationDto</c>; a ground vehicle, or a
        /// landed helicopter): its order's destination and itself within <see cref="StationRecoverMetres"/> of the bay, at rest, nobody aboard but its seat-preset
        /// crew. Then the bay's Garage door is closed. ⭐ <c>CE-3921</c> — an aircraft of a station with a roof pad is home at the PAD
        /// (<see cref="DroneStrikeGroups.TryPadOf"/>), and no door is shut after it.</para>
        /// </summary>
        public static bool TryRecover(EntityRepository world, Entity boat)
        {
            if (world.GetLifecycleState(boat) == EntityLifecycle.TearDown || !world.HasComponent<NavigationIntent>(boat) || !world.HasComponent<NavigationStatus>(boat)) return false;
            // ⭐ CE-13444 — a taxi is put away by its own brain, once the garage door is shut (GarageNodes.In)
            if (world.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.TaxiJob>() && world.HasComponent<Fdp.Toolkit.Civilians.TaxiJob>(boat)) return false;
            bool naval = Locomotions.DomainOf(Locomotions.Of(world, boat)) == MotionDomain.Naval;
            if (naval && AirHolds.AnyLiveAboard(world, boat)) return false;
            if (world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && world.HasComponent<Fdp.Toolkit.Combat.Components.Health>(boat))
            {
                ref readonly var h = ref world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(boat);
                if (h.Current < h.Max) return false;
            }
            var ship = DroneHqs.HqOf(world, boat);
            if (ship.IsNull || !world.HasComponent<DroneStock>(ship) || !DroneHqs.Stands(world, ship) || !world.HasComponent<TkbIdentity>(boat)) return false;
            bool station = DroneStrikeGroups.IsStation(world, ship);
            if (!naval && (!station || !AtRestForTheStation(world, boat))) return false;
            var home = DroneHqs.BayPointOf(world, ship);   // ⭐ CE-2624 — the ONE bay rule (the bay-door query uses it too)
            bool atPad = false;
            if (station && Locomotions.IsAircraft(world, boat) && DroneStrikeGroups.TryPadOf(world, ship, out var pad)) { home = pad; atPad = true; }
            float radius = naval ? RecoverMetres : StationRecoverMetres;
            Vector3 to = world.GetComponentRO<NavigationIntent>(boat).FinalDestination;
            if (Flat(to, home) > radius) return false;   // not on its way home
            if (Flat(world.GetComponentRO<SimTransform>(boat).Position, home) > radius) return false;
            var stock = world.GetComponentRO<DroneStock>(ship);
            if (!DroneStocks.Put(ref stock, (long)world.GetComponentRO<TkbIdentity>(boat).TkbType, recovered: true)) return false;
            world.SetComponent(ship, stock);
            // its crew and its weapon go with it (the coxswain, the bow gunner, the pintle MG — seat presets)
            RemoveWithRiders(world, boat, naval ? "crew of a boat back in its ship's stock" : "crew of a vehicle back in its station's stock",
                             naval ? "boat back in its ship's stock" : "vehicle back in its station's stock");
            if (!naval && !atPad) AskBayDoor(world, ship);   // ⭐ CE-2624 — shut when the EQS answers (ShipToShoreSystem → ShutBayDoorWhenAnswered)
            return true;
        }

        /// <summary>⭐ <c>CE-13295</c> — how near the bay point (m) a station's vehicle, and its order's destination, must be to be taken back.</summary>
        public const float StationRecoverMetres = 6f;

        /// <summary>⭐ <c>CE-13295</c> — slower than this (m/s) a station's vehicle is at rest.</summary>
        public const float StationRestSpeed = 0.5f;

        /// <summary>
        /// ⭐ <c>CE-13295</c> — a station's vehicle may be taken back: landed, at rest, and nobody alive rides in a seat that has no preset — the ambulance's
        /// paramedic sits in a PASSENGER seat and is crew; a patient in the back is not.
        /// </summary>
        private static bool AtRestForTheStation(EntityRepository world, Entity vehicle)
        {
            if (world.IsComponentTypeRegistered<FlightState>() && world.HasComponent<FlightState>(vehicle) && world.GetComponentRO<FlightState>(vehicle).Airborne != 0) return false;
            if (world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(vehicle)
                && world.GetComponentRO<SimVelocity>(vehicle).Linear.LengthSquared() > StationRestSpeed * StationRestSpeed) return false;
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(vehicle)) return true;
            Fdp.Toolkit.Tkb.Domain.CarrierDefDto? carrier = null;
            if (Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, vehicle, out var t)) carrier = t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>();
            var seats = world.GetComponentRO<PassengerBuffer>(vehicle);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var o = seats.Passengers[i];
                if (o.IsNull || !world.IsAlive(o)) continue;
                if (carrier == null || i >= carrier.Seats.Count || carrier.Seats[i].StartWith == 0) return false;
            }
            return true;
        }

        /// <summary>⭐ <c>CE-2624</c> — the context site of a station's bay-door ask (one per station).</summary>
        public const int BayDoorSite = 0x26240001;

        /// <summary>
        /// ⭐⭐ <c>CE-2624</c> (R-2037, R-3151; Urban Incident §19.3) — asks WHICH door shuts <paramref name="station"/>'s bay (<c>FindBayDoor</c>, solved where the terrain is) — ⛔ never
        /// a walk of the brain's own terrain (it was, CE-13295). The pending child sensor on the station IS the state; <see cref="ShutBayDoorWhenAnswered"/> shuts the door on
        /// the answer and removes the sensor. An ask already pending is not repeated.
        /// </summary>
        internal static void AskBayDoor(EntityRepository world, Entity station)
        {
            if (!world.Bus.IsRegistered<DoorCommandEvent>() || !world.IsComponentTypeRegistered<EqsSensor>()   // a host with no EQS cannot ask: the door stays as it is
                || !EqsChildSensor.Find(world, station, BayDoorSite).IsNull) return;
            var config = new EqsSensor
            {
                BlueprintId = FindBayDoor.BlueprintId, Epoch = 1, SearchRadius = 0f,
                PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = station,
            };
            EqsChildSensor.Ensure(world, station, BayDoorSite, in config);
        }

        /// <summary>⭐ <c>CE-2624</c> — once <paramref name="station"/>'s bay-door ask is answered: <c>DoorCommandEvent Close</c> to the door it names (none: nothing to shut), and the
        /// ask is removed. Allocation-free while nothing is pending.</summary>
        internal static void ShutBayDoorWhenAnswered(EntityRepository world, Entity station)
        {
            if (!world.IsComponentTypeRegistered<EqsSensor>()) return;
            var child = EqsChildSensor.Find(world, station, BayDoorSite);
            if (child.IsNull || !world.HasComponent<EqsCognitiveBuffer>(child)) return;
            ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buffer.IsReady) return;
            var door = buffer.Count > 0 && buffer.GetSpanRO()[0].EntityId > 0 ? new Entity((ulong)buffer.GetSpanRO()[0].EntityId) : Entity.Null;
            EqsChildSensor.Destroy(world, child);
            GarageNodes.Shut(world, door, station);   // ⭐ CE-13444 S-2 (G5) — the one "shut it behind"
        }

        /// <summary>⭐ <c>CE-13444</c> S-2 — a vehicle and everybody in it leave the world (a boat into her ship, a car into its station or its garage). Serial code only.</summary>
        internal static void RemoveWithRiders(EntityRepository world, Entity vehicle, string whyRiders, string why)
        {
            if (world.IsComponentTypeRegistered<PassengerBuffer>() && world.HasComponent<PassengerBuffer>(vehicle))
            {
                var seats = world.GetComponentRO<PassengerBuffer>(vehicle);
                for (int i = 0; i < PassengerBuffer.Capacity; i++)
                {
                    var o = seats.Passengers[i];
                    if (!o.IsNull && world.IsAlive(o)) Remove(world, o, whyRiders);
                }
            }
            Remove(world, vehicle, why);
        }

        private static void Remove(EntityRepository world, Entity e, string why)
        {
            if (Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(world, e, why)) world.SetLifecycleState(e, EntityLifecycle.TearDown);
            else world.DestroyEntity(e);
        }

        internal static float Flat(Vector3 p, Vector3 q) { float dx = p.X - q.X, dy = p.Y - q.Y; return MathF.Sqrt(dx * dx + dy * dy); }
    }

    /// <summary>⭐ <c>CE-13111</c> — the wave's params: the lane's beach point; where an empty boat goes (⭐ CE-13124: the wave's holding point, <see cref="ShipToShore.HoldingPoint"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BoatWaveParams
    {
        public Vector3 Lane, Home;
    }

    /// <summary>⭐ <c>CE-13111</c> — the wave's state: the boats (roster slots) ordered to the beach, and those sent home; ⭐ CE-19052 — each slot's STRIP (4 bits a slot:
    /// 8 + how many half spacings it lies off the lane), kept from the run in to the way back.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BoatWaveState
    {
        public byte Out, Home;
        public uint Strips;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13111</c> (W&amp;B §10.11) — <c>BoatWave</c>, the play of a wave's group unit (its boats are its roster): each boat is sent to the lane's beach point
    /// (<c>MoveToLocation</c> — beaching is the boat's own, CE-13107: it holds <c>Unloading</c> there and its squad gets out by its SOP, B3); once no live man rides in a
    /// boat that has beached, it is sent to <c>Home</c> — ⭐ CE-13124 (SR-12): the wave's HOLDING point offshore, where it waits on call (a ship nearer than that: its launch point,
    /// where <see cref="ShipToShoreSystem"/> takes it back). Success when no boat is left.
    /// <para>⭐ The parallel rule: the group writes only its own state; each boat's move is an ORDER (a command); the boats' status and seats are reads of components
    /// the brain phase does not write.</para>
    /// </summary>
    public static class BoatWaveBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public BoatWaveParams Wave;
            public BoatWaveState State;
        }

        [BehaviorResolver(BehaviorNames.BoatWave)]
        public static void Resolve(in BoatWaveParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Wave = new BoatWaveParams { Lane = authored.Lane, Home = authored.Home };
            block.State = default;
        }

        [Behavior(BehaviorNames.BoatWave, Classes = new[] { "Unit" }, Params = typeof(BoatWaveParamsJsonDto), Categories = BehaviorCategory.Commander,
            Description = "A ship's boat wave: each boat to the beach, home once its squad is out (given by the ship).")]
        [BTreeDefinition(BehaviorNames.BoatWave, Curated = true, Group = "Library/Weapons and vehicles" /* ⭐ CE-6619 (ui, cross-lane): boats are vehicles — no Naval root folder (CE-6548, R-4184 Q-P4) */, ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Wave, bb => bb.State, Run);

        /// <summary>One tick of the wave.</summary>
        [SharedAiAction]
        public static NodeStatus Run(ref BoatWaveParams p, ref BoatWaveState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return NodeStatus.Failure;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            bool any = false;
            for (int i = 0; i < roster.Count && i < 8; i++)
            {
                var boat = roster.SubordinateEntities[i];
                if (boat.IsNull || !world.IsAlive(boat) || world.GetLifecycleState(boat) == EntityLifecycle.TearDown) continue;
                any = true;
                byte bit = (byte)(1 << i);
                if ((s.Out & bit) == 0)
                {
                    int half = StripOf(world, in roster, p.Lane, p.Home, i);
                    s.Strips = (s.Strips & ~(0xFu << (4 * i))) | ((uint)(half + 8) << (4 * i));
                    CommandOrders.Assign(world, self, boat, BehaviorNames.MoveToLocation, MoveJson(Abreast(p.Lane, p.Lane, p.Home, half)), newOrder: true);
                    s.Out |= bit;
                    continue;
                }
                if ((s.Home & bit) != 0 || !Beached(world, boat) || AirHolds.AnyLiveAboard(world, boat)) continue;
                CommandOrders.Assign(world, self, boat, BehaviorNames.MoveToLocation, MoveJson(Abreast(p.Home, p.Lane, p.Home, (int)((s.Strips >> (4 * i)) & 0xFu) - 8)), newOrder: true);
                s.Home |= bit;
            }
            return any || roster.Count == 0 ? NodeStatus.Running : NodeStatus.Success;
        }

        /// <summary>⭐⭐ <c>CE-19052</c> — how far apart (m) the boats of a wave run in, beach and hold: each its own strip of water and beach. ⛔ One beach point for all: 📐 the
        /// second boat ran into the stern of the first as it braked for the beach (8 m/s), and the first sank on the way back. Room for a boat to turn after backing off.</summary>
        public const float StripSpacingM = 25f;

        /// <summary>⭐⭐ <c>CE-19052</c> — the strip of the boat in roster slot <paramref name="slot"/>, in half spacings off the lane (two boats: −1, +1; three: −2, 0, +2):
        /// the boats keep the ORDER they lie in across the run-in now, so no two tracks cross. Same on every node; 0 B.</summary>
        internal static int StripOf(EntityRepository world, in UnitRoster roster, Vector3 lane, Vector3 home, int slot)
        {
            var across = Across(lane, home);
            float mine = Lateral(world, roster.SubordinateEntities[slot], across);
            int rank = 0, count = 0;
            for (int i = 0; i < roster.Count && i < 8; i++)
            {
                var other = roster.SubordinateEntities[i];
                if (other.IsNull || !world.IsAlive(other) || world.GetLifecycleState(other) == EntityLifecycle.TearDown) continue;
                count++;
                if (i == slot) continue;
                float at = Lateral(world, other, across);
                if (at < mine || (at == mine && i < slot)) rank++;
            }
            return 2 * rank - (count - 1);
        }

        /// <summary>⭐ <c>CE-13124</c> / <c>CE-19052</c> — <paramref name="point"/> moved <paramref name="half"/> half spacings across the run-in: a boat's own strip at the beach
        /// and at the holding point — ⛔ two hulls never park on one point.</summary>
        public static Vector3 Abreast(Vector3 point, Vector3 lane, Vector3 home, int half)
        {
            var a = Across(lane, home) * (half * 0.5f * StripSpacingM);
            return new Vector3(point.X + a.X, point.Y + a.Y, point.Z);
        }

        /// <summary>The unit vector across the run-in (from the holding point to the beach); X when the two coincide.</summary>
        private static Vector2 Across(Vector3 lane, Vector3 home)
        {
            float dx = home.X - lane.X, dy = home.Y - lane.Y, len = MathF.Sqrt(dx * dx + dy * dy);
            return len < 1e-3f ? Vector2.UnitX : new Vector2(-dy / len, dx / len);
        }

        private static float Lateral(EntityRepository world, Entity boat, Vector2 across)
        {
            if (!world.HasComponent<SimTransform>(boat)) return 0f;
            ref readonly var at = ref world.GetComponentRO<SimTransform>(boat);
            return at.Position.X * across.X + at.Position.Y * across.Y;
        }

        /// <summary>The boat has beached on the lane (CE-13107: it holds <see cref="NavigationPhase.Unloading"/> with its bow on the bed).</summary>
        public static bool Beached(EntityRepository world, Entity boat)
            => world.HasComponent<NavigationStatus>(boat) && world.GetComponentRO<NavigationStatus>(boat).Phase == NavigationPhase.Unloading;

        internal static string MoveJson(Vector3 to)
            => string.Create(CultureInfo.InvariantCulture, $"{{\"target\":[{to.X:0.##},{to.Y:0.##},{to.Z:0.##}],\"arrivalRadius\":10}}");
    }

    /// <summary>⭐ <c>CE-13112</c> — the landing's params: the lane's beach point, the give-up time (s).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AmphibiousAssaultParams
    {
        public Vector3 Lane;
        public float GiveUpSeconds;
    }

    /// <summary>⭐ <c>CE-13112</c> — the landing's state: asked (and when), when it started.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AmphibiousAssaultState
    {
        public byte Asked;
        /// <summary>The squads (roster slots) sent inland to the beach exit.</summary>
        public byte Inland;
        public SimInstant AskedAt, Since;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13112</c> (W&amp;B §10.11, NV-21, A5; first slice) — <c>AmphibiousAssault</c>, the landing force's top commander's task: it asks its superior (the ship,
    /// D-1) for a <see cref="RequestKind.Lift"/> to the lane — again every <see cref="ReaskSeconds"/> while a squad of it is still stowed (short stock: the wave waits for
    /// boats) — and is Running until every squad under it is out of its boat and at its beach EXIT, sent there as it gets out (Success), or <see cref="DefaultGiveUpSeconds"/> pass (Failure, the plan's Failed path).
    /// ⏳ the landing table (waves, H-hour) — later; the beach exit is a point ExitMetres past the lane per squad (R-4, first slice).
    /// <para>⭐ Parallel: it writes only its own state and its own report queue; its squads' marker and men are reads.</para>
    /// </summary>
    public static class AmphibiousAssaultBehavior
    {
        public const float DefaultGiveUpSeconds = 600f;
        public const float ReaskSeconds = 30f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public AmphibiousAssaultParams Landing;
            public AmphibiousAssaultState State;
        }

        [BehaviorResolver(BehaviorNames.AmphibiousAssault)]
        public static void Resolve(in AmphibiousAssaultParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Landing = new AmphibiousAssaultParams { Lane = authored.Lane, GiveUpSeconds = authored.GiveUpSeconds > 0f ? authored.GiveUpSeconds : DefaultGiveUpSeconds };
            block.State = default;
        }

        [Behavior(BehaviorNames.AmphibiousAssault, Classes = new[] { "Unit" }, Params = typeof(AmphibiousAssaultParamsJsonDto), Categories = BehaviorCategory.Commander,
            Description = "The landing force lands its stowed squads: boats asked of its ship, done when every squad is out of its boat.")]
        [BTreeDefinition(BehaviorNames.AmphibiousAssault, Curated = true, Group = "Library/Weapons and vehicles" /* ⭐ CE-6619 (ui, cross-lane): boats are vehicles — no Naval root folder (CE-6548, R-4184 Q-P4) */, ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Landing, bb => bb.State, Run);

        [SharedAiAction]
        public static NodeStatus Run(ref AmphibiousAssaultParams p, ref AmphibiousAssaultState st, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return NodeStatus.Failure;
            double t = OneManCommand.Now(world);
            var now = (SimInstant)t;
            if (st.Asked == 0) st.Since = now;
            bool stowed = AnyStowed(world, self);
            if (stowed && (st.Asked == 0 || t - (double)st.AskedAt >= ReaskSeconds))
            {
                ReportQueue.Enqueue(world, self, new CommandReport
                {
                    Kind = ReportKind.Request, Subtype = (byte)RequestKind.Lift, At = p.Lane, Radius = 30f, Count = 1, ObservedAt = now,
                }, now);
                st.AskedAt = now;
            }
            st.Asked = 1;
            // ⭐ R-4 (the review, user-approved) — OFF THE BEACH: a squad out of its boat is sent inland to the beach EXIT (ExitMetres past the lane along the
            //   run-in, the squads side by side). 📐 sr-ship-raid-quiet, first run: every man got out and then stood in the shallows at the waterline with
            //   nothing to do — a beach is the worst place to stay
            var run = RunIn(world, self, p.Lane);
            var across = new Vector3(-run.Y, run.X, 0f);
            bool allAtExit = true;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            int squads = 0;
            for (int i = 0; i < roster.Count && i < 8; i++)
            {
                var squad = roster.SubordinateEntities[i];
                if (squad.IsNull || !world.IsAlive(squad) || !world.HasComponent<UnitRoster>(squad)) continue;
                squads++;
                var exit = p.Lane + run * ExitMetres + across * ((i - (roster.Count - 1) * 0.5f) * ExitSpacingMetres);
                byte bit = (byte)(1 << i);
                if ((st.Inland & bit) == 0)
                {
                    allAtExit = false;
                    if (!world.HasComponent<StowedAboard>(squad) && Out(world, squad))
                    {
                        // ⭐ CE-19048 — off the beach IN LINE: a file or a wedge puts its rear men behind the leader, which here is out at sea (📐 a team waded back to 1.2 m and swam)
                        CommandOrders.Assign(world, self, squad, BehaviorNames.SquadMarch, JsonSerializer.Serialize(new SquadMarchParamsJsonDto
                        {
                            Objective = exit, Shape = 2, Spacing = ExitLineSpacingMetres, ArrivalRadius = ExitArrivalMetres,
                        }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
                        st.Inland |= bit;
                    }
                    continue;
                }
                if (!Near(world, squad, exit, ExitArrivalMetres * 2f)) allAtExit = false;
            }
            if (!stowed && squads > 0 && allAtExit) return NodeStatus.Success;
            return t - (double)st.Since >= p.GiveUpSeconds ? NodeStatus.Failure : NodeStatus.Running;
        }

        /// <summary>How far past the lane's beach point (m) the beach exit lies, how far apart the squads' exits are, and how near counts as there.</summary>
        public const float ExitMetres = 40f, ExitSpacingMetres = 30f, ExitArrivalMetres = 8f, ExitLineSpacingMetres = 3f;   // ⭐ CE-19048 — a squad in line is 24 m wide

        /// <summary>The run-in direction (flat): from the ship (the landing force's superior, D-1) to the lane; +Y when there is no ship.</summary>
        public static Vector3 RunIn(EntityRepository world, Entity self, Vector3 lane)
        {
            var ship = world.HasComponent<UnitSubordinate>(self) ? world.GetComponentRO<UnitSubordinate>(self).Commander : Entity.Null;
            if (ship.IsNull || !world.IsAlive(ship) || !world.HasComponent<SimTransform>(ship)) return Vector3.UnitY;
            var d = lane - (Vector3)world.GetComponentRO<SimTransform>(ship).Position;
            d.Z = 0f;
            return d.LengthSquared() < 1f ? Vector3.UnitY : Vector3.Normalize(d);
        }

        /// <summary>The squad has its men (at least one in the fight) and none of them rides in a boat.</summary>
        public static bool Out(EntityRepository world, Entity squad)
        {
            ref readonly var men = ref world.GetComponentRO<UnitRoster>(squad);
            int live = 0;
            for (int k = 0; k < men.Count; k++)
            {
                var m = men.SubordinateEntities[k];
                if (m.IsNull || !world.IsAlive(m) || !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, m)) continue;
                if (!AirHolds.CarrierOf(world, m).IsNull) return false;
                live++;
            }
            return live > 0;
        }

        /// <summary>Every live man of the squad within <paramref name="metres"/> (flat) of <paramref name="at"/>.</summary>
        public static bool Near(EntityRepository world, Entity squad, Vector3 at, float metres)
        {
            ref readonly var men = ref world.GetComponentRO<UnitRoster>(squad);
            for (int k = 0; k < men.Count; k++)
            {
                var m = men.SubordinateEntities[k];
                if (m.IsNull || !world.IsAlive(m) || !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, m) || !world.HasComponent<SimTransform>(m)) continue;
                if (ShipToShore.Flat(world.GetComponentRO<SimTransform>(m).Position, at) > metres) return false;
            }
            return true;
        }

        /// <summary>A squad under <paramref name="self"/> still stowed aboard a ship.</summary>
        public static bool AnyStowed(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<StowedAboard>()) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var u = roster.SubordinateEntities[i];
                if (!u.IsNull && world.IsAlive(u) && world.HasComponent<StowedAboard>(u)) return true;
            }
            return false;
        }

    }

    /// <summary>
    /// ⭐ <c>CE-13111</c> — the ships' side of ship-to-shore, SERIAL (it writes the ship's stock and picture, removes a squad's marker and asks creation): every ship with a
    /// carrier stock whose brain is here answers its Lifts; every empty boat of a wave back home is taken back. Gated on the brain's authority, as
    /// <see cref="DroneStrikeGroupSystem"/> (which gives a launched wave its boats and its play, and dissolves it when empty).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class ShipToShoreSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _ships, _boats, _stocks;

        public ShipToShoreSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        /// <summary>Diagnostics — boats taken back.</summary>
        [field: WorldDerived("diagnostic counter")] public int Recovered { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository world || !world.IsComponentTypeRegistered<DroneStock>()) return;
            if (world.IsComponentTypeRegistered<CommandPicture>())
            {
                _ships ??= world.Query().With<DroneStock>().With<CommandPicture>().Build();
                foreach (var ship in _ships)
                    if (!_gateOnAuthority || world.HasAuthority<DroneStock>(ship)) ShipToShore.AnswerLifts(world, ship);
            }
            if (world.IsComponentTypeRegistered<DroneHqLink>() && world.IsComponentTypeRegistered<NavigationIntent>())
            {
                _boats ??= world.Query().With<DroneHqLink>().With<NavigationIntent>().With<SimTransform>().Build();
                foreach (var boat in _boats)
                    if (ShipToShore.TryRecover(world, boat)) Recovered++;
            }
            // ⭐ CE-2624 — a station's bay door shuts on the EQS answer to the ask its recovery made
            _stocks ??= world.Query().With<DroneStock>().Build();
            foreach (var hq in _stocks)
                if (!_gateOnAuthority || world.HasAuthority<DroneStock>(hq)) ShipToShore.ShutBayDoorWhenAnswered(world, hq);
        }
    }
}

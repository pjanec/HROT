using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>The outcome of <see cref="Embarkation.TryEmbark"/>.</summary>
    public enum EmbarkResult : byte
    {
        /// <summary>The passenger is now aboard.</summary>
        Applied,
        /// <summary>The passenger was already aboard this vehicle — nothing to write.</summary>
        AlreadyAboard,
        /// <summary>The vehicle has no free seat.</summary>
        Full,
        /// <summary>Either entity is gone, the vehicle carries no passengers, or either is a body-less UNIT (a squad's commander,
        /// <c>UnitEntity</c>), which neither takes a seat nor carries anyone.</summary>
        Invalid,
        /// <summary>⭐ <c>CE-3623</c> ② — boarding would nest more than <see cref="Riding.MaxDepth"/> carriers deep (<see cref="Riding.MayBoard"/>). ⛔ Appended.</summary>
        TooDeep,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3110</c> I-2a (R-224) — THE embarkation rules: the one place that writes a vehicle's <see cref="PassengerBuffer"/>, a
    /// passenger's <see cref="IsEmbarkedTag"/> and the capabilities boarding strips. Its callers: <c>EmbarkationSystem</c> (the
    /// commands, applied on the vehicle's owner) and scenario load (genesis, inside its own transaction). ⛔ It used to be written three
    /// times (<c>EmbarkExecutor</c>, <c>EditorCargoSystem</c>, genesis) and left twice, and the copies disagreed.
    /// 📄 docs/DESIGN_Entity_Interactions.md §7, §7.1a.
    /// </summary>
    public static class Embarkation
    {
        /// <summary>Hull radius assumed when the vehicle has no collider (m).</summary>
        public const float DefaultHullRadius = 2f;
        /// <summary>Gap between the hull and the dismounted column (m).</summary>
        public const float DismountClearance = 1.5f;
        /// <summary>Spacing of the dismounted column along the vehicle (m).</summary>
        public const float DismountSpacing = 1.5f;

        /// <summary>⭐ <c>CE-3110</c> I-2b — NED's <c>dtPassengerBuffer</c>: the vehicle's passenger list is published under this key (Brain
        /// group), and only its owner arbitrates a boarding. A rail pins it to <c>EDescriptorType</c> (as the door's ordinal is).</summary>
        public const long PassengerBufferDescriptorOrdinal = 131;
        /// <summary>NED's <c>dtWorldPos</c>: the node owning a passenger's POSITION is the one that places it beside the hull.</summary>
        public const long PositionDescriptorOrdinal = 2;

        public static readonly long PassengerBufferKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(PassengerBufferDescriptorOrdinal, 0);
        public static readonly long PositionKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(PositionDescriptorOrdinal, 0);

        /// <summary>The capabilities a seat takes away (and leaving gives back).</summary>
        public const ActorCapabilities StrippedAboard = ActorCapabilities.CanMove | ActorCapabilities.CanShoot;

        /// <summary>
        /// True when THIS node arbitrates boarding for <paramref name="vehicle"/> (R-224: the vehicle's owner). With no
        /// <see cref="NetworkAuthority"/> (one node, the editor) every vehicle is ours — ⛔ except a GHOST, a replica whose master has not
        /// arrived (applying there would fork the passenger list). ⭐ I-2b: the owner of <see cref="PassengerBufferKey"/> (the vehicle's
        /// brain group), as doors gate on theirs (<c>DoorCommandSystem.OwnsDoor</c>).
        /// </summary>
        public static bool OwnsVehicle(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsAlive(vehicle) || !repo.HasComponent<PassengerBuffer>(vehicle)) return false;
            if (!(repo.IsComponentTypeRegistered<NetworkAuthority>() && repo.HasComponent<NetworkAuthority>(vehicle))
                && repo.GetLifecycleState(vehicle) == EntityLifecycle.Ghost) return false;
            return Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, vehicle, PassengerBufferKey);
        }

        /// <summary>True when this node owns <paramref name="passenger"/>'s position (it places a leaving body). With no
        /// <see cref="NetworkAuthority"/> (one node), always.</summary>
        public static bool OwnsPosition(EntityRepository repo, Entity passenger)
            => Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, passenger, PositionKey);

        /// <summary>⭐ I-2c (R-271) — true when this node owns <paramref name="passenger"/>'s <c>Health</c> (Brain group): the node that applies
        /// its death. The same gate as <c>HealthApplicationSystem</c> (no <see cref="NetworkAuthority"/> ⇒ ours).</summary>
        public static bool OwnsHealth(EntityRepository repo, Entity passenger)
            => Has<Fdp.Toolkit.Combat.Components.Health>(repo, passenger)
               && !(Has<NetworkAuthority>(repo, passenger) && !repo.HasAuthority<Fdp.Toolkit.Combat.Components.Health>(passenger));

        /// <summary>Is <paramref name="passenger"/> in <paramref name="vehicle"/>'s list?</summary>
        public static bool IsAboard(EntityRepository repo, Entity passenger, Entity vehicle)
            => SlotOf(repo, passenger, vehicle) >= 0;

        /// <summary>
        /// ⭐ <c>CE-2151</c> (R-2009) — how many plain boardings <paramref name="vehicle"/> takes: its type's <see cref="SeatRole.Passenger"/>
        /// seats (<see cref="CarrierSeats"/>, from <c>Gen.Carrier</c>). A buffer with no declared seats (a test or hand-built world) keeps the
        /// list's <see cref="PassengerBuffer.UndeclaredSeats"/>; no buffer = 0.
        /// </summary>
        public static int CapacityOf(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsAlive(vehicle) || !Has<PassengerBuffer>(repo, vehicle)) return 0;
            return Has<CarrierSeats>(repo, vehicle) ? repo.GetComponentRO<CarrierSeats>(vehicle).PassengerSeats : PassengerBuffer.UndeclaredSeats;
        }

        /// <summary>Boards <paramref name="passenger"/> onto <paramref name="vehicle"/>: the list, the tag, the stripped capabilities.
        /// Idempotent — a passenger already aboard is <see cref="EmbarkResult.AlreadyAboard"/> (its own side is made consistent).</summary>
        /// <remarks>⭐ <c>CE-2151</c> B-b (R-2009 B4) — a SEAT (<see cref="FreeSeat"/>): the first free one whose role is
        /// <paramref name="role"/>, else a free passenger seat (a passenger seat takes anyone, a crew seat only its role). The list is
        /// seat-indexed — leaving empties the seat in place.</remarks>
        /// <para>⭐ <c>CE-2152</c> C-a (R-2009 C3, R-2011 C5) — onto a PERSON carrier (<see cref="PersonCarrier"/>) only an INCAPACITATED
        /// passenger boards, and only while the carrier is in the fight himself; else <see cref="EmbarkResult.Invalid"/>. Its
        /// <paramref name="mode"/> is <see cref="CarryMode.Carried"/> or <see cref="CarryMode.Dragged"/> (a seated request is carried); onto a
        /// vehicle it is always <see cref="CarryMode.Seated"/>.</para>
        public static EmbarkResult TryEmbark(EntityRepository repo, Entity passenger, Entity vehicle, SeatRole role = SeatRole.Passenger,
            CarryMode mode = CarryMode.Seated, Entity assistant = default)
        {
            var result = Check(repo, passenger, vehicle, role, ref mode, assistant, out int seat);
            if (result == EmbarkResult.AlreadyAboard)
            {
                // ⭐ Initial state S5 (📄 docs/UX/DESIGN_Initial_State.md §3 "Carried by … as", §4.1) — a man already carried by a PERSON who is
                //   asked for another way of carrying (mode or second man) is RE-CARRIED in his seat: the one embark command, no second op.
                var recarry = Recarry(repo, passenger, vehicle, seat, mode, assistant, apply: true);
                if (recarry != EmbarkResult.AlreadyAboard) return recarry;
                Board(repo, passenger, vehicle, seat);
                return result;
            }
            if (result != EmbarkResult.Applied) return result;
            // ⭐⭐ SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-182) — an ITEM aboard ANOTHER carrier MOVES: out of that list in place
            //   (Unlist — no Leave: it is not set down, it changes hands), then seated here. 📐 Before, it stayed listed on the old carrier too (two lists named it).
            //   The old list is dropped where this node owns it; elsewhere its owner's list keeps it until it hears (EmbarkedStateSystem re-tags by the newest list).
            if (Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger) && Has<IsEmbarkedTag>(repo, passenger)
                && repo.GetComponentRO<IsEmbarkedTag>(passenger).VehicleEntity is var from && from != vehicle && OwnsVehicle(repo, from))
                Unlist(repo, passenger, from);
            // ⭐ CE-3737 — boarding a boat FROM THE WATER seats him as always; the climb over the side is the MUSCLE's (CarrySystem: it sees a man just seated who is
            //   still in the water and plays the OverSide crossing to his seat) — ⛔ this runs on the carrier's owner, which may be the brain: it reads no terrain (R-2037)
            return Seat(repo, passenger, vehicle, seat, mode, assistant);
        }

        /// <summary>
        /// ⭐ SD-S5e (§3.10b D-172 / D-182) — <paramref name="thing"/> out of <paramref name="carrier"/>'s list IN PLACE: its seat empties (no compaction),
        /// the count drops, a person's team load ends and his fire comes back — but it is NOT set down (its tag is left for the next owner: a boarding
        /// re-tags it, a deletion removes it). The move between carriers (<see cref="TryEmbark"/>) and a device taken away (<c>DeviceEquip.TakeAway</c>)
        /// use it. False when the list does not hold it. Call it on the node that owns the list (<see cref="OwnsVehicle"/>).
        /// </summary>
        public static bool Unlist(EntityRepository repo, Entity thing, Entity carrier)
        {
            int slot = SlotOf(repo, thing, carrier);
            if (slot < 0) return false;
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(carrier);
            buffer.Passengers[slot] = Entity.Null;
            buffer.SetMode(slot, CarryMode.Seated);
            if (buffer.Count > 0) buffer.Count--;
            if (IsPersonCarrier(repo, carrier)) DropAssistant(repo, carrier);
            ReleaseCarrier(repo, carrier);
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-1152</c> (DESIGN_Entity_Control §8h U-5/U-6) — <see cref="TryEmbark"/>'s checks WITHOUT seating anyone: what it would answer
        /// (<see cref="EmbarkResult.Applied"/> = it would board). ⭐ One rule, no copy: <see cref="TryEmbark"/> runs exactly this check and
        /// only then seats. Reads only replicated components (the passenger list, the seats, health and the injury band, the weapon
        /// system's kinds), so a station predicting the use key and the brain deciding it agree.
        /// </summary>
        public static EmbarkResult CanEmbark(EntityRepository repo, Entity passenger, Entity vehicle, SeatRole role = SeatRole.Passenger,
            CarryMode mode = CarryMode.Seated, Entity assistant = default)
        {
            var result = Check(repo, passenger, vehicle, role, ref mode, assistant, out int seat);
            return result == EmbarkResult.AlreadyAboard ? Recarry(repo, passenger, vehicle, seat, mode, assistant, apply: false) : result;
        }

        /// <summary>
        /// ⭐ Initial state S5 (📄 docs/UX/DESIGN_Initial_State.md §3, §4.1; ui NOTE_Ui_To_Backend_Carry_Mode_And_Damage ①) — how a man ALREADY
        /// carried by a person (<paramref name="vehicle"/> a <see cref="PersonCarrier"/>, seat <paramref name="seat"/>) is carried from now on.
        /// A request that names no way (<see cref="CarryMode.Seated"/>, no second man) changes nothing — so a repeated plain embark stays
        /// idempotent. <see cref="CarryMode.Carried"/> / <see cref="CarryMode.Dragged"/> take no second man (the one he had lets go);
        /// <see cref="CarryMode.Stretcher"/> needs one — the one already holding the rear, or a <see cref="FitAssistant"/>.
        /// Answers <see cref="EmbarkResult.AlreadyAboard"/> (nothing to change), <see cref="EmbarkResult.Applied"/> (re-carried — written
        /// only when <paramref name="apply"/>) or <see cref="EmbarkResult.Invalid"/>. A carried WEAPON, or a man in a vehicle, is never re-carried.
        /// </summary>
        private static EmbarkResult Recarry(EntityRepository repo, Entity passenger, Entity vehicle, int seat, CarryMode mode, Entity assistant, bool apply)
        {
            if (mode == CarryMode.Seated && assistant.IsNull) return EmbarkResult.AlreadyAboard;
            if (!IsPersonCarrier(repo, vehicle) || Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger)) return EmbarkResult.AlreadyAboard;
            if (mode == CarryMode.Seated) mode = CarryMode.Carried;
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            var current = list.ModeOf(seat);
            var holding = list.Assistant;
            if (mode == CarryMode.Stretcher)
            {
                if (assistant.IsNull) return EmbarkResult.Invalid;   // ⛔ no stretcher with one man
                if (assistant != holding && !FitAssistant(repo, vehicle, passenger, assistant)) return EmbarkResult.Invalid;
            }
            else if (!assistant.IsNull) return EmbarkResult.Invalid;   // a one-man carry takes no second man
            if (mode == current && assistant == holding) return EmbarkResult.AlreadyAboard;
            if (!apply) return EmbarkResult.Applied;
            if (holding != assistant) DropAssistant(repo, vehicle);
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(vehicle);
            buffer.SetMode(seat, mode);
            if (!assistant.IsNull && holding != assistant) { buffer.Assistant = assistant; Assist(repo, assistant, vehicle); }
            Board(repo, passenger, vehicle, seat);   // the tag's mode follows the list
            return EmbarkResult.Applied;
        }

        /// <summary>The one boarding rule: the result, the seat it would take (or the one it already holds) and the carry mode.</summary>
        private static EmbarkResult Check(EntityRepository repo, Entity passenger, Entity vehicle, SeatRole role,
            ref CarryMode mode, Entity assistant, out int seat)
        {
            seat = -1;
            if (!repo.IsAlive(passenger) || !repo.IsAlive(vehicle) || !repo.HasComponent<PassengerBuffer>(vehicle)) return EmbarkResult.Invalid;
            // ⭐ CE-3110 (R-272) — a UNIT is not a physical actor: it takes no seat and carries nobody (its members do the boarding).
            if (Has<Fdp.Core.CommandHierarchy.UnitEntity>(repo, passenger) || Has<Fdp.Core.CommandHierarchy.UnitEntity>(repo, vehicle)) return EmbarkResult.Invalid;
            int aboard = SlotOf(repo, passenger, vehicle);
            if (aboard >= 0) { seat = aboard; return EmbarkResult.AlreadyAboard; }
            if (!Riding.MayBoard(repo, vehicle)) return EmbarkResult.TooDeep;   // ⭐ CE-3623 ②
            // ⭐⭐ Team carry T-a (R-2017 T4; DESIGN_Entity_Interactions §7.5.3) — a STRETCHER and a TWO-MAN weapon need a named, fit second
            //   man; every other load refuses one. Only a person carries a team load.
            bool team = IsPersonCarrier(repo, vehicle) && (mode == CarryMode.Stretcher || IsTwoManWeapon(repo, passenger));
            if (team ? !FitAssistant(repo, vehicle, passenger, assistant) : !assistant.IsNull) return EmbarkResult.Invalid;
            if (mode == CarryMode.Stretcher && (!IsPersonCarrier(repo, vehicle) || Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger))) return EmbarkResult.Invalid;
            // ⭐⭐ Weapon systems WS-2 (W-B, R-2016; DESIGN_Weapon_Systems §6) — a WEAPON SYSTEM boards a Station seat whose Accepts
            //   shares one of its mount kinds — never a seat for a man; onto a PERSON only a portable one, and only while he is in the fight.
            if (Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger))
            {
                var kinds = repo.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(passenger);
                if (IsPersonCarrier(repo, vehicle)
                    && (kinds.Portable == (byte)Fdp.Toolkit.Tkb.Domain.WeaponPortability.Static || !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, vehicle)))
                    return EmbarkResult.Invalid;
                int station = FreeStation(repo, vehicle, kinds.MountKinds);
                if (station == -2) return EmbarkResult.Invalid;   // no station on this type accepts it
                if (station < 0) return EmbarkResult.Full;
                seat = station;
                mode = IsPersonCarrier(repo, vehicle) ? CarryMode.Carried : CarryMode.Seated;
                return EmbarkResult.Applied;
            }
            if (role == SeatRole.Station) return EmbarkResult.Invalid;   // ⭐ WS-2 — a station holds a weapon, never a man
            if (IsPersonCarrier(repo, vehicle))
            {
                // ⭐ CE-2152 (R-2009 C3) — a person carries only a man DOWN, and only while he is in the fight himself. ⭐⭐ R-4483 (user, 2027-01-02) — DOWN is
                //   incapacitated OR DEAD: the dead go by the same stretchers (R-4462, CE-13462). A standing man is still refused
                if (!(Fdp.Toolkit.Combat.Injury.IsIncapacitated(repo, passenger) || !Fdp.Toolkit.Combat.CombatLife.IsAlive(repo, passenger))
                    || !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, vehicle))
                    return EmbarkResult.Invalid;
                // ⭐⭐ CE-18121 — ⛔ never out of another's hands, nor out of a seat: whoever has him keeps him until he sets him down. 📐 ir-incident-medics: both medics raised him in one tick,
                //   both were granted, two lists named him; he jumped between them every frame and the second medic stood there for good
                if (HeldBy(repo, passenger, vehicle)) return EmbarkResult.Invalid;
                if (mode == CarryMode.Seated) mode = CarryMode.Carried;
            }
            else mode = CarryMode.Seated;
            seat = SeatFor(repo, passenger, vehicle, role);   // ⭐ CE-2151 — the type's seats, by role; CE-13375 — a prisoner in the back
            // ⭐ CE-3759 — a man already STANDING in the vehicle sits down on the free seat nearest him (he walked to it)
            if (role == SeatRole.Passenger && VehicleCabins.StandsIn(repo, passenger) == vehicle && !Fdp.Toolkit.Civilians.CustodyRules.InCustody(repo, passenger)
                && VehicleCabins.NearestFreeSeat(repo, vehicle, repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(passenger).Local, out _) is var beside && beside >= 0) seat = beside;
            return seat < 0 ? EmbarkResult.Full : EmbarkResult.Applied;
        }

        /// <summary>⭐ <c>CE-18121</c> — does a living carrier other than <paramref name="but"/> hold <paramref name="man"/> (his tag names it, and its list names him)?</summary>
        private static bool HeldBy(EntityRepository repo, Entity man, Entity but)
            => Has<IsEmbarkedTag>(repo, man) && repo.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity is var holder
               && !holder.IsNull && holder != but && repo.IsAlive(holder) && IsAboard(repo, man, holder);

        /// <summary>The reach (m) within which a team load's second man must stand by the carrier (R-2017 T4).</summary>
        public const float AssistantReach = 2f;

        /// <summary>⭐ T-a — is <paramref name="e"/> a weapon system two men carry (<c>Portable = TwoMan</c>)?</summary>
        public static bool IsTwoManWeapon(EntityRepository repo, Entity e)
            => Fdp.Toolkit.Combat.Items.IsMountable(repo, e)
               && repo.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(e).Portable == (byte)Fdp.Toolkit.Tkb.Domain.WeaponPortability.TwoMan;

        /// <summary>
        /// ⭐⭐ Team carry T-a (R-2017 T4) — may <paramref name="assistant"/> take the rear of <paramref name="carrier"/>'s team load? Alive and
        /// in the fight; neither the carrier nor the load; carrying nothing and aboard nothing and assisting nobody; the carrier's side (where
        /// both say); within <see cref="AssistantReach"/> of him.
        /// </summary>
        public static bool FitAssistant(EntityRepository repo, Entity carrier, Entity load, Entity assistant)
        {
            if (assistant.IsNull || !repo.IsAlive(assistant) || assistant == carrier || assistant == load) return false;
            if (!Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, assistant)) return false;
            if (Has<IsEmbarkedTag>(repo, assistant) || Has<IsAssistingTag>(repo, assistant) || !LoadOf(repo, assistant).IsNull) return false;
            if (Has<Fdp.Core.EntityInfo>(repo, assistant) && Has<Fdp.Core.EntityInfo>(repo, carrier)
                && !repo.GetComponentRO<Fdp.Core.EntityInfo>(assistant).ForceId.Equals(repo.GetComponentRO<Fdp.Core.EntityInfo>(carrier).ForceId))
                return false;
            if (Has<SimTransform>(repo, assistant) && Has<SimTransform>(repo, carrier)
                && Vector3.Distance(repo.GetComponentRO<SimTransform>(assistant).Position, repo.GetComponentRO<SimTransform>(carrier).Position) > AssistantReach)
                return false;
            return true;
        }

        /// <summary>⭐ T-a — <paramref name="carrier"/>'s second man, or null.</summary>
        public static Entity AssistantOf(EntityRepository repo, Entity carrier)
            => Has<PassengerBuffer>(repo, carrier) ? repo.GetComponentRO<PassengerBuffer>(carrier).Assistant : Entity.Null;

        /// <summary>
        /// ⭐ T-a — THE assistant-side writer (the <see cref="Board"/> of the second man): the tag naming his carrier, his fire and his own
        /// movement off (T5: hands full; T3: he is placed at the rear handle). Two callers, as for <see cref="Board"/>: the deciding node at
        /// once and every node from the list. Idempotent.
        /// </summary>
        public static void Assist(EntityRepository repo, Entity assistant, Entity carrier)
        {
            if (!repo.IsAlive(assistant) || !repo.IsComponentTypeRegistered<IsAssistingTag>()) return;
            if (Has<ActorCapabilityState>(repo, assistant)) repo.GetComponentRW<ActorCapabilityState>(assistant).Capabilities &= ~StrippedAboard;
            repo.SetComponent(assistant, new IsAssistingTag { Carrier = carrier });
        }

        /// <summary>⭐ T-a — the second man lets go: the tag gone, his fire and movement back while he is in the fight (T5, T6).</summary>
        public static void ReleaseAssistant(EntityRepository repo, Entity assistant)
        {
            if (!repo.IsAlive(assistant)) return;
            if (Has<ActorCapabilityState>(repo, assistant) && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, assistant))
                repo.GetComponentRW<ActorCapabilityState>(assistant).Capabilities |= StrippedAboard;
            if (Has<IsAssistingTag>(repo, assistant)) repo.RemoveComponent<IsAssistingTag>(assistant);
        }

        /// <summary>⭐ T-a — the carrier's list drops its second man (the load is gone or put down); he is released at once here and on
        /// every other node from the list.</summary>
        private static void DropAssistant(EntityRepository repo, Entity carrier)
        {
            if (!Has<PassengerBuffer>(repo, carrier)) return;
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(carrier);
            var assistant = buffer.Assistant;
            if (assistant.IsNull) return;
            buffer.Assistant = Entity.Null;
            ReleaseAssistant(repo, assistant);
        }

        /// <summary>
        /// ⭐⭐ WS-4 (W-I) — <paramref name="passenger"/> boards seat <paramref name="seat"/> of <paramref name="vehicle"/> exactly: a weapon
        /// system only a station that accepts it, a man only a seat that is no station. ⭐ The preset path (<c>SeatPresetSystem</c>) and a
        /// scenario load (the saved seat) — the seat is the TYPE's, not the first free one of a role. Same results as
        /// <see cref="TryEmbark"/>; <see cref="EmbarkResult.Full"/> when that seat is taken.
        /// </summary>
        public static EmbarkResult TryEmbarkAt(EntityRepository repo, Entity passenger, Entity vehicle, int seat)
            => TryEmbarkAt(repo, passenger, vehicle, seat, CarryMode.Seated, Entity.Null);

        /// <summary>
        /// ⭐ Initial state S1 (📄 docs/UX/DESIGN_Initial_State.md §2.2, R-4137) — <see cref="TryEmbarkAt(EntityRepository, Entity, Entity, int)"/> with the
        /// SAVED carry mode and second man, so a scenario load boards a casualty on a stretcher as it was saved, not seated. On a person
        /// carrier a man rides <paramref name="mode"/> (<see cref="CarryMode.Seated"/> ⇒ carried; a stretcher with no living second man ⇒
        /// carried); on a vehicle always seated, and no assistant.
        /// </summary>
        public static EmbarkResult TryEmbarkAt(EntityRepository repo, Entity passenger, Entity vehicle, int seat, CarryMode mode, Entity assistant)
        {
            if (!repo.IsAlive(passenger) || !repo.IsAlive(vehicle) || !repo.HasComponent<PassengerBuffer>(vehicle)) return EmbarkResult.Invalid;
            if (Has<Fdp.Core.CommandHierarchy.UnitEntity>(repo, passenger) || Has<Fdp.Core.CommandHierarchy.UnitEntity>(repo, vehicle)) return EmbarkResult.Invalid;
            int aboard = SlotOf(repo, passenger, vehicle);
            if (aboard >= 0) { Board(repo, passenger, vehicle, aboard); return EmbarkResult.AlreadyAboard; }
            if (!Riding.MayBoard(repo, vehicle)) return EmbarkResult.TooDeep;   // ⭐ CE-3623 ②
            int seats = Has<CarrierSeats>(repo, vehicle) ? System.Math.Min((int)repo.GetComponentRO<CarrierSeats>(vehicle).SeatCount, PassengerBuffer.Capacity)
                                                         : PassengerBuffer.UndeclaredSeats;
            if (seat < 0 || seat >= seats) return EmbarkResult.Invalid;
            bool station = Has<CarrierStations>(repo, vehicle) && repo.GetComponentRO<CarrierStations>(vehicle).IsStation(seat);
            if (Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger))
            {
                if (!station || (repo.GetComponentRO<CarrierStations>(vehicle).Seats[seat].Accepts
                                 & repo.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(passenger).MountKinds) == 0) return EmbarkResult.Invalid;
            }
            else if (station) return EmbarkResult.Invalid;
            if (!repo.GetComponentRO<PassengerBuffer>(vehicle).Passengers[seat].IsNull) return EmbarkResult.Full;
            if (!IsPersonCarrier(repo, vehicle)) return Seat(repo, passenger, vehicle, seat, CarryMode.Seated);
            if (Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger) || mode == CarryMode.Seated) mode = CarryMode.Carried;
            bool team = mode == CarryMode.Stretcher || IsTwoManWeapon(repo, passenger);
            if (!team || assistant.IsNull || !repo.IsAlive(assistant) || assistant == passenger || assistant == vehicle) assistant = Entity.Null;
            if (mode == CarryMode.Stretcher && assistant.IsNull) mode = CarryMode.Carried;   // ⛔ no stretcher with one man
            return Seat(repo, passenger, vehicle, seat, mode, assistant);
        }

        private static EmbarkResult Seat(EntityRepository repo, Entity passenger, Entity vehicle, int seat, CarryMode mode, Entity assistant = default)
        {
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(vehicle);
            buffer.Passengers[seat] = passenger;
            buffer.SetMode(seat, mode);   // ⭐ CE-2152 (R-2011 C5) — in the list, so every node derives the tag's mode from it
            buffer.Count++;
            if (!assistant.IsNull) buffer.Assistant = assistant;   // ⭐ T-a (T1) — in the list too
            Board(repo, passenger, vehicle, seat);
            if (!assistant.IsNull) Assist(repo, assistant, vehicle);
            return EmbarkResult.Applied;
        }

        /// <summary>⭐ WS-2 — is <paramref name="e"/> a weapon system (its type declares <c>Gen.WeaponSystem</c>)?</summary>
        public static bool IsWeaponSystem(EntityRepository repo, Entity e) => Fdp.Toolkit.Combat.WeaponSystems.IsWeaponSystem(repo, e);   // ⭐ C1 CC-3 — the ONE test

        /// <summary>
        /// ⭐⭐ Weapon systems WS-2 (W-B) — the first free <see cref="SeatRole.Station"/> of <paramref name="vehicle"/> whose <c>Accepts</c>
        /// shares a kind with <paramref name="mountKinds"/> (a weapon's <c>MountKinds</c>); −1 when such a station exists but is taken,
        /// −2 when none on the type accepts it.
        /// </summary>
        public static int FreeStation(EntityRepository repo, Entity vehicle, byte mountKinds)
        {
            if (!repo.IsAlive(vehicle) || !Has<PassengerBuffer>(repo, vehicle) || !Has<CarrierStations>(repo, vehicle)) return -2;
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            ref readonly var stations = ref repo.GetComponentRO<CarrierStations>(vehicle);
            bool any = false, anyHidden = false;
            int hidden = -1;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                if (!stations.IsStation(i) || (stations.Seats[i].Accepts & mountKinds) == 0) continue;
                // ⭐ CE-3233 (B-11, §7.13 ST-3/ST-9) — a hidden station is filled only when asked (CarryStations.Move) WHILE an open one on the
                //   type takes the thing (a man's hands, his back); where only a hidden one does (a car's boot takes cargo) it is the station.
                if (stations.IsConcealed(i)) { anyHidden = true; if (hidden < 0 && buffer.Passengers[i].IsNull) hidden = i; continue; }
                any = true;
                if (buffer.Passengers[i].IsNull) return i;
            }
            if (any) return -1;
            return anyHidden ? hidden : -2;
        }

        /// <summary>
        /// <paramref name="passenger"/> leaves its vehicle (<paramref name="vehicle"/>, or the one its tag names when null): out of the
        /// list, the tag gone, the capabilities back, and standing BESIDE the hull at the seat it had (the CE-321 column). False when it
        /// was not aboard.
        /// </summary>
        /// <remarks>⭐ Airborne insertion B-4 (D-8) — <paramref name="exit"/> other than <see cref="ExitKind.StepOut"/> leaves at the
        /// carrier's rope or DOOR (<paramref name="anchorIndex"/>) at its height, never beside the hull, and starts his descent
        /// (<see cref="ExitIntoDescent"/>).</remarks>
        public static bool Disembark(EntityRepository repo, Entity passenger, Entity vehicle = default,
                                     ExitKind exit = ExitKind.StepOut, byte anchorIndex = 0, Vector3 target = default)
        {
            if (!repo.IsAlive(passenger)) return false;
            if (vehicle.IsNull && Has<IsEmbarkedTag>(repo, passenger)) vehicle = repo.GetComponentRO<IsEmbarkedTag>(passenger).VehicleEntity;
            int slot = SlotOf(repo, passenger, vehicle);
            if (slot < 0) return false;
            if (exit == ExitKind.StandUp) return StandUp(repo, passenger, vehicle, slot);   // ⭐ CE-3759
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(vehicle);
            var at = exit != ExitKind.StepOut && DescentRules.DoorPoint(repo, vehicle, anchorIndex, out var door)
                ? door : LeavePoint(repo, vehicle, passenger, slot, buffer.Count);
            // ⭐ CE-3735 (§9d BW-1 / BW-2) — out of a BOAT he goes OVER THE SIDE into the water: from his seat, a crossing to the water line beside the hull (the side
            //   toward the target when one is given), then the swim rule decides swim or wade. ⛔ Never set down standing beside the hull as on land.
            // ⭐ CE-3746 (Vehicles_With_Decks H-8, slice A) — a seat a RAMP serves leaves at the lowered ramp's FOOT (EmbarkationSystem held him until it was down),
            //   in the carrier's frame at any heading — never over the side
            Fdp.Toolkit.Tkb.Domain.OpeningDto ramp = null!;
            bool overRamp = exit == ExitKind.StepOut && Has<SimTransform>(repo, vehicle) && VehicleOpeningsCatalog.RampServing(repo, vehicle, slot, out _, out ramp);
            if (overRamp)
            {
                ref readonly var hull = ref repo.GetComponentRO<SimTransform>(vehicle);
                at = hull.Position + System.Numerics.Vector3.Transform(VehicleOpeningsCatalog.RampFootLocal(ramp, slot, buffer.Count), hull.Rotation);
            }
            bool overSide = !overRamp && exit == ExitKind.StepOut && IsBoat(repo, vehicle) && Has<SimTransform>(repo, passenger);
            bool fromArms = exit == ExitKind.StepOut && LaidFromArms(repo, vehicle, passenger, slot) && Has<SimTransform>(repo, vehicle);
            Vector3 seat = overSide ? repo.GetComponentRO<SimTransform>(passenger).Position : default;
            // ⭐⭐ CE-13409 (Vehicle Appearance §6h) — out of a car through his seat's DOOR: from the seat to the ground beside it, over time
            Fdp.Toolkit.Navigation.LinkTraversal outBy = default;
            bool byDoor = exit == ExitKind.StepOut && !overSide && !fromArms && BoardingDoors.TryExit(repo, passenger, vehicle, slot, out outBy);
            if (byDoor) { seat = outBy.From; at = outBy.To; }
            if (overSide) at = WaterSide(repo, vehicle, slot, buffer.Count, target);
            buffer.Passengers[slot] = Entity.Null;   // ⭐ CE-2151 B-b — the seat empties in place (no compaction: a slot IS a seat)
            buffer.SetMode(slot, CarryMode.Seated);
            buffer.Count--;
            Leave(repo, passenger, overSide || byDoor ? seat : at);
            // ⭐ CE-3932 (note E) — laid ACROSS the carrier's path, his head to the carrier's right: his forward (UnitX) points from pelvis to head
            if (fromArms && OwnsPosition(repo, passenger))
            {
                var (_, right) = Frame(repo.GetComponentRO<SimTransform>(vehicle).Rotation);
                repo.GetComponentRW<SimTransform>(passenger).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(right.Y, right.X));
            }
            if (overSide) StartOverSide(repo, passenger, seat, at);
            if (byDoor && OwnsPosition(repo, passenger)) repo.SetComponent(passenger, outBy);
            if (exit != ExitKind.StepOut) ExitIntoDescent(repo, passenger, vehicle, exit, anchorIndex, target);
            if (IsPersonCarrier(repo, vehicle)) DropAssistant(repo, vehicle);   // ⭐ T-a — a person carries one load: the team ends with it
            ReleaseCarrier(repo, vehicle);
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3759</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e F) — out of seat <paramref name="slot"/> and still aboard, standing at the seat's place: the seat empties, he gets his legs and his
        /// weapon back, and the floor under him makes him <see cref="Fdp.Toolkit.Terrain.Aboard"/> on his own next step. False on a vehicle men do not walk about in.
        /// </summary>
        private static bool StandUp(EntityRepository repo, Entity passenger, Entity vehicle, int slot)
        {
            if (!Has<SimTransform>(repo, passenger) || VehicleCabins.Of(repo, vehicle) == null) return false;
            var at = repo.GetComponentRO<SimTransform>(passenger).Position;   // his seat's place (CE-3758): his next step puts his feet on the floor under it
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(vehicle);
            buffer.Passengers[slot] = Entity.Null;
            buffer.SetMode(slot, CarryMode.Seated);
            buffer.Count--;
            Leave(repo, passenger, at);
            return true;
        }

        /// <summary>
        /// ⭐ Airborne insertion B-4 (§1, the CE-3059 resolution) — <paramref name="passenger"/>, just out of <paramref name="vehicle"/>'s rope
        /// or door, starts coming down. The <see cref="Descent"/> is the POSITION owner's state (Muscle group), and this runs on the
        /// CARRIER's owner (R-224): when they are one node it starts here (<see cref="Descents.Start"/>); otherwise a
        /// <see cref="StartDescentCommand"/> carries it there (the interaction transport, target = the passenger) — the same split CE-3059
        /// measured for a dismount, closed for a descent by sending the decision to the node whose writes stick.
        /// </summary>
        /// <remarks>⭐ H-1 (design §6.5 D-18) — <paramref name="target"/> is a jumper's landing point (zero = none), his
        /// <c>Descent.Target</c>.</remarks>
        public static void ExitIntoDescent(EntityRepository repo, Entity passenger, Entity vehicle, ExitKind exit, byte anchorIndex,
                                           Vector3 target = default, double raisedAt = 0)
        {
            if (OwnsPosition(repo, passenger)) { Descents.Start(repo, passenger, vehicle, exit, anchorIndex, target, raisedAt); return; }
            if (repo.Bus.IsRegistered<StartDescentCommand>())
                repo.Bus.Publish(new StartDescentCommand { Passenger = passenger, Anchor = vehicle, Exit = exit, AnchorIndex = anchorIndex, Target = target, RaisedAt = raisedAt });
        }

        /// <summary>⭐ <c>CE-13447</c> — is a PERSON (or anything that is no fixed weapon or device of its own) still aboard?</summary>
        public static bool AnyoneAboard(EntityRepository repo, Entity vehicle)
        {
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            if (list.Count == 0) return false;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
                if (!list.Passengers[i].IsNull && !(repo.IsAlive(list.Passengers[i]) && Fdp.Toolkit.Combat.Items.IsMountable(repo, list.Passengers[i]))) return true;
            return false;
        }

        /// <summary>Every live passenger leaves <paramref name="vehicle"/>, in a column beside the hull (CE-321); the dead stay where
        /// they are. Returns how many left.</summary>
        /// <param name="butSeats">⭐ <c>CE-13447</c> DB-21 — bit i: the man in seat i leaves by himself (he has been told to); then the vehicle's own fixed weapons and devices stay aboard too.</param>
        public static int EjectAll(EntityRepository repo, Entity vehicle, uint butSeats = 0)
        {
            if (!repo.IsAlive(vehicle) || !repo.HasComponent<PassengerBuffer>(vehicle)) return 0;
            ref var buffer = ref repo.GetComponentRW<PassengerBuffer>(vehicle);
            int left = 0;
            int aboardCount = buffer.Count;
            // ⭐ CE-3459 (feature scenario ua-moto-parked-bomb; DESIGN_Motorcycle §9 IM-2 "ride → park → leave") — "everyone out" is the PEOPLE:
            //   a STOWED cargo station's load (the charge in the pannier, a car's boot, CE-3233 ST-9) stays aboard. ⛔ Before, the charge was set
            //   down beside the bike with the bike's velocity and drifted ~270 m before it burst.
            bool stations = Has<CarrierStations>(repo, vehicle);
            var st = stations ? repo.GetComponentRO<CarrierStations>(vehicle) : default;
            int kept = 0;
            uint keptModes = 0;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)   // ⭐ CE-2151 B-b — every seat (seats may be empty mid-list)
            {
                var passenger = buffer.Passengers[i];
                if (passenger.IsNull) continue;
                if (stations && st.IsStowed(i) && repo.IsAlive(passenger)) { kept++; keptModes |= buffer.Modes & (0b11u << (2 * i)); continue; }
                if ((butSeats & (1u << i)) != 0 || butSeats != 0 && repo.IsAlive(passenger) && Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger)) { kept++; keptModes |= buffer.Modes & (0b11u << (2 * i)); continue; }
                buffer.Passengers[i] = Entity.Null;
                if (!repo.IsAlive(passenger)) continue;   // killed aboard — skipped, not an error
                Leave(repo, passenger, LeavePoint(repo, vehicle, passenger, i, aboardCount));
                left++;
            }
            buffer.Count = kept;
            buffer.Modes = keptModes;
            if (butSeats != 0) return left;   // not empty yet: each man's own leaving does the rest
            DropAssistant(repo, vehicle);   // ⭐ T-a (T6) — the load put down, the link dropped
            ReleaseCarrier(repo, vehicle);
            return left;
        }

        /// <summary>
        /// ⭐ <c>CE-2152</c> C-b (C-b1, docs/DESIGN_Entity_Interactions.md §7.4.10) — where <paramref name="passenger"/> lands on leaving
        /// <paramref name="vehicle"/>: a PERSON carrier lays the casualty where he is held (his own position — C9 "dropped where it lies");
        /// a vehicle stands him beside the hull (<see cref="DismountPoint"/>). ⛔ C-a used the hull column for both, which jumped a
        /// dragged man sideways to the carrier's right.
        /// </summary>
        public static Vector3 LeavePoint(EntityRepository repo, Entity vehicle, Entity passenger, int index, int count)
        {
            if (!IsPersonCarrier(repo, vehicle) || !Has<SimTransform>(repo, passenger)) return DismountPoint(repo, vehicle, index, count);
            if (LaidFromArms(repo, vehicle, passenger, index) && Has<SimTransform>(repo, vehicle))
            {
                ref readonly var carrier = ref repo.GetComponentRO<SimTransform>(vehicle);
                var (forward, right) = Frame(carrier.Rotation);
                var flat = new Vector2(carrier.Position.X, carrier.Position.Y) + forward * ArmsAheadMetres + right * ArmsRightMetres;
                return new Vector3(flat.X, flat.Y, repo.GetComponentRO<SimTransform>(passenger).Position.Z);
            }
            return repo.GetComponentRO<SimTransform>(passenger).Position;
        }

        /// <summary>⭐ <c>CE-3932</c> (unreal-ig's carry note B / E) — where a man carried in the ARMS lies relative to his carrier, at the pick-up and the put-down:
        /// his pelvis this far ahead (m) …</summary>
        public const float ArmsAheadMetres = 1.2f;

        /// <summary>… and this far to the carrier's right (m), lying across the carrier's path with his head to the carrier's right.</summary>
        public const float ArmsRightMetres = 0.55f;

        /// <summary>True when <paramref name="passenger"/> leaves seat <paramref name="slot"/> of a PERSON carrier as a man carried in the arms (not dragged, not a stretcher, not a weapon).</summary>
        internal static bool LaidFromArms(EntityRepository repo, Entity carrier, Entity passenger, int slot)
            => IsPersonCarrier(repo, carrier) && Has<PassengerBuffer>(repo, carrier)
               && repo.GetComponentRO<PassengerBuffer>(carrier).ModeOf(slot) == CarryMode.Carried
               && !Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger);

        /// <summary>⭐ <c>CE-13472</c> — does <paramref name="carrier"/> have a man in his ARMS now (not dragged, not on a stretcher; a weapon is no man)?</summary>
        public static bool CarriesInArms(EntityRepository repo, Entity carrier)
        {
            if (!repo.IsAlive(carrier) || !IsPersonCarrier(repo, carrier) || !Has<PassengerBuffer>(repo, carrier)) return false;
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(carrier);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
                if (!buffer.Passengers[i].IsNull && buffer.ModeOf(i) == CarryMode.Carried && !Fdp.Toolkit.Combat.Items.IsMountable(repo, buffer.Passengers[i])) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-3932</c> — where a carrier at <paramref name="at"/> stops to take the man at <paramref name="him"/> in his arms: on the way to him, at the
        /// clip's distance from his pelvis (√(1.2² + 0.55²) ≈ 1.32 m). ⭐ A FIXED point: asked again from that stop it answers the same stop (so the walk does not chase
        /// it). ⚠ He arrives FACING the man's pelvis, ~25° left of the clip's frame (the man 1.2 m ahead, 0.55 m right) — the IG turns him that much in the lift.</summary>
        public static Vector3 ArmsCarryStop(Vector3 at, Vector3 him)
        {
            var d = new Vector2(him.X - at.X, him.Y - at.Y);
            d = d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;
            var s = new Vector2(him.X, him.Y) - d * ArmsStopMetres;
            return new Vector3(s.X, s.Y, him.Z);   // ⭐ CE-19053 — on HIS floor. ⛔ It was the carrier's: 📐 s6-window-rescue, the man upstairs was walked to in the room under him
        }

        /// <summary>⭐ <c>CE-3932</c> — the carrier's distance from the pelvis of a man he lifts into / lays from his arms (m).</summary>
        public static readonly float ArmsStopMetres = MathF.Sqrt(ArmsAheadMetres * ArmsAheadMetres + ArmsRightMetres * ArmsRightMetres);

        private static (Vector2 Forward, Vector2 Right) Frame(Quaternion rotation)
        {
            var f3 = Vector3.Transform(Vector3.UnitX, rotation);
            var f = new Vector2(f3.X, f3.Y);
            f = f.LengthSquared() > 1e-6f ? Vector2.Normalize(f) : Vector2.UnitX;
            return (f, new Vector2(f.Y, -f.X));
        }

        /// <summary>⭐ <c>CE-2152</c> C-b — the first person <paramref name="carrier"/> carries, or <see cref="Entity.Null"/>.</summary>
        public static Entity LoadOf(EntityRepository repo, Entity carrier)
        {
            if (!repo.IsAlive(carrier) || !Has<PassengerBuffer>(repo, carrier)) return Entity.Null;
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(carrier);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
                if (!buffer.Passengers[i].IsNull) return buffer.Passengers[i];
            return Entity.Null;
        }

        /// <summary>
        /// ⭐ CE-321 — where seat <paramref name="index"/> of <paramref name="count"/> stands on leaving: a column along the vehicle's
        /// RIGHT side, <see cref="DismountSpacing"/> apart, <see cref="DismountClearance"/> clear of its collider, turned with its
        /// heading (forward = Transform(UnitX, rotation); X east, Y north). 🔴 It used to be a fixed WORLD offset (−4 m in Y): 0.5 m
        /// outside a 3.5 m APC's collider and behind it whatever its heading — their fire then killed their own APC.
        /// </summary>
        public static Vector3 DismountPoint(EntityRepository repo, Entity vehicle, int index, int count) => DismountPoint(repo, vehicle, index, count, 1f);

        /// <summary>⭐ CE-3735 — <see cref="DismountPoint"/> on a chosen side: <paramref name="side"/> 1 = the right (the CE-321 column), −1 = the left.</summary>
        public static Vector3 DismountPoint(EntityRepository repo, Entity vehicle, int index, int count, float side)
        {
            if (!Has<SimTransform>(repo, vehicle)) return Vector3.Zero;
            var tf = repo.GetComponentRO<SimTransform>(vehicle);
            var fwd3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            var forward = new Vector2(fwd3.X, fwd3.Y);
            forward = forward.LengthSquared() > 1e-6f ? Vector2.Normalize(forward) : Vector2.UnitX;
            var right = new Vector2(forward.Y, -forward.X);
            float hull = HullRadius(repo, vehicle);
            var along = forward * ((index - (count - 1) / 2f) * DismountSpacing);
            var lateral = right * (side * (hull + DismountClearance));
            return tf.Position + new Vector3(along.X + lateral.X, along.Y + lateral.Y, 0f);
        }

        /// <summary>
        /// ⭐ <c>CE-1056</c> I-2d — where a soldier walks to board <paramref name="vehicle"/>: the point a single dismount stands on
        /// (seat 0 of 1, beside the hull — <see cref="DismountPoint"/>), so it is walkable wherever the vehicle stands on walkable
        /// ground. ⛔ Never the vehicle's centre: inside the hull, off the navmesh, a move there fails for ever.
        /// </summary>
        public static Vector3 BoardingPoint(EntityRepository repo, Entity vehicle) => DismountPoint(repo, vehicle, 0, 1);

        /// <summary>
        /// ⭐⭐ <c>CE-16039</c> (user, <c>2026-12-28</c>, watching the Unreal render) — WHERE A SWIMMER AIMS when he means to board a BOAT: beside the seat he
        /// is actually going to take, NOT beside the hull's middle.
        /// <para>🔴 The defect this fixes, measured in a live run: <see cref="BoardingPoint"/> is a point beside the vehicle's COLLIDER — amidships on a long
        /// hull — while his seat may be far along her. On a 130 m ferry a man swam to her side, was seated, and the over-the-side crossing then carried him
        /// <b>80 m</b> through the air to his seat (a second man, <b>16 m</b>). ⭐ On a small boat the two points coincide, which is why it was never seen.</para>
        /// <para>⭐ The aim point is his seat's place pushed OUT to the hull's side, so he swims to the right part of her and the climb is the climb alone.
        /// ⛔ Falls back to <see cref="BoardingPoint"/> whenever a seat cannot be resolved — never a worse answer than before.</para>
        /// </summary>
        public static Vector3 BoardingPointForSeat(EntityRepository repo, Entity vehicle, SeatRole role)
        {
            var hull = BoardingPoint(repo, vehicle);
            int seat = FreeSeat(repo, vehicle, role);
            if (seat < 0 || !Has<SimTransform>(repo, vehicle)) return hull;
            ref readonly var v = ref repo.GetComponentRO<SimTransform>(vehicle);
            var tag = new Components.IsEmbarkedTag { VehicleEntity = vehicle, Seat = (byte)seat };
            Systems.EmbarkedStateSystem.SeatPose(repo, vehicle, in tag, in v, IsPersonCarrier(repo, vehicle), out var seatPos, out _);
            if (seatPos == Vector3.Zero) return hull;
            // ⭐ the hull point's OFFSET from the vehicle's centre is how far out her side is; carry that offset to the seat's place,
            //   so he aims beside HIS seat rather than beside her middle. ⛔ No allocation (R-2084).
            var outboard = hull - v.Position.AsVector3;
            return new Vector3(seatPos.X + outboard.X, seatPos.Y + outboard.Y, hull.Z);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3866</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ⑦) — WHERE A SWIMMER AIMS to meet a moving vessel: <paramref name="point"/> (its boarding
        /// point) moved on by the vessel's velocity to where he can reach it at swim speed (the intercept). A man not in the water aims at the point itself. False: the vessel is faster
        /// than he swims — it cannot be chased. Allocation-free.
        /// </summary>
        public static bool TryInterceptAim(EntityRepository repo, Entity swimmer, Entity vehicle, Vector3 point, out Vector3 aim)
        {
            aim = point;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return true;
            if (!Has<SimTransform>(repo, swimmer) || !Has<SimVelocity>(repo, vehicle)) return true;
            Vector3 from = repo.GetComponentRO<SimTransform>(swimmer).Position;
            if (!Fdp.Toolkit.Terrain.Swim.InTheWater(terrain, Fdp.Toolkit.Terrain.TerrainWater.Of(terrain), from)) return true;
            var lin = repo.GetComponentRO<SimVelocity>(vehicle).Linear;
            return TryIntercept(new Vector2(from.X, from.Y), Fdp.Toolkit.Terrain.Swim.SpeedMps, point, new Vector2(lin.X, lin.Y), out aim);
        }

        /// <summary>⭐ CE-3866 — the intercept of a point moving at <paramref name="velocity"/> by a mover of <paramref name="speed"/> from <paramref name="from"/>: |point + v t − from| = speed t.
        /// A still point (under 0.05 m/s) is itself; false when it is at least as fast as the mover.</summary>
        public static bool TryIntercept(Vector2 from, float speed, Vector3 point, Vector2 velocity, out Vector3 aim)
        {
            aim = point;
            float v2 = velocity.LengthSquared();
            if (v2 < 0.05f * 0.05f) return true;
            if (v2 >= speed * speed) return false;
            var d = new Vector2(point.X, point.Y) - from;
            float a = v2 - speed * speed, b = 2f * Vector2.Dot(d, velocity), c = d.LengthSquared();
            float t = (-b - MathF.Sqrt(MathF.Max(0f, b * b - 4f * a * c))) / (2f * a);   // a < 0: the one positive root
            aim = new Vector3(point.X + velocity.X * t, point.Y + velocity.Y * t, point.Z);
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3 ②) — the layer-mask bit a walk to board <paramref name="vehicle"/> carries: <see cref="Fdp.Toolkit.Navigation.NavLayerSelection.WaterModifier"/>
        /// when the vessel stands IN the water (its position under a water polygon) — a boarding there may swim to it (an SOP embark to a boat in the band still works); 0 otherwise.
        /// </summary>
        public static uint BoardingWaterMask(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsAlive(vehicle) || !Has<SimTransform>(repo, vehicle)) return 0u;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return 0u;
            var p = repo.GetComponentRO<SimTransform>(vehicle).Position;
            return Fdp.Toolkit.Terrain.TerrainWater.Of(terrain).Contains(new Vector2(p.X, p.Y)) ? Fdp.Toolkit.Navigation.NavLayerSelection.WaterModifier : 0u;
        }

        /// <summary>
        /// ⭐ <c>CE-1056</c> I-2d — how close (to the vehicle's centre) a soldier must be to board: the boarding point's distance plus
        /// <see cref="BoardingSlack"/>, so <c>EmbarkExecutor</c>'s range test agrees with where the walk stops (its 3 m default is
        /// shorter than the boarding point of any hull over 0.5 m).
        /// </summary>
        public static float BoardingRange(EntityRepository repo, Entity vehicle) => HullRadius(repo, vehicle) + DismountClearance + BoardingSlack;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-16039</c> / <c>CE-16038</c> (R-4462 era; 🔒 user, <c>2026-12-30</c>: <i>"even the seat route should make the swimmer first go to
        /// the side of the ship, then climb up to the board"</i>, decided <i>"side-distance, water vessels only"</i>) — HOW FAR HE IS FROM HER SIDE,
        /// not from her middle.
        /// <para>⛔⛔ <see cref="BoardingRange"/> is a CIRCLE ROUND HER CENTRE (<c>HullRadius + 1.5 + 1.0</c>). On a long hull that circle swallows the
        /// water well off her side, so the brain decides he has arrived while he is still swimming — and the un-gated seated climb then lifts him from
        /// open water to a seat tens of metres away (<c>CE-16039</c>), or up a side far above his reach (<c>CE-16038</c>). 📌 Live numbers:
        /// <c>to-origin 4.98 m</c> (inside the circle) while <c>to-seat 16.17 m</c>.</para>
        /// ⭐ WATER VESSELS WITH A FRAME ONLY: her frame box is the existing description of her extent (<see cref="FramePieces"/>, what
        /// <c>TryBeginSideClimb</c> already tests with <c>BoxHolds</c>) ⇒ ⛔ no new geometry. Everything else keeps the centre test, unchanged.
        /// ⚠ The answer is a DISTANCE IN THE XY PLANE: he swims to her side, he does not swim to her deck.
        /// </summary>
        public static bool SideDistance(EntityRepository repo, Entity vehicle, Vector3 at, out float metres)
        {
            metres = 0f;
            if (!IsBoat(repo, vehicle) || VehicleCabins.Of(repo, vehicle) is not { } pieces) return false;   // ⭐ water vessels with a frame only
            var local = VehicleCabins.ToLocal(repo, vehicle, at);
            // ⭐ the nearest point of her box, in HER frame: clamp, so her heading is respected (⛔ a world AABB would not)
            float dx = MathF.Max(0f, MathF.Max(pieces.Min.X - local.X, local.X - pieces.Max.X));
            float dy = MathF.Max(0f, MathF.Max(pieces.Min.Y - local.Y, local.Y - pieces.Max.Y));
            metres = MathF.Sqrt(dx * dx + dy * dy);
            return true;
        }

        /// <summary>The margin <see cref="BoardingRange"/> adds beyond the boarding point (m).</summary>
        public const float BoardingSlack = 1f;

        private static float HullRadius(EntityRepository repo, Entity vehicle)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()
               && repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(vehicle)
                ? repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(vehicle).Radius
                : DefaultHullRadius;

        public static int SlotOf(EntityRepository repo, Entity passenger, Entity vehicle)
        {
            if (vehicle.IsNull || !repo.IsAlive(vehicle) || !repo.HasComponent<PassengerBuffer>(vehicle)) return -1;
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            for (int i = 0; i < PassengerBuffer.Capacity; i++) if (!buffer.Passengers[i].IsNull && buffer.Passengers[i] == passenger) return i;
            return -1;
        }

        /// <summary>
        /// ⭐ <c>CE-3739</c> — a man CREATED aboard (genesis: a scenario's or a save's boarding) starts IN HIS SEAT. ⛔ Genesis boards him with the
        /// same <see cref="TryEmbark"/> an order uses but left his body where it was spawned, so the carry saw a man seated in a boat, in the
        /// water, away from his seat — the CE-3737 boarding from the water — and every man placed in a boat climbed over its side at the
        /// start. Only where his position is owned (the carry's own rule). The ONE seat formula (<c>EmbarkedStateSystem.SeatPose</c>).
        /// </summary>
        public static void PlaceInSeat(EntityRepository repo, Entity passenger)
        {
            if (!Has<IsEmbarkedTag>(repo, passenger) || !Has<SimTransform>(repo, passenger) || !OwnsPosition(repo, passenger)) return;
            var tag = repo.GetComponentRO<IsEmbarkedTag>(passenger);
            var vehicle = tag.VehicleEntity;
            if (!repo.IsAlive(vehicle) || !Has<SimTransform>(repo, vehicle)) return;
            ref readonly var v = ref repo.GetComponentRO<SimTransform>(vehicle);
            Systems.EmbarkedStateSystem.SeatPose(repo, vehicle, in tag, in v, IsPersonCarrier(repo, vehicle), out var pos, out var rot);
            ref var t = ref repo.GetComponentRW<SimTransform>(passenger);
            t.Position = pos;
            t.Rotation = rot;
        }

        /// <summary>
        /// ⭐ THE passenger-side writer, boarding (I-2b): the tag naming its vehicle, CanMove/CanShoot off. Two callers — the deciding node at
        /// once (<see cref="TryEmbark"/>) and every node from the list it holds (<c>EmbarkedStateSystem</c>) — so no node writes it from a
        /// second rule. Idempotent.
        /// </summary>
        public static void Board(EntityRepository repo, Entity passenger, Entity vehicle, int seat)
        {
            if (Has<ActorCapabilityState>(repo, passenger))
                repo.GetComponentRW<ActorCapabilityState>(passenger).Capabilities &= ~StrippedOn(repo, vehicle, seat);
            // ⭐ CE-2152 (R-2011 C7) — a person carrying or dragging a casualty has his hands full: no fire (back on ReleaseCarrier).
            //   ⭐ WS-2 — a carried WEAPON does not: the soldier still fights (he may even fire it, FireWhileCarried).
            //   ⭐ T-a (R-2017 T5) — a TEAM load (a two-man weapon) fills his hands as a casualty does.
            if (IsPersonCarrier(repo, vehicle) && (!Fdp.Toolkit.Combat.Items.IsMountable(repo, passenger) || !AssistantOf(repo, vehicle).IsNull)
                && Has<ActorCapabilityState>(repo, vehicle))
                repo.GetComponentRW<ActorCapabilityState>(vehicle).Capabilities &= ~ActorCapabilities.CanShoot;
            CarryStations.Restationed(repo, vehicle, passenger, seat);   // ⭐ CE-13393 — before the tag: it still says where the thing was
            var mode = Has<PassengerBuffer>(repo, vehicle) ? repo.GetComponentRO<PassengerBuffer>(vehicle).ModeOf(seat) : CarryMode.Seated;
            // ⭐ I-2c (R-271): an OPEN cabin leaves the passenger exposed (seen, targeted, hit); enclosed hides it (PhysicalPresence).
            //   ⭐ CE-2151 B-b (R-2009 B6): with declared seats the SEAT decides (a gunner's open hatch, the cabin closed).
            repo.SetComponent(passenger, new IsEmbarkedTag
            {
                VehicleEntity = vehicle, Seat = (byte)seat, Exposed = (byte)(SeatExposed(repo, vehicle, seat) ? 1 : 0), Mode = mode,
            });
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> (📄 docs/designs/weapons/DESIGN_Weapon_Systems.md WS-3) — what seat <paramref name="seat"/> of
        /// <paramref name="vehicle"/> takes away: <see cref="StrippedAboard"/>, ⭐ except a WEAPON SYSTEM's own <see cref="SeatRole.Gunner"/>
        /// seat — its man is the weapon's controller (<c>WeaponSystems.ControllerOf</c>) and fires it as the weapon through his own
        /// <see cref="WeaponChannel"/>, so he keeps <see cref="ActorCapabilities.CanShoot"/> (he still cannot walk off with it). A vehicle's
        /// crew seat is unchanged: there the HOST fires and the man fires nothing (W-I). 📐 Measured live (IF-4 ①): with CanShoot stripped the
        /// weapon dispatcher failed every gunner's FireAtPoint before its executor ran — the section never fired.
        /// </summary>
        /// <remarks>⭐⭐ <c>CE-4621</c> PF-1 — and a FIRING seat (<see cref="CarrierStations.IsFiringSeat"/>: a person's seat with an arc — the
        /// motorcycle's pillion, a pickup bed's rifleman): its man fires his OWN weapon inside the seat's arc, so he keeps CanShoot too.</remarks>
        public static ActorCapabilities StrippedOn(EntityRepository repo, Entity vehicle, int seat)
            => (IsWeaponSystem(repo, vehicle) && Has<CarrierSeats>(repo, vehicle) && seat >= 0 && seat < PassengerBuffer.Capacity
                && repo.GetComponentRO<CarrierSeats>(vehicle).Roles[seat] == SeatRole.Gunner)
               || IsFiringSeat(repo, vehicle, seat)
               || OperatesItself(repo, vehicle, seat)
                ? ActorCapabilities.CanMove
                : StrippedAboard;

        /// <summary>⭐ <c>CE-8333</c> (devices D-149) — is seat <paramref name="seat"/> of <paramref name="vehicle"/> a station whose weapon operates itself (a remote
        /// weapon station's gun, its own controller — <c>WeaponSystems.ControllerOf</c>)? Its weapon keeps <c>CanShoot</c> aboard.</summary>
        public static bool OperatesItself(EntityRepository repo, Entity vehicle, int seat)
            => Has<CarrierStations>(repo, vehicle) && seat >= 0 && seat < PassengerBuffer.Capacity
               && (repo.GetComponentRO<CarrierStations>(vehicle).StationMask & (1 << seat)) != 0
               && repo.GetComponentRO<CarrierStations>(vehicle).Seats[seat].OperatesItself != 0;

        /// <summary>⭐ <c>CE-4621</c> PF-1 — is seat <paramref name="seat"/> of <paramref name="vehicle"/> a firing seat?</summary>
        public static bool IsFiringSeat(EntityRepository repo, Entity vehicle, int seat)
            => Has<CarrierStations>(repo, vehicle) && repo.GetComponentRO<CarrierStations>(vehicle).IsFiringSeat(seat);

        /// <summary>⭐ <c>CE-4621</c> PF-4 — does <paramref name="unit"/> sit in a firing seat that fires only while its vehicle is stopped (the rider)?</summary>
        public static bool FiresStoppedOnly(EntityRepository repo, Entity unit)
        {
            if (!Has<IsEmbarkedTag>(repo, unit)) return false;
            ref readonly var tag = ref repo.GetComponentRO<IsEmbarkedTag>(unit);
            return Has<CarrierStations>(repo, tag.VehicleEntity) && repo.GetComponentRO<CarrierStations>(tag.VehicleEntity).FiresStoppedOnly(tag.Seat);
        }

        /// <summary>⭐ <c>CE-2152</c> — is <paramref name="carrier"/> a PERSON who carries or drags (its type declares <c>Gen.Carrier.Person</c>)?</summary>
        public static bool IsPersonCarrier(EntityRepository repo, Entity carrier) => Has<PersonCarrier>(repo, carrier);

        /// <summary>
        /// ⭐ <c>CE-2152</c> (R-2011 C7) — a person carrier whose hands are free again gets his fire back: nobody left in his list, still in the
        /// fight, and not himself aboard something. Called wherever a list empties (the deciding node and every node deriving from the list).
        /// ⚠ It grants <c>CanShoot</c>; the person-carrier profile is declared only on soldier types, which have it.
        /// </summary>
        /// <summary>⭐ Is <paramref name="carrier"/> a PERSON with his hands full — a casualty or a team load (T-a)? ⭐ WS-2 — a weapon he carries (his carry
        /// station) does not fill them. The ONE test: <see cref="ReleaseCarrier"/> and <c>CombatLife.RestoreHitCapabilities</c> both ask it.</summary>
        public static bool HandsFull(EntityRepository repo, Entity carrier)
        {
            if (!IsPersonCarrier(repo, carrier) || !Has<PassengerBuffer>(repo, carrier)) return false;
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(carrier);
            if (!list.Assistant.IsNull) return true;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
                if (!list.Passengers[i].IsNull && !Fdp.Toolkit.Combat.Items.IsMountable(repo, list.Passengers[i])) return true;
            return false;
        }

        public static void ReleaseCarrier(EntityRepository repo, Entity carrier)
        {
            if (!IsPersonCarrier(repo, carrier) || !Has<ActorCapabilityState>(repo, carrier) || !Has<PassengerBuffer>(repo, carrier)) return;
            if (Has<IsEmbarkedTag>(repo, carrier)) return;
            if (HandsFull(repo, carrier)) return;
            if (!Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, carrier)) return;
            repo.GetComponentRW<ActorCapabilityState>(carrier).Capabilities |= ActorCapabilities.CanShoot;
        }

        /// <summary>⭐ <c>CE-2151</c> B-b — is seat <paramref name="seat"/> of <paramref name="vehicle"/> exposed: the type's per-seat mask
        /// (<see cref="CarrierSeats.ExposedMask"/>), else the whole cabin (<see cref="OpenPassengerCabin"/>).</summary>
        public static bool SeatExposed(EntityRepository repo, Entity vehicle, int seat)
            => Has<CarrierSeats>(repo, vehicle)
                ? (repo.GetComponentRO<CarrierSeats>(vehicle).ExposedMask & (1 << seat)) != 0
                : Has<OpenPassengerCabin>(repo, vehicle);

        /// <summary>
        /// ⭐ <c>CE-2151</c> B-b (R-2009 B4: "a Passenger seat takes anyone, a crew seat only its role") — the first free seat of
        /// <paramref name="vehicle"/> whose role is <paramref name="role"/>, else the first free PASSENGER seat, else −1. A plain boarding
        /// (<see cref="SeatRole.Passenger"/>, the default) therefore never takes a crew seat. The declared seats (<see cref="CarrierSeats"/>);
        /// a list with no declared seats (a hand-built world) has <see cref="PassengerBuffer.UndeclaredSeats"/> passenger seats.
        /// </summary>
        public static int FreeSeat(EntityRepository repo, Entity vehicle, SeatRole role = SeatRole.Passenger)
        {
            if (!repo.IsAlive(vehicle) || !Has<PassengerBuffer>(repo, vehicle)) return -1;
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            bool declared = Has<CarrierSeats>(repo, vehicle);
            var seats = declared ? repo.GetComponentRO<CarrierSeats>(vehicle) : default;
            int n = declared ? System.Math.Min((int)seats.SeatCount, PassengerBuffer.Capacity) : PassengerBuffer.UndeclaredSeats;
            int passengerSeat = -1;
            for (int i = 0; i < n; i++)
            {
                if (!buffer.Passengers[i].IsNull) continue;
                var seatRole = declared ? seats.Roles[i] : SeatRole.Passenger;
                if (seatRole == role) return i;
                if (passengerSeat < 0 && seatRole == SeatRole.Passenger) passengerSeat = i;
            }
            return passengerSeat;
        }

        /// <summary>⭐ <c>CE-13420</c> — a man a player holds (<see cref="Fdp.Toolkit.Behavior.Possession.PossessedBy"/>, replicated: every node agrees).</summary>
        private static bool IsPlayer(EntityRepository repo, Entity man)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Possession.PossessedBy>() && repo.HasComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(man);

        /// <summary>⭐ <c>CE-13409</c> — a person who cannot sit up by himself.</summary>
        /// <summary>⭐ <c>CE-13474</c> — a WOUNDED man (hurt, still on his feet) and an AMBULANCE-service vehicle: he is a patient, not a passenger beside the driver.</summary>
        private static bool WoundedIntoAnAmbulance(EntityRepository repo, Entity man, Entity vehicle)
            => repo.IsAlive(man) && Fdp.Toolkit.Combat.Injury.StateOf(repo, man) == Fdp.Toolkit.Combat.InjuryState.Wounded
               && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var t)
               && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.EmergencyServiceDto>()?.Service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance;

        private static bool LaidInTheBack(EntityRepository repo, Entity man)
            => repo.IsAlive(man) && !Fdp.Toolkit.Combat.Items.IsMountable(repo, man) && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, man);

        /// <summary>
        /// ⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D3) — the seat <paramref name="passenger"/> takes: a man IN CUSTODY boarding
        /// as a passenger takes the LAST free passenger seat (the back, away from the driver); everyone else <see cref="FreeSeat"/>. Allocation-free.
        /// </summary>
        public static int SeatFor(EntityRepository repo, Entity passenger, Entity vehicle, SeatRole role = SeatRole.Passenger)
        {
            // ⭐⭐ CE-13420 (docs/DESIGN_Entity_Control.md §8t D-4) — a PLAYER takes the seat of the door he stands at (the use menu named it); an AI man is untouched
            if ((role == SeatRole.Driver || role == SeatRole.Passenger) && IsPlayer(repo, passenger)
                && BoardingDoors.SeatAtDoor(repo, passenger, vehicle, role) is var byDoor && byDoor >= 0) return byDoor;
            // ⭐ CE-13409 (Vehicle Appearance §6h) — and a man who is DOWN: he is laid in the back, through the rear doors, never put in the seat beside the driver
            // ⭐⭐ CE-13474 — and a WOUNDED man boarding an AMBULANCE rides in the back too (the stretcher's place, through its rear doors). 📐 lc-showcase-traffic-accident
            //   (the user, live): the hurt driver, told to walk to it (CE-15056), got in by the CAB passenger door, twice
            if (role != SeatRole.Passenger || !(Fdp.Toolkit.Civilians.CustodyRules.InCustody(repo, passenger) || LaidInTheBack(repo, passenger) || WoundedIntoAnAmbulance(repo, passenger, vehicle))
                || !repo.IsAlive(vehicle) || !Has<PassengerBuffer>(repo, vehicle)) return FreeSeat(repo, vehicle, role);
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            bool declared = Has<CarrierSeats>(repo, vehicle);
            var seats = declared ? repo.GetComponentRO<CarrierSeats>(vehicle) : default;
            int n = declared ? System.Math.Min((int)seats.SeatCount, PassengerBuffer.Capacity) : PassengerBuffer.UndeclaredSeats;
            for (int i = n - 1; i >= 0; i--)
                if (buffer.Passengers[i].IsNull && (!declared || seats.Roles[i] == SeatRole.Passenger)) return i;
            return -1;
        }

        /// <summary>
        /// ⭐ THE passenger-side writer, leaving (I-2b): the tag gone, CanMove/CanShoot back (not for the dead — ⭐ CE-2155 nor for the
        /// incapacitated, R-2011 I6: a casualty set down stays down), and — ONLY on the node owning
        /// the passenger's position (<see cref="OwnsPosition"/>) — standing at <paramref name="at"/>: a write anywhere else is overwritten by
        /// the owner's replicated position.
        /// </summary>
        /// <summary>⭐ CE-3735 — is <paramref name="vehicle"/> a BOAT (a Surface locomotion)? Its men leave over the side, into the water.</summary>
        public static bool IsBoat(EntityRepository repo, Entity vehicle) => Locomotions.Of(repo, vehicle) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface;

        /// <summary>
        /// ⭐ CE-3735 (§9d BW-2) — where a man leaving a boat enters the water: beside the hull at his seat's place in the column (<see cref="DismountPoint"/>), on the
        /// side toward <paramref name="target"/> (a disembark's destination; none ⇒ the right side), at the boat's water line (⭐ CE-3737: no terrain read — R-2037).
        /// </summary>
        public static Vector3 WaterSide(EntityRepository repo, Entity vehicle, int index, int count, Vector3 target = default)
        {
            float side = 1f;
            if (target != Vector3.Zero && Has<SimTransform>(repo, vehicle))
            {
                var tf = repo.GetComponentRO<SimTransform>(vehicle);
                var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var right = new Vector2(fwd.Y, -fwd.X);
                var toTarget = new Vector2(target.X - tf.Position.X, target.Y - tf.Position.Y);
                side = Vector2.Dot(right, toTarget) >= 0f ? 1f : -1f;
            }
            var at = DismountPoint(repo, vehicle, index, count, side);
            // the boat's WATER LINE (its reference point — the muscle floats it on the water, HullFloat): ⛔ no terrain read — this runs on the carrier's owner,
            //   which may be the brain (R-2037); the swim rule on the muscle puts him on the surface on his first step
            if (Has<SimTransform>(repo, vehicle)) at.Z = repo.GetComponentRO<SimTransform>(vehicle).Position.Z;
            return at;
        }

        /// <summary>⭐ CE-3735 (§9d BW-1) — the crossing over the side, from <paramref name="seat"/> to <paramref name="water"/>; added only where his position is owned
        /// (as <see cref="Leave"/> moves him only there); the walker's step plays it (<c>CarKinematicsSystem.StepClimb</c>).</summary>
        public static void StartOverSide(EntityRepository repo, Entity passenger, Vector3 seat, Vector3 water)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() || !OwnsPosition(repo, passenger)) return;
            if (Fdp.Toolkit.Navigation.LinkTraversals.Begin(Fdp.Toolkit.Navigation.TraversalKind.OverSide, seat, water, 0, 0f) is not { } c) return;
            if (repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(passenger)) repo.SetComponent(passenger, c);
            else repo.AddComponent(passenger, c);
        }

        public static void Leave(EntityRepository repo, Entity passenger, Vector3 at)
        {
            // ⭐⭐⭐ CE-13365 (user, 2026-12-30: "agreed, the crossing owns his position") — A MAN MID-CROSSING IS NOT PUT ANYWHERE.
            // 📐 The defect this completes: a man who goes OVER THE RAIL (CarrySystem, CE-16001) kept `IsEmbarkedTag` 16 m out in the water, because
            //   nothing unseated him and `EmbarkedStateSystem`'s rule is "tagged and NO LONGER LISTED ⇒ Leave". The rail now unseats him — and then
            //   this method would have teleported him to a stand-at point, fighting the `LinkTraversal` that is carrying him from the rail into the sea.
            // ⇒ ⭐ while a crossing plays, it owns the position: the tag, the capabilities and the turrets are still released below, which is the whole
            //   point of calling Leave. ⛔ Only the MOVE is declined.
            bool crossing = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(passenger);
            if (!crossing && Has<SimTransform>(repo, passenger) && OwnsPosition(repo, passenger))
            {
                repo.GetComponentRW<SimTransform>(passenger).Position = at;
                // ⭐ CE-3459 — aboard, EmbarkedStateSystem copied the CARRIER's velocity in; set down, it stands. ⛔ Before, a thing with no mover
                //   of its own (a charge) kept the bike's 4 m/s and LinearKinematicsSystem integrated it for good (measured: ~270 m in 70 s).
                if (Has<SimVelocity>(repo, passenger)) repo.GetComponentRW<SimVelocity>(passenger) = default;
                Fdp.Toolkit.Terrain.RestAboard.Mark(repo, passenger);   // ⭐ CE-3610 ③ — set down on a moving deck (a load, a charge): it rides with it
            }
            if (Has<ActorCapabilityState>(repo, passenger) && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, passenger))
                repo.GetComponentRW<ActorCapabilityState>(passenger).Capabilities |= StrippedAboard;
            // ⭐ CE-11108 — a possessed gunner who gets out stops operating his station weapon: its turret is released while he still controls it
            if (Fdp.Toolkit.Combat.WeaponSystems.OperatesAStation(repo, passenger)) Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.ReleaseTurrets(repo, passenger);
            CarryStations.Restationed(repo, Entity.Null, passenger, -1);   // ⭐ CE-13393 — out of his hands: nothing in them
            if (Has<IsEmbarkedTag>(repo, passenger)) repo.RemoveComponent<IsEmbarkedTag>(passenger);
        }

        private static bool Has<T>(EntityRepository repo, Entity e) where T : unmanaged
            => repo.IsComponentTypeRegistered<T>() && repo.HasComponent<T>(e);
    }
}

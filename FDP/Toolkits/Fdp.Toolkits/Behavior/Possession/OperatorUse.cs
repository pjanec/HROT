using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Possession
{
    /// <summary>⭐ <c>CE-1152</c> (DESIGN_Entity_Control §8h U-1…U-7) — what a use press can mean. One value per verb the HUD names.</summary>
    public enum UseVerbKind : byte
    {
        /// <summary>No verb (IDL scopes enum members per file, so each enum's zero has its own name).</summary>
        NoVerb = 0,
        OpenDoor, CloseDoor, LockDoor, UnlockDoor, BreachDoor,
        /// <summary>Pick a man who is down up by dragging him (<see cref="CarryMode.Dragged"/>).</summary>
        Drag,
        /// <summary>Pick a man who is down up over the shoulder (<see cref="CarryMode.Carried"/>).</summary>
        Carry,
        /// <summary>Lay down the man this one carries.</summary>
        PutDown,
        /// <summary>Board a vehicle's driver seat (an aircraft's: <see cref="Pilot"/>).</summary>
        Drive,
        Pilot,
        /// <summary>Board a vehicle as a passenger (its driver seat is taken, O-4).</summary>
        Board,
        /// <summary>Take a standalone weapon's Gunner seat (U-5).</summary>
        Man,
        /// <summary>Leave the vehicle this one is aboard.</summary>
        GetOut,
        /// <summary>⭐ <c>CE-1207</c> (§8m PK-2) — take a lying PORTABLE weapon into his first open station (Hands, then Back).</summary>
        Take,
        /// <summary>⭐ <c>CE-1207</c> (§8m PK-3, PK-4) — pick up a lying stone / round into his hands (<see cref="Fdp.Toolkit.Combat.RoundPickUp"/>).</summary>
        PickUpRound,
        /// <summary>⭐ <c>CE-1207</c> (§8m PK-6) — put down a weapon he carries in a station (hold list only).</summary>
        Drop,
        /// <summary>⭐ <c>CE-13384</c> (S6 §14, the player's crime acts) — take the bag of a man who gave it up (hands up, or down): a mugging, through
        /// <see cref="Fdp.Toolkit.Civilians.Bags.Take"/> (the one way a bag changes hands). Appended: the numbers above are on the wire.</summary>
        TakeBag,
        /// <summary>⭐ <c>CE-13410</c> (S6 §19) — pull the driver out of a standing car (<see cref="Carjacking"/>). Appended.</summary>
        PullOut,
    }

    /// <summary>
    /// ⭐ <c>CE-1152</c> — why a use action is not available, or (in <see cref="OperatorUseStatus"/>) why the brain refused it. It comes from
    /// the RULE, never from an executor (executors only say <c>Failure</c>; a failure after the action started is <see cref="Failed"/>).
    /// </summary>
    public enum UseReason : byte
    {
        /// <summary>Nothing stands in the way.</summary>
        Ok = 0,
        /// <summary>The target is farther than the action reaches.</summary>
        OutOfReach,
        /// <summary>The door is locked (open refused).</summary>
        Locked,
        /// <summary>The door refuses the verb in its state (a destroyed door).</summary>
        DoorRefuses,
        /// <summary>The man is not down — only a man who is down can be dragged or carried (C3).</summary>
        NotDown,
        /// <summary>No free seat of the role.</summary>
        SeatTaken,
        /// <summary>The actor is not fit to do it (down himself).</summary>
        Unfit,
        /// <summary>The actor already carries someone.</summary>
        Carrying,
        /// <summary>Nothing on the target answers a use press.</summary>
        NothingToDo,
        /// <summary>The action started and its executor failed.</summary>
        Failed,
        /// <summary>⭐ <c>R-4096</c> (C-3′) — a player of ANOTHER side drives or sits in that vehicle: it is not for this one. (Appended: the
        /// numbers above are on the wire.)</summary>
        OtherSide,
        /// <summary>⭐ <c>CE-13384</c> — the man holds on to his bag: his hands are not up and he is not down. (Appended.)</summary>
        HoldsOn,
    }

    /// <summary>⭐ <c>CE-1153</c> — the brain's answer to a use press.</summary>
    public enum UseOutcome : byte { NoOutcome = 0, Running = 1, Done = 2, Refused = 3 }

    /// <summary>
    /// ⭐ <c>CE-1152</c> — one thing a use press can do to a target: its verb, the HUD label, the interaction action id it starts
    /// (<see cref="BehaviorConstants"/>: doors 4–8, pick up 9, put down 10, embark 1, disembark 2), whether it can be done now, and
    /// why not. The rest is what <see cref="OperatorUseActions.WriteParams"/> packs into the interaction channel.
    /// </summary>
    public readonly record struct UseAction(
        UseVerbKind Verb, string Label, ushort ActionId, bool Available, UseReason Reason,
        Entity Target, float Reach, CarryMode Mode = CarryMode.Seated, SeatRole Role = SeatRole.Passenger, bool HoldOnly = false, Entity Gun = default)
    {
        // ⭐ CE-11106 — Gun: the crew weapon a Man entry mans (the label names IT, not the vehicle the embark targets)
        // ⭐ CE-1207 (§8m PK-6) — HoldOnly: offered on the hold list only, never sent by a tap (Drop must never be a stray tap).
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1153</c> (DESIGN_Entity_Control §8h.6) — the brain's verdict on the operator's last use press, on the possessed unit:
    /// written by the operator behaviour (behaviors lane, <c>CE-1154</c>), Brain group, replicated as <c>dtOperatorUseStatus</c> so the
    /// station's HUD — on another node — shows it when <see cref="UseSeq"/> is its own last press. STATE, not an event: a lost sample
    /// cannot leave the HUD stale.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.OperatorUseStatus)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct OperatorUseStatus
    {
        /// <summary>The use press this answers (<see cref="OperatorInput.UseSeq"/>).</summary>
        public byte UseSeq;
        /// <summary>The interaction action started (0 = none).</summary>
        public ushort ActionId;
        public UseOutcome Outcome;
        public UseReason Reason;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1152</c> (DESIGN_Entity_Control §8h.2, U-1…U-7, §8h.6 ①) — THE ONE RULE for the use key: what <paramref name="actor"/> can do
    /// to <c>target</c>. The STATION calls it to draw the prompt (greyed past reach, locked, seat taken, not down) and the BRAIN calls it to
    /// decide; ⛔ so it reads ONLY replicated components — transforms, <see cref="DoorState"/>, health and the injury band,
    /// <see cref="PassengerBuffer"/>, <see cref="CarrierSeats"/>, the weapon system's params, <see cref="IsEmbarkedTag"/>,
    /// <see cref="Fdp.Toolkit.Motion.Locomotion"/> — never <see cref="InteractionChannel"/> (brain-local). The first action is the primary
    /// (<c>UseVerb</c> 0); the rest are the hold-<c>E</c> list.
    /// </summary>
    public static class OperatorUseActions
    {
        /// <summary>How far a man reaches a vehicle's seat (m, from its centre): the default hull, the dismount gap and a slack. ⚠ A
        /// constant, not the hull's own radius: <c>PhysicsCollider</c> is not on every node (the CGF brain has none), and the station and
        /// the brain must agree.</summary>
        public const float VehicleReach = Embarkation.DefaultHullRadius + Embarkation.DismountClearance + Embarkation.BoardingSlack;

        /// <summary>The most actions one target offers.</summary>
        public const int MaxActions = 8;

        /// <summary>The actions, primary first (allocates; the HUD's per-frame path uses the span overload).</summary>
        public static UseAction[] For(EntityRepository world, Entity actor, Entity target)
        {
            Span<UseAction> buffer = new UseAction[MaxActions];
            int n = For(world, actor, target, buffer);
            return buffer.Slice(0, n).ToArray();
        }

        /// <summary>Writes the actions into <paramref name="into"/>, primary first; returns how many.</summary>
        public static int For(EntityRepository world, Entity actor, Entity target, Span<UseAction> into)
        {
            int n = 0;
            if (!world.IsAlive(actor)) return 0;

            // aboard: the one thing to do is get out (U-4: E in the vehicle reverses it)
            if (Has<IsEmbarkedTag>(world, actor))
            {
                into[n++] = new UseAction(UseVerbKind.GetOut, "Get out", BehaviorConstants.ActionIdDisembark, true, UseReason.Ok,
                    world.GetComponentRO<IsEmbarkedTag>(actor).VehicleEntity, 0f);
                return n;
            }
            // carrying a man: E again puts him down (U-6), whatever the crosshair rests on — ⭐ CE-1207 (PK-5) a BODY, never a weapon in a station
            var load = CarriedBody(world, actor);
            if (!load.IsNull)
                into[n++] = new UseAction(UseVerbKind.PutDown, "Put down", BehaviorConstants.ActionIdPutDown, true, UseReason.Ok, load, 0f);

            n = OnTarget(world, actor, target, load, into, n);
            return Drops(world, actor, into, n);   // ⭐ CE-1207 (PK-6) — the hold list's last lines
        }

        private static int OnTarget(EntityRepository world, Entity actor, Entity target, Entity load, Span<UseAction> into, int n)
        {
            if (target.IsNull || target == actor || !world.IsAlive(target)) return n;
            if (Has<DoorState>(world, target)) return Doors(world, actor, target, into, n);
            // ⭐ SD-S5e (D-180) — routed by the ITEM capability (C1, Items.IsMountable): a weapon AND a device (Mountable kind Device) — never Drag / Carry
            if (Fdp.Toolkit.Combat.Items.IsMountable(world, target)) return Item(world, actor, target, into, n);
            if (Has<PassengerBuffer>(world, target) && !Embarkation.IsPersonCarrier(world, target)) return Vehicle(world, actor, target, into, n);
            if (Has<Health>(world, target) && load.IsNull) return Body(world, actor, target, into, n);
            if (Fdp.Toolkit.Combat.RoundPickUp.IsLying(world, target) && Fdp.Toolkit.Combat.RoundPickUp.IsHandItem(world, target))
                return Round(world, actor, target, into, n);
            return n;
        }

        /// <summary>
        /// ⭐ <c>CE-1207</c> (§8m PK-5) — the BODY <paramref name="carrier"/> carries (a man dragged, carried, on a stretcher): the first passenger in
        /// a seat that is not a carry STATION. ⛔ <see cref="Embarkation.LoadOf"/> counts a weapon in his hands too, which would offer "Put down"
        /// first and refuse Drag / Carry to a man holding a rifle he took. Only the use path and <see cref="PutDownExecutor"/> read it — the AI's
        /// other <c>LoadOf</c> callers are left as they are (§8m.2).
        /// </summary>
        public static Entity CarriedBody(EntityRepository world, Entity carrier)
        {
            if (!world.IsAlive(carrier) || !Embarkation.IsPersonCarrier(world, carrier) || !Has<PassengerBuffer>(world, carrier)) return Entity.Null;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(carrier);
            bool stations = Has<CarrierStations>(world, carrier);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                if (buffer.Passengers[i].IsNull) continue;
                if (stations && world.GetComponentRO<CarrierStations>(carrier).IsStation(i)) continue;
                return buffer.Passengers[i];
            }
            return Entity.Null;
        }

        private static int Round(EntityRepository world, Entity actor, Entity round, Span<UseAction> into, int n)
        {
            if (!Embarkation.IsPersonCarrier(world, actor)) return n;
            long ammo = Fdp.Toolkit.Combat.RoundPickUp.AmmoOf(world, round);
            var reason = !Injury.IsInTheFight(world, actor) ? UseReason.Unfit
                : !Fdp.Toolkit.Combat.RoundPickUp.InReach(world, actor, round) ? UseReason.OutOfReach
                : !Fdp.Toolkit.Combat.RoundPickUp.HasRoom(world, actor, ammo) ? UseReason.Carrying
                : UseReason.Ok;
            into[n++] = new UseAction(UseVerbKind.PickUpRound, "Pick up", BehaviorConstants.ActionIdPickUpRound, reason == UseReason.Ok, reason, round,
                Fdp.Toolkit.Combat.RoundPickUp.ReachM);
            return n;
        }

        /// <summary>⭐ <c>CE-1207</c> (§8m PK-6) — "Drop" for every weapon he carries in an open station (Hands, Back), hold list only.</summary>
        private static int Drops(EntityRepository world, Entity actor, Span<UseAction> into, int n)
        {
            if (!Embarkation.IsPersonCarrier(world, actor)) return n;
            // ⭐ CE-13395 (R-4471) — the bag he holds: done in the brain, no executor (ActionId 0), its target himself
            if (HeldItems.Of(world, actor) == HeldItemKind.Bag && n < into.Length)
                into[n++] = new UseAction(UseVerbKind.Drop, "Drop the bag", 0, true, UseReason.Ok, actor, 0f, HoldOnly: true);
            if (!Has<PassengerBuffer>(world, actor) || !Has<CarrierStations>(world, actor)) return n;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(actor);
            ref readonly var stations = ref world.GetComponentRO<CarrierStations>(actor);
            for (int i = 0; i < PassengerBuffer.Capacity && n < into.Length; i++)
            {
                var thing = buffer.Passengers[i];
                if (thing.IsNull || !stations.IsStation(i) || stations.IsConcealed(i) || !Fdp.Toolkit.Combat.Items.IsMountable(world, thing)) continue;
                into[n++] = new UseAction(UseVerbKind.Drop, "Drop", BehaviorConstants.ActionIdPutDown, true, UseReason.Ok, thing, 0f, HoldOnly: true);
            }
            return n;
        }

        private static int Doors(EntityRepository world, Entity actor, Entity door, Span<UseAction> into, int n)
        {
            var state = world.GetComponentRO<DoorState>(door).State;
            bool reach = DoorActionExecutor.InReach(world, actor, door);
            // the primary toggles by the replicated state (U-7); a locked door's primary is Open, refused as Locked
            var primary = state == TerrainDoorState.Open ? DoorVerb.Close : DoorVerb.Open;
            into[n++] = DoorAction(state, primary, reach, door);
            foreach (var verb in new[] { DoorVerb.Lock, DoorVerb.Unlock, DoorVerb.Breach })
            {
                if (n >= into.Length) break;
                if (DoorRules.Apply(state, verb, out _) == DoorVerbResult.Applied) into[n++] = DoorAction(state, verb, reach, door);
            }
            return n;
        }

        private static UseAction DoorAction(TerrainDoorState state, DoorVerb verb, bool reach, Entity door)
        {
            var result = DoorRules.Apply(state, verb, out _);
            var reason = result == DoorVerbResult.Refused
                ? (state == TerrainDoorState.Locked ? UseReason.Locked : UseReason.DoorRefuses)
                : reach ? UseReason.Ok : UseReason.OutOfReach;
            var (kind, label, id) = verb switch
            {
                DoorVerb.Open => (UseVerbKind.OpenDoor, "Open door", BehaviorConstants.ActionIdOpenDoor),
                DoorVerb.Close => (UseVerbKind.CloseDoor, "Close door", BehaviorConstants.ActionIdCloseDoor),
                DoorVerb.Lock => (UseVerbKind.LockDoor, "Lock door", BehaviorConstants.ActionIdLockDoor),
                DoorVerb.Unlock => (UseVerbKind.UnlockDoor, "Unlock door", BehaviorConstants.ActionIdUnlockDoor),
                _ => (UseVerbKind.BreachDoor, "Breach door", BehaviorConstants.ActionIdBreachDoor),
            };
            return new UseAction(kind, label, id, reason == UseReason.Ok, reason, door, DoorRules.ReachMetres);
        }

        private static int Body(EntityRepository world, Entity actor, Entity man, Span<UseAction> into, int n)
        {
            if (!Embarkation.IsPersonCarrier(world, actor)) return n;
            // ⭐ CE-13384 (S6 §14) — a man with a BAG: "Take the bag" first. ⭐ Done in the brain, no executor (ActionId 0): nothing takes time
            if (HeldItems.Of(world, man) == HeldItemKind.Bag && n < into.Length)
            {
                var why = !Injury.IsInTheFight(world, actor) ? UseReason.Unfit
                    : Distance(world, actor, man) > Fdp.Toolkit.Civilians.Bags.ReachM ? UseReason.OutOfReach
                    : !Fdp.Toolkit.Civilians.Bags.CanTake(world, actor, man) ? UseReason.HoldsOn
                    : UseReason.Ok;
                into[n++] = new UseAction(UseVerbKind.TakeBag, "Take the bag", 0, why == UseReason.Ok, why, man, Fdp.Toolkit.Civilians.Bags.ReachM);
            }
            bool reach = Distance(world, actor, man) <= PickUpExecutor.DefaultReach;
            foreach (var (kind, label, mode) in new[] { (UseVerbKind.Drag, "Drag", CarryMode.Dragged), (UseVerbKind.Carry, "Carry", CarryMode.Carried) })
            {
                if (n >= into.Length) break;
                var can = Embarkation.CanEmbark(world, man, actor, SeatRole.Passenger, mode);   // the carrier is the "vehicle" (C6)
                var reason = !Injury.IsInTheFight(world, actor) ? UseReason.Unfit
                    : !Injury.IsIncapacitated(world, man) ? UseReason.NotDown
                    : can == EmbarkResult.Full ? UseReason.SeatTaken
                    : can is EmbarkResult.Invalid or EmbarkResult.TooDeep ? UseReason.NotDown
                    : reach ? UseReason.Ok : UseReason.OutOfReach;
                into[n++] = new UseAction(kind, label, BehaviorConstants.ActionIdPickUp, reason == UseReason.Ok, reason, man,
                    PickUpExecutor.DefaultReach, mode);
            }
            return n;
        }

        private static int Vehicle(EntityRepository world, Entity actor, Entity vehicle, Span<UseAction> into, int n)
        {
            bool reach = Distance(world, actor, vehicle) <= VehicleReach;
            bool air = Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, vehicle);
            var drive = Embarkation.CanEmbark(world, actor, vehicle, SeatRole.Driver);
            // FreeSeat falls back to a passenger seat when the asked role is taken — Drive means THE driver seat, so that fallback is SeatTaken
            if (drive == EmbarkResult.Applied && !DriverSeatFree(world, vehicle)) drive = EmbarkResult.Full;
            // ⭐ R-4096 (C-3′) — a station that HOLDS the vehicle occupies its driver seat even with no man in it (it drives it from the menu):
            //   another player is never pushed from it, so Drive / Pilot is SeatTaken; a free passenger seat (O-4) still boards
            int? me = PossessionSystem.HolderOf(world, actor);
            if (drive == EmbarkResult.Applied && StationClaims.TryHeldByOther(world, vehicle, me, out _)) drive = EmbarkResult.Full;
            var board = Embarkation.CanEmbark(world, actor, vehicle, SeatRole.Passenger);
            bool otherSide = OtherSideAboard(world, actor, vehicle, me);   // ⭐ R-4096 — an enemy player drives or sits in it
            var driveAction = Seat(air ? UseVerbKind.Pilot : UseVerbKind.Drive, air ? "Pilot" : "Drive", vehicle, SeatRole.Driver, drive, reach, otherSide);
            var boardAction = Seat(UseVerbKind.Board, "Board", vehicle, SeatRole.Passenger, board, reach, otherSide);
            // ⭐ CE-13410 (S6 §19, CJ-5) — at the driver's door of a standing car with somebody driving it: with a weapon in his hands he pulls him out; else it stands behind Board and Drive
            bool pull = !air && Carjacking.CanPullOut(world, actor, vehicle);
            var pullAction = new UseAction(UseVerbKind.PullOut, "Pull the driver out", 0, true, UseReason.Ok, vehicle, Carjacking.AtDoorM);
            if (pull && !CarryStations.WeaponInHands(world, actor).IsNull) { into[n++] = pullAction; pull = false; }
            // ⭐⭐ CE-13420 (docs/DESIGN_Entity_Control.md §8t) — a vehicle with doors: the ONE entry of the door he stands at, labelled by it; its seats taken ⇒ refused (go to another door)
            if (DoorEntry(world, actor, vehicle, air, reach, otherSide, me, out var byDoor)) { if (n < into.Length) into[n++] = byDoor; }
            // O-4 — a second human boards as a passenger: the free seat goes first
            else if (driveAction.Available || !boardAction.Available) { if (n < into.Length) into[n++] = driveAction; if (n < into.Length) into[n++] = boardAction; }
            else { if (n < into.Length) into[n++] = boardAction; if (n < into.Length) into[n++] = driveAction; }
            if (pull && n < into.Length) into[n++] = pullAction;
            return ManStations(world, actor, vehicle, reach, otherSide, into, n);   // ⭐ CE-11103 — then the empty crew weapons
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11103</c> (DESIGN_Entity_Control §8n MS-8; user, <c>2026-12-12</c>: <i>"yes, build both"</i>) — MAN an empty crew weapon of the vehicle from the ground: for each STATION of <paramref name="vehicle"/> that holds a weapon
        /// whose operating GUNNER seat is EMPTY, one <see cref="UseVerbKind.Man"/> entry (the Drive / Board order of O-4 stays first). It boards him into a free gunner seat through the one embark path (<c>EmbarkExecutor</c>, role
        /// Gunner), so he is that station's operator as the template's gunner is (<c>WeaponSystems.ControllerOf</c>, the RWS console). Reach, the other-side rule and <c>CanEmbark</c> are the other verbs'. ⛔ MS-4 is unchanged: the seat
        /// switch (<c>SeatSwitch.Next</c>) still skips an empty gunner seat - this is a boarding from the ground, not a mid-flight move. A seat that is not a Gunner seat (the role fallback to a passenger seat) is no entry.
        /// </summary>
        private static int ManStations(EntityRepository world, Entity actor, Entity vehicle, bool reach, bool otherSide, Span<UseAction> into, int n)
        {
            if (Has<IsEmbarkedTag>(world, actor) || !Has<CarrierStations>(world, vehicle) || !Has<PassengerBuffer>(world, vehicle) || !Has<CarrierSeats>(world, vehicle)) return n;
            ref readonly var stations = ref world.GetComponentRO<CarrierStations>(vehicle);
            ref readonly var list = ref world.GetComponentRO<PassengerBuffer>(vehicle);
            ref readonly var seats = ref world.GetComponentRO<CarrierSeats>(vehicle);
            EmbarkResult can = default;
            bool asked = false;
            Span<bool> offered = stackalloc bool[PassengerBuffer.Capacity];   // ⭐ CE-11106 — ONE Man per gunner seat, however many stations it operates (a gun and its console)
            for (int i = 0; i < PassengerBuffer.Capacity && n < into.Length; i++)
            {
                var gun = list.Passengers[i];
                // ⭐ CE-11106 — only a WEAPON in the station is something to man: the RWS console (a device) shares the gun's gunner seat and was a second row
                if (!stations.IsStation(i) || gun.IsNull || !Fdp.Toolkit.Combat.WeaponSystems.IsWeaponSystem(world, gun)) continue;
                int g = stations.Seats[i].OperatedBy;
                if (g < 0 || g >= PassengerBuffer.Capacity || seats.Roles[g] != SeatRole.Gunner || !list.Passengers[g].IsNull) continue;   // its gunner seat is taken (or not a gunner's)
                if (offered[g]) continue;
                offered[g] = true;
                if (!asked) { can = Embarkation.CanEmbark(world, actor, vehicle, SeatRole.Gunner); asked = true; }
                var action = Seat(UseVerbKind.Man, "Man", vehicle, SeatRole.Gunner, can, reach, otherSide);
                into[n++] = action with { Gun = gun };
            }
            return n;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13420</c> (§8t D-1…D-3, D-6) — the entry of the door <paramref name="actor"/> stands at (<see cref="BoardingDoors.DoorAt"/>): its first free seat's role decides the verb
        /// (Driver ⇒ Drive / Pilot, Passenger ⇒ Get in), the door's name the label; every seat it serves taken ⇒ refused, <see cref="UseReason.SeatTaken"/>. False: no doors, or a door
        /// serving neither role (⇒ the Drive / Board entries as before). The seat itself is chosen again by <see cref="Embarkation.SeatFor"/> from the same door, on every node.
        /// </summary>
        private static bool DoorEntry(EntityRepository world, Entity actor, Entity vehicle, bool air, bool reach, bool otherSide, int? me, out UseAction action)
        {
            action = default;
            if (!BoardingDoors.DoorAt(world, actor, vehicle, out var door)) return false;
            int seat = BoardingDoors.FreeSeatOf(world, vehicle, door);
            var role = BoardingDoors.RoleOf(world, vehicle, seat >= 0 ? seat : door.Seats[0]);
            if (role is not (SeatRole.Driver or SeatRole.Passenger)) return false;
            var result = seat < 0 ? EmbarkResult.Full : Embarkation.CanEmbark(world, actor, vehicle, role);
            if (role == SeatRole.Driver && result == EmbarkResult.Applied && StationClaims.TryHeldByOther(world, vehicle, me, out _)) result = EmbarkResult.Full;   // R-4096
            var kind = role == SeatRole.Passenger ? UseVerbKind.Board : air ? UseVerbKind.Pilot : UseVerbKind.Drive;
            action = Seat(kind, DoorLabel(kind, door.Name), vehicle, role, result, reach, otherSide);
            return true;
        }

        /// <summary>⭐ <c>CE-13420</c> (D-6) — "Get in (front right)", "Drive (front left)": built once, never per frame.</summary>
        private static string DoorLabel(UseVerbKind kind, DoorName name)
        {
            int row = kind == UseVerbKind.Board ? 0 : kind == UseVerbKind.Drive ? 1 : 2, col = (int)name;
            if (col < 0 || col >= DoorLabels.GetLength(1)) col = 0;
            return DoorLabels[row, col];
        }

        private static readonly string[,] DoorLabels = BuildDoorLabels();

        private static string[,] BuildDoorLabels()
        {
            string[] verbs = { "Get in", "Drive", "Pilot" };
            string[] doors = { "", "front left", "front right", "rear left", "rear right", "rear", "left side", "right side" };
            var labels = new string[verbs.Length, doors.Length];
            for (int v = 0; v < verbs.Length; v++)
                for (int d = 0; d < doors.Length; d++) labels[v, d] = d == 0 ? verbs[v] : $"{verbs[v]} ({doors[d]})";
            return labels;
        }

        private static bool DriverSeatFree(EntityRepository world, Entity vehicle)
        {
            int seat = Embarkation.FreeSeat(world, vehicle, SeatRole.Driver);
            return seat >= 0 && world.HasComponent<CarrierSeats>(vehicle) && world.GetComponentRO<CarrierSeats>(vehicle).Roles[seat] == SeatRole.Driver;
        }

        private static int Item(EntityRepository world, Entity actor, Entity weapon, Span<UseAction> into, int n)
        {
            // ⭐ CE-1207 (§8m PK-2) — a PORTABLE item (a rifle, a pistol, a launcher; ⭐ SD-S5e D-180 a DEVICE — binoculars, a rangefinder: OneMan by
            //   DeviceDefDto) lying alone is TAKEN into his first open station that accepts its kinds (a device: a kit seat); a STATIC one (a tripod
            //   gun, a ZU-23) is manned (U-5). One already carried by someone is neither.
            if (Has<Fdp.Toolkit.Combat.Mountable>(world, weapon)
                && world.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(weapon).Portable != (byte)Fdp.Toolkit.Tkb.Domain.WeaponPortability.Static)
                return Take(world, actor, weapon, into, n);
            if (!Has<PassengerBuffer>(world, weapon)) return n;
            bool reach = Distance(world, actor, weapon) <= VehicleReach;
            into[n++] = Seat(UseVerbKind.Man, "Man", weapon, SeatRole.Gunner, Embarkation.CanEmbark(world, actor, weapon, SeatRole.Gunner), reach,
                OtherSideAboard(world, actor, weapon, PossessionSystem.HolderOf(world, actor)));   // ⭐ R-4096
            return n;
        }

        private static int Take(EntityRepository world, Entity actor, Entity weapon, Span<UseAction> into, int n)
        {
            if (!Embarkation.IsPersonCarrier(world, actor) || Has<IsEmbarkedTag>(world, weapon)) return n;
            bool reach = Distance(world, actor, weapon) <= PickUpExecutor.DefaultReach;
            var can = Embarkation.CanEmbark(world, weapon, actor, SeatRole.Passenger, CarryMode.Carried);
            var reason = !Injury.IsInTheFight(world, actor) ? UseReason.Unfit
                : can == EmbarkResult.Full ? UseReason.Carrying
                : can is EmbarkResult.Invalid or EmbarkResult.TooDeep ? UseReason.NothingToDo
                : reach ? UseReason.Ok : UseReason.OutOfReach;
            into[n++] = new UseAction(UseVerbKind.Take, "Take", BehaviorConstants.ActionIdPickUp, reason == UseReason.Ok, reason, weapon,
                PickUpExecutor.DefaultReach, CarryMode.Carried);
            return n;
        }

        /// <summary>⭐ <c>R-4096</c> (C-3′) — does <paramref name="vehicle"/> carry (or is it driven by) a player of another side than the
        /// actor's? The actor's own station is never "another" station. An actor whose side is unknown is a Neutral one (<c>EntityInfo</c> absent).</summary>
        private static bool OtherSideAboard(EntityRepository world, Entity actor, Entity vehicle, int? me)
            => StationClaims.OtherSideAboard(world, vehicle, StationClaims.ForceOf(world, actor), me, out _);

        private static UseAction Seat(UseVerbKind kind, string label, Entity vehicle, SeatRole role, EmbarkResult result, bool reach, bool otherSide)
        {
            var reason = otherSide ? UseReason.OtherSide : result switch   // ⭐ R-4096 — the reason a person can act on comes first
            {
                EmbarkResult.Full => UseReason.SeatTaken,
                EmbarkResult.Invalid or EmbarkResult.TooDeep => UseReason.NothingToDo,   // ⭐ CE-3623 ②
                _ => reach ? UseReason.Ok : UseReason.OutOfReach,
            };
            return new UseAction(kind, label, BehaviorConstants.ActionIdEmbark, reason == UseReason.Ok, reason, vehicle, VehicleReach,
                CarryMode.Seated, role);
        }

        /// <summary>
        /// ⭐ <c>CE-1152</c> — packs <paramref name="action"/>'s parameters the way its executor reads them (<see cref="OpenDoorParams"/>,
        /// <see cref="PickUpParams"/>, <see cref="EmbarkParams"/>, <see cref="DisembarkParams"/>; put down takes none) into
        /// <paramref name="into"/> (an <see cref="InteractionChannel"/>'s params, <see cref="BehaviorConstants.ActionParamsByteSize"/> bytes).
        /// </summary>
        public static void WriteParams(in UseAction action, Span<byte> into)
        {
            into.Clear();
            switch (action.ActionId)
            {
                case BehaviorConstants.ActionIdOpenDoor: case BehaviorConstants.ActionIdCloseDoor: case BehaviorConstants.ActionIdLockDoor:
                case BehaviorConstants.ActionIdUnlockDoor: case BehaviorConstants.ActionIdBreachDoor:
                    var door = new OpenDoorParams { TargetDoor = action.Target };
                    MemoryMarshal.Write(into, in door);
                    break;
                case BehaviorConstants.ActionIdPickUp:
                    var pick = new PickUpParams { Casualty = action.Target, Mode = action.Mode, Reach = action.Reach };
                    MemoryMarshal.Write(into, in pick);
                    break;
                case BehaviorConstants.ActionIdEmbark:
                    var embark = new EmbarkParams { VehicleEntity = action.Target, MaxBoardingRange = action.Reach, Role = action.Role };
                    MemoryMarshal.Write(into, in embark);
                    break;
                case BehaviorConstants.ActionIdDisembark:
                    var leave = default(DisembarkParams);
                    MemoryMarshal.Write(into, in leave);
                    break;
                case BehaviorConstants.ActionIdPutDown:   // ⭐ CE-1207 (PK-6) — Drop names its weapon; Put down leaves it empty (the body)
                    var down = new PutDownParams { Load = action.Verb == UseVerbKind.Drop ? action.Target : Entity.Null };
                    MemoryMarshal.Write(into, in down);
                    break;
                case BehaviorConstants.ActionIdPickUpRound:
                    var round = new PickUpRoundParams { Round = action.Target };
                    MemoryMarshal.Write(into, in round);
                    break;
            }
        }

        private static float Distance(EntityRepository world, Entity a, Entity b)
            => Has<SimTransform>(world, a) && Has<SimTransform>(world, b)
                ? Vector3.Distance(world.GetComponentRO<SimTransform>(a).Position, world.GetComponentRO<SimTransform>(b).Position)
                : float.MaxValue;

        private static bool Has<T>(EntityRepository world, Entity e) where T : unmanaged
            => world.IsComponentTypeRegistered<T>() && world.HasComponent<T>(e);
    }
}

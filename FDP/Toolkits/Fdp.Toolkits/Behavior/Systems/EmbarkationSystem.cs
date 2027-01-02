using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Events;

namespace Fdp.Toolkit.Behavior.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3110</c> I-2a (R-224) — the applier the embark commands were designed for (<c>edit-1</c> Phase 3: "consumed by
    /// execution systems in the kernel"): it reads <see cref="EmbarkEntityCommand"/> / <see cref="DisembarkEntityCommand"/> /
    /// <see cref="EjectPassengersCommand"/> / <see cref="StartDescentCommand"/> (airborne insertion B-4, applied on the PASSENGER's position
    /// owner) — raised here, or carried here from another node by the interaction transport — and applies
    /// each through <see cref="Embarkation"/> ONLY on the vehicle's owner (<see cref="Embarkation.OwnsVehicle"/>). The answer is the
    /// vehicle's own state; there is no reply. ⛔ Replaces <c>EditorCargoSystem</c>, which was a second applier for the same commands.
    /// 📄 docs/DESIGN_Entity_Interactions.md §7, §7.1a.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class EmbarkationSystem : IEcsModuleSystem
    {
        /// <summary>Commands this node applied (a rail and a diagnostics counter read it).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public long Applied { get; private set; }
        /// <summary>Commands this node owned but the rules refused (vehicle full, passenger not aboard, …).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public long Refused { get; private set; }

        /// <summary>⭐ CE-3623 ② — the refusals already logged (passenger, vehicle): one line each.</summary>
        [Fdp.Core.WorldDerived("log-once latch, no effect on outcome")]
        private readonly System.Collections.Generic.HashSet<(Entity, Entity)> _tooDeepLogged = new();   // once per pair AND world (CE-16015)
        private int _epoch;

        /// <summary>⭐ <c>CE-13421</c> — one man at a time over the ramp of a vehicle with no deck (<see cref="BoardingDoors.RampOf"/>): this long (s) after the last one, in or out, the next goes.
        /// 📐 Before: the six of a section were set down behind a Puma in the same instant.</summary>
        public const float RampPaceSeconds = 0.9f;
        /// <summary>When each such ramp is free again (sim s).</summary>
        [Fdp.Core.SimulationMemory("per-vehicle time its ramp is free again; empty = free now, so after a restore one man may follow the last one sooner")]
        private readonly System.Collections.Generic.Dictionary<Entity, double> _rampFree = new();

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo) return;
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch)) { _tooDeepLogged.Clear(); _rampFree.Clear(); }   // ⭐ CE-16015

            if (repo.Bus.IsRegistered<EmbarkEntityCommand>())
            {
                var boards = repo.ReadEvents<EmbarkEntityCommand>();
                for (int i = 0; i < boards.Length; i++)
                {
                    ref readonly var c = ref boards[i];
                    if (!Embarkation.OwnsVehicle(repo, c.Vehicle)) continue;
                    // ⭐⭐ CE-13470 (§6h.3 DB-20) — it still rolls: nobody gets in. He is told no and asks again himself (EmbarkExecutor). ⛔ Before, he was in his seat at once
                    if (!Embarkation.IsAboard(repo, c.Passenger, c.Vehicle) && BoardingDoors.WaitsForStop(repo, c.Passenger, c.Vehicle, Embarkation.SeatFor(repo, c.Passenger, c.Vehicle, c.Role)))
                    {
                        Count(false);
                        Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Refused(repo, c.RequestId, c.Vehicle, "the vehicle is still driving");
                        continue;
                    }
                    // ⭐ CE-13409 (§6h DB-3) — another man is in that doorway: he waits his turn (the command again next frame)
                    if (!Embarkation.IsAboard(repo, c.Passenger, c.Vehicle) && BoardingDoors.Busy(repo, c.Vehicle, Embarkation.SeatFor(repo, c.Passenger, c.Vehicle, c.Role), c.Passenger))
                    {
                        repo.Bus.Publish(c);
                        Held++;
                        continue;
                    }
                    // ⭐ CE-13418 ⑤ — up the ramp of a vehicle with no deck: it comes down first (and goes up by itself behind the last man)
                    if (!Embarkation.IsAboard(repo, c.Passenger, c.Vehicle)
                        && BoardingDoors.WaitsForRamp(repo, c.Passenger, c.Vehicle, Embarkation.SeatFor(repo, c.Passenger, c.Vehicle, c.Role), out int ramp, out var way))
                    {
                        if (repo.Bus.IsRegistered<OpeningRequestEvent>()
                            && !(repo.IsComponentTypeRegistered<Components.VehicleOpenings>() && repo.HasComponent<Components.VehicleOpenings>(c.Vehicle)
                                 && repo.GetComponentRO<Components.VehicleOpenings>(c.Vehicle).IsOpenOrOpening(ramp)))
                            repo.Bus.Publish(new OpeningRequestEvent { Vehicle = c.Vehicle, Man = c.Passenger, Verb = OpeningVerb.LowerToPass, DoorPlus1 = (byte)(way.Id + 1) });
                        repo.Bus.Publish(c);
                        Held++;
                        continue;
                    }
                    bool upRamp = !Embarkation.IsAboard(repo, c.Passenger, c.Vehicle) && ByRamp(repo, c.Vehicle, Embarkation.SeatFor(repo, c.Passenger, c.Vehicle, c.Role));
                    if (upRamp && RampTaken(repo, c.Vehicle)) { repo.Bus.Publish(c); Held++; continue; }   // ⭐ CE-13421 — his turn
                    var result = Embarkation.TryEmbark(repo, c.Passenger, c.Vehicle, c.Role, c.Mode, c.Assistant);   // ⭐ T-a
                    if (upRamp && result == EmbarkResult.Applied) OverRamp(repo, c.Vehicle);
                    if (result == EmbarkResult.TooDeep && _tooDeepLogged.Add((c.Passenger, c.Vehicle))) Console.WriteLine(Riding.TooDeepMessage(c.Passenger, c.Vehicle));   // ⭐ CE-3623 ②, once
                    bool ok = result is EmbarkResult.Applied or EmbarkResult.AlreadyAboard;
                    Count(ok);
                    // ⭐ edit framework F4 — the owner says why (was: a counter only)
                    if (ok) Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Applied(repo, c.RequestId, c.Vehicle);
                    else Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Refused(repo, c.RequestId, c.Vehicle,
                        result == EmbarkResult.Full ? "the vehicle has no free seat for it"
                        : result == EmbarkResult.TooDeep ? "it would nest more than 4 carriers deep"
                        // ⭐ Initial state S5 — a re-carry refused (Embarkation.Recarry): a stretcher with no fit second man, or a second man for a one-man carry
                        : Embarkation.IsAboard(repo, c.Passenger, c.Vehicle) ? "he cannot be carried that way (a stretcher needs a fit second man beside the carrier; one man carries or drags alone)"
                        : "it cannot board this (gone, a unit, or nothing to board)");
                }
            }
            if (repo.Bus.IsRegistered<DisembarkEntityCommand>())
            {
                var leaves = repo.ReadEvents<DisembarkEntityCommand>();
                for (int i = 0; i < leaves.Length; i++)
                {
                    ref readonly var c = ref leaves[i];
                    var vehicle = VehicleOf(repo, c.Passenger, c.Vehicle);
                    if (!Embarkation.OwnsVehicle(repo, vehicle)) continue;
                    // ⭐⭐ CE-13447 (§6h.3 DB-20, DB-23) — it still drives, or every door has a hull standing in it: ⛔ never set down beside it. He is told no and asks again himself (DisembarkExecutor), so an
                    //   order given up dies with him who gave it, never acted on at the next halt
                    if (c.Exit == Fdp.Toolkit.Motion.ExitKind.StepOut && NotNow(repo, c.Passenger, vehicle, out string why))
                    {
                        Count(false);
                        Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Refused(repo, c.RequestId, vehicle, why);
                        continue;
                    }
                    if (c.Exit == Fdp.Toolkit.Motion.ExitKind.StepOut && BoardingDoors.Busy(repo, vehicle, Embarkation.SlotOf(repo, c.Passenger, vehicle), c.Passenger))   // ⭐ CE-13409 (DB-3)
                    {
                        var again = c;
                        again.Vehicle = vehicle;
                        repo.Bus.Publish(again);
                        Held++;
                        continue;
                    }
                    if (HoldForRamp(repo, in c, vehicle)) { Held++; continue; }   // ⭐ CE-3746 (H-8) — the ramp first, then the man
                    bool downRamp = c.Exit == Fdp.Toolkit.Motion.ExitKind.StepOut && ByRamp(repo, vehicle, Embarkation.SlotOf(repo, c.Passenger, vehicle));
                    if (downRamp && RampTaken(repo, vehicle)) { var again = c; again.Vehicle = vehicle; repo.Bus.Publish(again); Held++; continue; }   // ⭐ CE-13421 — his turn
                    bool left = Embarkation.Disembark(repo, c.Passenger, vehicle, c.Exit, c.AnchorIndex, c.Target);
                    if (downRamp && left) OverRamp(repo, vehicle);
                    Count(left);
                    if (left) Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Applied(repo, c.RequestId, vehicle);   // ⭐ edit framework F4
                    else Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Refused(repo, c.RequestId, vehicle, "it is not aboard, or there is no way out");
                }
            }
            // ⭐ airborne insertion B-4 — a descent decided on the carrier's owner, applied where the man's position is owned
            if (repo.Bus.IsRegistered<StartDescentCommand>())
            {
                var starts = repo.ReadEvents<StartDescentCommand>();
                for (int i = 0; i < starts.Length; i++)
                {
                    ref readonly var c = ref starts[i];
                    if (!c.IsRemote || !repo.IsAlive(c.Passenger) || !Embarkation.OwnsPosition(repo, c.Passenger)) continue;
                    Count(Fdp.Toolkit.Motion.Descents.Start(repo, c.Passenger, c.Anchor, c.Exit, c.AnchorIndex, c.Target, c.RaisedAt));
                }
            }
            if (repo.Bus.IsRegistered<EjectPassengersCommand>())
            {
                var ejects = repo.ReadEvents<EjectPassengersCommand>();
                for (int i = 0; i < ejects.Length; i++)
                {
                    ref readonly var c = ref ejects[i];
                    if (!Embarkation.OwnsVehicle(repo, c.Vehicle)) continue;
                    if (AnyWaitsForStop(repo, c.Vehicle)) { repo.Bus.Publish(c); Held++; continue; }   // ⭐ CE-13447 DB-20 — "everyone out" stays true until it stands
                    OutByTheDoors(repo, c.Vehicle);   // ⭐ CE-13419 / CE-13447 DB-21 — each who can, by his door, one after another; the others as before
                    Applied++;
                }
            }
        }

        /// <summary>⭐ <c>CE-13447</c> — he cannot get out now, and why.</summary>
        private static bool NotNow(EntityRepository repo, Entity man, Entity vehicle, out string why)
        {
            int seat = Embarkation.SlotOf(repo, man, vehicle);
            why = "";
            if (seat < 0) return false;
            if (BoardingDoors.WaitsForStop(repo, man, vehicle, seat)) { why = "the vehicle is still driving"; return true; }
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() && !Embarkation.IsBoat(repo, vehicle) && !BoardingDoors.RampOf(repo, vehicle, seat, out _, out _)
                && BoardingDoors.Walks(repo, man) && BoardingDoors.DoorFor(repo, man, vehicle, seat, out _, out _, out bool blocked) && blocked) { why = "another vehicle stands in its doors"; return true; }
            return false;
        }

        private static bool AnyWaitsForStop(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsAlive(vehicle) || !repo.HasComponent<Components.PassengerBuffer>(vehicle)) return false;
            var list = repo.GetComponentRO<Components.PassengerBuffer>(vehicle);
            for (int i = 0; i < Components.PassengerBuffer.Capacity; i++)
                if (!list.Passengers[i].IsNull && BoardingDoors.WaitsForStop(repo, list.Passengers[i], vehicle, i)) return true;
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13419</c> / <c>CE-13447</c> DB-21 — "everyone out": each who can walk out by a door or a ramp is told to (<see cref="DisembarkEntityCommand"/>, one after another at a shared one); only those who cannot
        /// (down, no door on the type) are set down beside the hull, as before. ⛔ Before: one wounded man aboard, and all were.
        /// </summary>
        private static void OutByTheDoors(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsAlive(vehicle) || !repo.HasComponent<Components.PassengerBuffer>(vehicle)) return;
            var list = repo.GetComponentRO<Components.PassengerBuffer>(vehicle);
            uint walk = 0;
            for (int i = 0; i < Components.PassengerBuffer.Capacity; i++)
                if (!list.Passengers[i].IsNull && repo.IsAlive(list.Passengers[i]) && BoardingDoors.TryExit(repo, list.Passengers[i], vehicle, i, out _))
                {
                    walk |= 1u << i;
                    repo.Bus.Publish(new DisembarkEntityCommand { Passenger = list.Passengers[i], Vehicle = vehicle });
                }
            Embarkation.EjectAll(repo, vehicle, butSeats: walk);
        }

        private static bool ByRamp(EntityRepository repo, Entity vehicle, int seat) => repo.HasSingletonUnmanaged<GlobalTime>() && BoardingDoors.RampOf(repo, vehicle, seat, out _, out _);

        private bool RampTaken(EntityRepository repo, Entity vehicle) => _rampFree.TryGetValue(vehicle, out double free) && repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime < free;

        private void OverRamp(EntityRepository repo, Entity vehicle) => _rampFree[vehicle] = repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime + RampPaceSeconds;

        /// <summary>⭐ CE-3746 — dismounts held this node until a ramp was down (a rail and a diagnostics counter read it).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public long Held { get; private set; }

        /// <summary>
        /// ⭐⭐ <c>CE-3746</c> (Vehicles_With_Decks H-8 ①②, C-6) — a man stepping out of a seat a RAMP serves leaves only once it is DOWN: under progress 1 his
        /// ramp is asked down (<see cref="OpeningVerb.Lower"/>, the arbiter's own request) and his command is carried to the next frame, unchanged. ⭐ C-6 — the
        /// hold is on the VEHICLE's owner, which is also the ramp's arbiter (both gate on <see cref="Embarkation.OwnsVehicle"/>): it reads the authoritative
        /// ramp, never a replica a frame behind ⇒ he cannot leave into a ramp still up. A rope / door exit, a seat no ramp serves, a vehicle without one: not held.
        /// </summary>
        private static bool HoldForRamp(EntityRepository repo, in DisembarkEntityCommand c, Entity vehicle)
        {
            if (c.Exit != Fdp.Toolkit.Motion.ExitKind.StepOut || !repo.HasSingletonUnmanaged<GlobalTime>()) return false;
            int seat = Embarkation.SlotOf(repo, c.Passenger, vehicle);
            if (seat < 0 || !VehicleOpeningsCatalog.RampServing(repo, vehicle, seat, out int slot, out var ramp)) return false;
            double now = repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime;
            if (VehicleOpeningsCatalog.RampProgress(repo, vehicle, slot, ramp, now) >= 1f) return false;
            if (repo.Bus.IsRegistered<OpeningRequestEvent>()
                && !(repo.IsComponentTypeRegistered<Components.VehicleOpenings>() && repo.HasComponent<Components.VehicleOpenings>(vehicle)
                     && repo.GetComponentRO<Components.VehicleOpenings>(vehicle).IsOpenOrOpening(slot)))
                repo.Bus.Publish(new OpeningRequestEvent { Vehicle = vehicle, Man = c.Passenger, Verb = OpeningVerb.Lower });
            var again = c;
            again.Vehicle = vehicle;
            repo.Bus.Publish(again);   // next frame — the transport sends nothing (this node owns the vehicle)
            return true;
        }

        /// <summary>The vehicle a disembark targets: the command's, else the one the passenger's tag names.</summary>
        public static Entity VehicleOf(EntityRepository repo, Entity passenger, Entity vehicle)
        {
            if (!vehicle.IsNull) return vehicle;
            return repo.IsAlive(passenger) && repo.HasComponent<Components.IsEmbarkedTag>(passenger)
                ? repo.GetComponentRO<Components.IsEmbarkedTag>(passenger).VehicleEntity
                : Entity.Null;
        }

        private void Count(bool applied)
        {
            if (applied) Applied++; else Refused++;
        }
    }
}

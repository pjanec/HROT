using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Common.EntityCreation
{
    /// <summary>
    /// ⭐⭐ Weapon systems WS-4 (W-I, R-138; docs/designs/weapons/DESIGN_Weapon_Systems.md §4d, §6;
    /// STEER_Behaviors_To_Backend_Weapon_Systems_Crew_Presets) — a host type's SEAT PRESETS: every seat's <c>SeatDto.StartWith</c> (the M2 for
    /// its station, a rifleman for its gunner seat). <c>CreateEntityRequestSystem</c> fills them ONCE, on the node that services the host's
    /// creation: one spawn per preset beside the host's (the child-blueprint pattern), each carrying a <see cref="PresetSeatIntent"/>, and the
    /// host carrying <see cref="SeatPresetsFilled"/> — saved, so a load never fills them again.
    /// </summary>
    public static class SeatPresets
    {
        /// <summary>The presets of <paramref name="template"/> (seat, TKB type), in seat order; empty when it has none.</summary>
        public static List<(int Seat, long Type)> Of(TkbTemplate? template)
        {
            var presets = new List<(int, long)>();
            var carrier = template?.GetDescriptor<CarrierDefDto>();
            if (carrier == null) return presets;
            for (int i = 0; i < carrier.Seats.Count && i < PassengerBuffer.Capacity; i++)
                if (carrier.Seats[i].StartWith != 0) presets.Add((i, carrier.Seats[i].StartWith));
            return presets;
        }

        /// <summary>The presets to fill for a host of <paramref name="template"/> created with <paramref name="components"/>: none when the
        /// request carries <see cref="SeatPresetsFilled"/> (a scenario load of a host already filled), else <see cref="Of"/> less the seats its AUTHOR filled.
        /// ⭐⭐ <c>CE-13490</c> — ⛔ before, the type's own crew was spawned into them too: the authored man had no seat and stood in the middle of the car, and his mate came back to a taken seat and got another by the
        /// rear door (the user, live: <i>"the other one kept standing in the vehicle"</i>; lc-showcase-weapon-in-view, s6-gunman-drops-his-pistol).</summary>
        public static List<(int Seat, long Type)> ToFill(TkbTemplate? template, IReadOnlyList<object>? components)
        {
            if (components != null)
                foreach (var c in components)
                    if (c is SeatPresetsFilled) return new List<(int, long)>();
            var presets = Of(template);
            if (components != null && presets.Count > 0)
                foreach (var c in components)
                    if (c is Hrot.Common.Serializers.InitialPassengersIntent authored) presets.RemoveAll(p => authored.Seats.Contains(p.Seat));
            return presets;
        }

        /// <summary>SD-S4c (devices sec 3.13f D-147 / D-155) - the seat of the host whose preset weapon the preset DEVICE of seat <paramref name="seat"/> commands (<c>SeatDto.ControlsSeat</c>), or -1.</summary>
        public static int ControlsOf(TkbTemplate? template, int seat)
        {
            var carrier = template?.GetDescriptor<CarrierDefDto>();
            return carrier != null && seat >= 0 && seat < carrier.Seats.Count ? carrier.Seats[seat].ControlsSeat : -1;
        }

        /// <summary>⭐ CE-8333 — the task the preset of seat <paramref name="seat"/> starts with (<c>SeatDto.StartTask</c>), or null.</summary>
        public static string? TaskOf(TkbTemplate? template, int seat)
        {
            var carrier = template?.GetDescriptor<CarrierDefDto>();
            return carrier != null && seat >= 0 && seat < carrier.Seats.Count && !string.IsNullOrEmpty(carrier.Seats[seat].StartTask) ? carrier.Seats[seat].StartTask : null;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13108</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §10.9 A3; Small_Boat_Raids SR-1) — the seats a host's CARRIED LOAD fills: each man of <paramref name="load"/>,
        /// in order, into the host's next free PASSENGER seat (one no preset takes — <paramref name="taken"/>), in seat order. Men beyond the free seats are not placed (<paramref name="left"/>).
        /// </summary>
        public static List<(int Seat, long Type)> LoadSeats(TkbTemplate? template, CarriedLoad load, List<(int Seat, long Type)> taken, out int left)
        {
            var seats = new List<(int, long)>();
            left = load.Men.Count;
            var carrier = template?.GetDescriptor<CarrierDefDto>();
            if (carrier == null) return seats;
            int m = 0;
            for (int i = 0; i < carrier.Seats.Count && i < PassengerBuffer.Capacity && m < load.Men.Count; i++)
            {
                if (carrier.Seats[i].Role != SeatRole.Passenger || carrier.Seats[i].StartWith != 0) continue;
                bool used = false;
                foreach (var (s, _) in taken) if (s == i) { used = true; break; }
                if (used) continue;
                seats.Add((i, load.Men[m++]));
            }
            left = load.Men.Count - m;
            return seats;
        }

        /// <summary>
        /// ⭐ <c>CE-18058</c> — who and what CAME WITH <paramref name="host"/> and still sits where its type put it: each occupant of a seat with a preset, of the preset's own type and under no commander (the driver and the mounted gun of a
        /// placed APC). Appended to <paramref name="into"/>, each once. ⛔ Never a man put aboard by hand, nor one taken into a squad: he is somebody's.
        /// </summary>
        public static void CameWith(EntityRepository world, Entity host, List<Entity> into)
        {
            if (!world.IsAlive(host) || !world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(host)
                || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, host, out var type)) return;
            var buf = world.GetComponentRO<PassengerBuffer>(host);
            bool ranked = world.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            foreach (var (seat, preset) in Of(type))
            {
                var who = buf.Passengers[seat];
                if (who.IsNull || !world.IsAlive(who) || into.Contains(who) || !world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(who)
                    || (long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(who).TkbType != preset) continue;
                if (ranked && world.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(who) && !world.GetComponentRO<Fdp.Core.CommandHierarchy.UnitSubordinate>(who).Commander.IsNull) continue;
                into.Add(who);
            }
        }

        /// <summary>The force a host's preset crew takes: the request's <see cref="EntityInfo"/>, else its type's faction.</summary>
        public static ForceId ForceOf(TkbTemplate? template, IReadOnlyList<object>? components)
        {
            if (components != null)
                foreach (var c in components)
                    if (c is EntityInfo info) return info.ForceId;
            return template?.GetDescriptor<BehaviorProfileDto>()?.Faction ?? ForceId.Neutral;
        }
    }

    // ⭐ CE-13111 — CarriedLoad lives in Hrot.Core (EntityCreation/CarriedLoad.cs), same namespace: behaviors' wave play builds it and does not reference Hrot.Common.

    /// <summary>
    /// ⭐⭐ WS-4 (W-I) — boards each preset passenger (<see cref="PresetSeatIntent"/>) into its seat once its host is there: a weapon into
    /// its station, a soldier into his crew seat (<see cref="Embarkation.TryEmbarkAt"/>, the seat the TYPE names), then drops the intent.
    /// Runs on every node that builds the entity-creation pack; only the creating node holds an intent.
    /// </summary>
    [UpdateInPhase(SystemPhase.Input)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class SeatPresetSystem : IEcsModuleSystem
    {
        private readonly NetworkEntityMap _entityMap;
        [Fdp.Core.FrameScratch("scratch — cleared at the top of each run and filled from this frame's world")]
        private readonly List<Entity> _done = new();

        public SeatPresetSystem(NetworkEntityMap entityMap) => _entityMap = entityMap;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<PresetSeatIntent>()) return;
            _done.Clear();
            foreach (var e in repo.Query().With<PresetSeatIntent>().Build())
            {
                var intent = repo.GetComponentRO<PresetSeatIntent>(e);
                if (!_entityMap.TryGetEntity(intent.HostNetworkId, out var host) || !repo.IsAlive(host)
                    || !repo.HasComponent<PassengerBuffer>(host)) continue;   // the host is not here yet
                var result = Embarkation.TryEmbarkAt(repo, e, host, intent.Seat);
                if (result is not (EmbarkResult.Applied or EmbarkResult.AlreadyAboard))
                    FdpLog<SeatPresetSystem>.Warn($"[SeatPresets] preset passenger {e} could not board seat {intent.Seat} of {host}: {result}");
                _done.Add(e);
            }
            foreach (var e in _done) repo.RemoveComponent<PresetSeatIntent>(e);
        }
    }
}

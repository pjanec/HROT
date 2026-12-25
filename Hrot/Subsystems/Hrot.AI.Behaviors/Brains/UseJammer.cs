using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13053</c> (TF-6, TF-7, R-4412…R-4415; 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §6, §6a) — a soldier's HAND JAMMER, beside
    /// whatever task he is on: he switches it ON when an identified drone threatens him or a man of his squad (an FPV closing on him inside 150 m whatever
    /// its line, R-15000; a bomber hovering over him; a recon drone or rotors only heard never), and OFF once no threatening drone has been seen
    /// for <see cref="OffAfterSeconds"/> (⭐ CE-6620: a recon drone overhead does not hold it on) (the research's price: every second on counts toward the other side's direction-finding fix, so he keeps the
    /// burst short).
    /// <para>No state of its own: "on" is the jammer's own emission record (<see cref="Fdp.Toolkit.Motion.JammerEmissions.Transmits"/>), "the last air
    /// contact" his memory's newest air sighting. His jammer is a carried device (a <see cref="DeviceInfo"/> occupant of his kit seats) whose type
    /// carries <see cref="JammerDto"/>. Positions and one TKB read only (R-2037); allocation-free.</para>
    /// </summary>
    public static class UseJammer
    {
        /// <summary>He switches it off this long (s) after the last air contact (TF-6: "OFF 20 s after the last air contact").</summary>
        public const float OffAfterSeconds = 20f;

        /// <summary>The jammer <paramref name="man"/> carries (the first carried device whose type is a jammer), or null.</summary>
        public static Entity JammerOf(EntityRepository world, Entity man)
        {
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.IsComponentTypeRegistered<DeviceInfo>()
                || !world.HasComponent<PassengerBuffer>(man)) return Entity.Null;
            ref readonly var seats = ref world.GetComponentRO<PassengerBuffer>(man);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var item = seats.Passengers[i];
                if (item.IsNull || !world.IsAlive(item) || !world.HasComponent<DeviceInfo>(item)) continue;
                if (CombatTkb.TryGetTemplate(world, item, out var t) && t.GetDescriptor<JammerDto>() != null) return item;
            }
            return Entity.Null;
        }

        /// <summary>⭐ R-15000 — what he jams for: a drone attacking the man (<see cref="AirThreat.AttackingMe"/>), or an FPV closing on him inside 150 m
        /// (<see cref="AirThreat.FpvClosing"/>).</summary>
        private static bool Threatens(EntityRepository world, Entity man, Entity drone)
            => AirThreat.AttackingMe(world, man, drone) || AirThreat.FpvClosing(world, man, drone);

        /// <summary>Does an identified drone he remembers threaten him or a live man of his squad (his commander's roster)? ⭐ CE-6620 — with
        /// <paramref name="seenWithin"/>: only a drone he has seen within that many seconds counts (the off rule's window).</summary>
        public static unsafe bool UnderAttack(EntityRepository world, Entity man, float seenWithin = float.PositiveInfinity)
        {
            if (!world.HasComponent<TargetMemory>(man)) return false;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(man);
            var commander = world.IsComponentTypeRegistered<UnitSubordinate>() && world.HasComponent<UnitSubordinate>(man)
                ? world.GetComponentRO<UnitSubordinate>(man).Commander : Entity.Null;
            bool squad = !commander.IsNull && world.IsAlive(commander) && world.IsComponentTypeRegistered<UnitRoster>() && world.HasComponent<UnitRoster>(commander);
            for (int i = 0; i < mem.Count; i++)
            {
                if (TargetMemory.IsAnonymous(in mem, i) || !Fdp.Toolkit.Perception.AirContacts.IsAir(world, in mem, i)) continue;
                if (!float.IsPositiveInfinity(seenWithin) && !DroneTargets.SeenWithin(world, mem.LastSeenTick[i], seenWithin)) continue;   // ⭐ CE-6620
                var drone = new Entity((ulong)mem.EntityIds[i]);
                if (!world.IsAlive(drone) || !Injury.IsInTheFight(world, drone)) continue;
                if (Threatens(world, man, drone)) return true;
                if (!squad) continue;
                ref readonly var roster = ref world.GetComponentRO<UnitRoster>(commander);
                for (int k = 0; k < roster.Count; k++)
                {
                    var mate = roster.SubordinateEntities[k];
                    if (mate == man || mate.IsNull || !world.IsAlive(mate) || !Injury.IsInTheFight(world, mate)) continue;
                    if (Threatens(world, mate, drone)) return true;
                }
            }
            return false;
        }

        /// <summary>Has anything in the air (seen or heard) been in his memory within <paramref name="seconds"/>?</summary>
        public static unsafe bool AirWithin(EntityRepository world, Entity man, float seconds)
        {
            if (!world.HasComponent<TargetMemory>(man)) return false;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(man);
            for (int i = 0; i < mem.Count; i++)
                if (Fdp.Toolkit.Perception.AirContacts.IsAir(world, in mem, i) && DroneTargets.SeenWithin(world, mem.LastSeenTick[i], seconds)) return true;
            return false;
        }

        /// <summary>When the jammer was switched on (its emission record's <c>OnSince</c>); 0 with no record.</summary>
        public static double OnSince(EntityRepository world, Entity jammer)
            => world.HasComponent<Fdp.Toolkit.Perception.Radar.RadarEmission>(jammer) ? (double)world.GetComponentRO<Fdp.Toolkit.Perception.Radar.RadarEmission>(jammer).OnSince : 0d;

        /// <summary>One frame of the rule for <paramref name="man"/> — ⛔ serial (it writes his jammer's emission record, another entity: R-5).</summary>
        public static void Step(EntityRepository world, Entity man, double now)
        {
            if (!Injury.IsInTheFight(world, man)) return;
            var jammer = JammerOf(world, man);
            if (jammer.IsNull) return;
            bool on = Fdp.Toolkit.Motion.JammerEmissions.Transmits(world, jammer);
            if (!on && UnderAttack(world, man)) Fdp.Toolkit.Motion.JammerEmissions.Switch(world, jammer, on: true, now);
            // ⭐ the moment he switched it on counts as an air contact too: a drone that struck or fell leaves his memory at once (📐 front-jammer-burst:
            //   off 1.25 s after on), and "20 s after the last air contact" must not end the burst before 20 s
            // ⭐⭐ CE-6620 (tutorial M3, R-3130 realism) — OFF once no THREATENING drone has been seen for 20 s: the same question the ON rule asks. ⛔ Before,
            //   ANY air contact held it on, so a recon drone circling over the trench — never a reason to switch on — kept the jammer emitting for good,
            //   the long burst the direction-finding price forbids (📐 tut-m3-soldiers-vs-drones: on at 78 s, the FPV down at 82 s, still on at 125 s).
            else if (on && !UnderAttack(world, man, OffAfterSeconds) && now - OnSince(world, jammer) > OffAfterSeconds)
                Fdp.Toolkit.Motion.JammerEmissions.Switch(world, jammer, on: false, now);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13053</c> — runs <see cref="UseJammer.Step"/> for every man who remembers something (a carried jammer is checked inside), SERIAL — the
    /// jammer's emission record has one writer, <c>JammerEmissions.Switch</c>, and it must not run in the parallel brain phase (Trench Fighting §11 R-5).
    /// Gated on the brain's authority, as <see cref="UnderFireMoveSystem"/>.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [UpdateAfter(typeof(UnderFireMoveSystem))]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class UseJammerSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _men;

        public UseJammerSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<PassengerBuffer>() || !repo.IsComponentTypeRegistered<DeviceInfo>()
                || !repo.IsComponentTypeRegistered<TargetMemory>() || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Radar.RadarEmission>()) return;
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
            _men ??= repo.Query().With<PassengerBuffer>().With<TargetMemory>().Build();
            foreach (var e in _men)
            {
                if (_gateOnAuthority && !(repo.HasComponent<BehaviorState>(e) && repo.HasAuthority<BehaviorState>(e))) continue;
                UseJammer.Step(repo, e, now);
            }
        }
    }
}

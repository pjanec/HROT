using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13088</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.10 DW-27…DW-29; 🔒 user `2026-12-20`: <i>"the drones are expendables like
    /// ammo … create the individual drone entities in the group when the play starts"</i>) — a drone HQ answers a strike by asking ONE creation: a strike GROUP (a unit)
    /// and N drones beside its launch point. The stock falls at once; the group gets its drones and its play once they exist on this node
    /// (<see cref="DroneStrikeGroupSystem"/> — the <see cref="OneManCommand"/> pattern, CE-2375: creation is cross-cluster, R-2081). Two requests ⇒ two groups, side by side.
    /// </summary>
    public static class DroneStrikeGroups
    {
        /// <summary>⭐ <c>CE-2622</c> — <paramref name="hq"/> is an emergency STATION (its type carries <c>StationDto</c>, CE-13294).</summary>
        internal static bool IsStation(EntityRepository world, Entity hq)
            => Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>() != null;

        /// <summary>⭐ <c>CE-13315</c> — who a station's launched group joins: the station's commander when that is a live <c>SupportCommand</c> HQ, else the station.</summary>
        internal static Entity HeadquartersOf(EntityRepository world, Entity station)
        {
            if (!world.IsComponentTypeRegistered<UnitSubordinate>() || !world.HasComponent<UnitSubordinate>(station)) return station;
            var commander = world.GetComponentRO<UnitSubordinate>(station).Commander;
            return !commander.IsNull && world.IsAlive(commander) && !SupportCommandBehavior.NotCommandingSupport(commander, world) ? commander : station;
        }

        /// <summary>
        /// ⭐ <c>CE-3921</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.2) — the ONE "where does a STATION's AIRCRAFT start and land":
        /// its roof pad (<c>StationDto.Pad</c>: a local point). False — the bay — for anything else: not a station, no pad.
        /// <para>⭐ <c>CE-3922</c> (R-3151) — HERE the height is the type's <c>HeightM</c> above the station: right on the ground plane (what the recovery
        /// reads), and the launch's fallback. The roof itself is the terrain's, ASKED of the EQS before an aircraft launches (<c>FindPadSurface</c>,
        /// <c>StationLaunch</c>) and handed to <see cref="Launch"/>; the brain reads no terrain.</para>
        /// </summary>
        internal static bool TryPadOf(EntityRepository world, Entity hq, out Vector3 pad)
        {
            pad = default;
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t) || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>()?.Pad is not { } p) return false;
            pad = DroneHqs.LaunchPointOf(world, hq, p.ForwardM, p.LeftM);
            pad.Z += p.HeightM;
            return true;
        }

        /// <summary>⭐ <c>CE-3922</c> — how high over the station a surface must be to be a roof at all (m); lower ⇒ the type's height.</summary>
        private const float PadRaisedM = 1f;

        /// <summary>⭐ <c>CE-3922</c> — does launching <paramref name="type"/> from <paramref name="hq"/> need its pad's height (an aircraft, a station with a pad)?</summary>
        internal static bool NeedsPadHeight(EntityRepository world, Entity hq, long type)
            => IsAircraftType(world, type) && TryPadOf(world, hq, out _);

        /// <summary>⭐ <c>CE-3921</c> — is <paramref name="type"/> an aircraft (its type's locomotion moves in the air)?</summary>
        private static bool IsAircraftType(EntityRepository world, long type)
            => world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
               && world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!.TryGetByType((TkbTypeId)type, out var t) && t != null
               && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.LocomotionDto>() is { } l && Locomotions.DomainOf(l.Class) == MotionDomain.Air;

        /// <summary>The name a strike group carries after its HQ's: how the brain recognises it (no creation result reaches the brain node), and dissolves it when empty.</summary>
        public const string Marker = " strike ";

        /// <summary>A drone's sideways spacing at the launch point (m), so N drones do not stand in one spot.</summary>
        public const float SpacingM = 1.5f;

        /// <summary>⭐ <c>CE-13090</c> (DW-31) — how far BELOW a flying platform (m) its drones are released: clear of its body and its rotor.</summary>
        public const float DropBelowM = 5f;

        /// <summary>
        /// Asks for a strike group of <paramref name="drones"/> (type, count) from <paramref name="hq"/>'s stock, to run <paramref name="play"/> with
        /// <paramref name="paramsJson"/> (empty: no play — the caller gives one later). False, with nothing changed, when this node cannot create, the HQ has no stock or
        /// too few of a type, or it cannot launch now (destroyed, or damaged and not yet repaired — <see cref="DroneHqs.CanLaunch"/>).
        /// </summary>
        public static bool Request(EntityRepository world, Entity hq, ReadOnlySpan<(long Type, int Count)> drones, string play, string paramsJson,
                                   float padSurfaceZ = float.NaN, string playEach = "")   // ⭐ CE-3922 — the EQS's answer for a station's pad; NaN = none
        {
            if (drones.Length == 0 || !world.Bus.IsRegisteredManaged<EntityCreationRequest>()) return false;
            if (!DroneStocks.TryRead(world, hq, out var stock) || !world.HasComponent<SimTransform>(hq) || !world.HasComponent<EntityInfo>(hq)) return false;
            Fdp.Toolkit.Tkb.Domain.DroneHqDto? hqType = null;
            if (Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var template)) hqType = template.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>();
            if (!DroneHqs.CanLaunch(world, hq, OneManCommand.Now(world), hqType)) return false;
            int total = 0;
            for (int i = 0; i < drones.Length; i++)
            {
                if (drones[i].Count <= 0) return false;
                // the same type twice in one request counts once against the stock
                int need = 0;
                for (int k = 0; k < drones.Length; k++) if (drones[k].Type == drones[i].Type) need += drones[k].Count;
                if (DroneStocks.CountOf(in stock, drones[i].Type) < need) return false;
                total += drones[i].Count;
            }
            int hqNid = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, hq);
            if (hqNid == 0) return false;   // its drones could not name their HQ

            var info = world.GetComponentRO<EntityInfo>(hq);
            string group = GroupNameOf((string)info.Name, stock.Launched + 1);
            if (hqType is { ReleaseOpening: >= 0 }) return HatchReleases.Begin(world, hq, group, drones, total, play, paramsJson);   // ⭐ CE-19028 — out of its hatch, one by one
            var names = new string[total];
            var types = new long[total];
            int n = 0;
            for (int i = 0; i < drones.Length; i++)
            {
                DroneStocks.TryTake(ref stock, drones[i].Type, drones[i].Count);
                for (int c = 0; c < drones[i].Count; c++, n++)
                {
                    names[n] = DroneNameOf(group, n + 1);
                    types[n] = drones[i].Type;
                }
            }
            Launch(world, hq, hqNid, hqType, ref stock, group, names, types, null, play, paramsJson, padSurfaceZ, playEach);
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-13111</c> (W&amp;B §10.11) — the ONE launch path of a carrier (a drone HQ's strike group, a ship's boat wave): asks ONE creation for the group unit
        /// <paramref name="group"/> and one per item (<paramref name="names"/> / <paramref name="types"/>, side by side at the launch point, each linked to its HQ, with
        /// <paramref name="extras"/>[k] added when given — a boat's <c>CarriedLoad</c>), writes the already-reduced <paramref name="stock"/> and remembers the group as
        /// pending (<see cref="DroneStrikeGroupSystem"/> gives it its items and <paramref name="play"/> once they exist here). ⭐ <c>CE-3921</c> — a station's
        /// AIRCRAFT starts at its roof pad (<see cref="TryPadOf"/>), everything else at the launch point; a group of aircraft only starts there too.
        /// </summary>
        internal static void Launch(EntityRepository world, Entity hq, int hqNid, Fdp.Toolkit.Tkb.Domain.DroneHqDto? hqType, ref DroneStock stock, string group,
                                    string[] names, long[] types, object?[]? extras, string play, string paramsJson, float padSurfaceZ = float.NaN, string playEach = "")
        {
            var info = world.GetComponentRO<EntityInfo>(hq);
            var rot = world.GetComponentRO<SimTransform>(hq).Rotation;
            // ⭐ CE-13090 (Drone_War §14.11 DW-31) — a FLYING platform (a helicopter) releases its drones in the air: under it, at its velocity; a standing one beside it
            bool flying = InFlight(world, hq, out var platformVelocity);
            Vector3 at = flying ? (Vector3)world.GetComponentRO<SimTransform>(hq).Position - new Vector3(0f, 0f, DropBelowM)
                            : (Vector3)DroneHqs.LaunchPointOf(world, hq, hqType?.LaunchForwardM ?? 6f, hqType?.LaunchSideM ?? 0f);
            bool beside = !flying && hqType is { LaunchSideM: not 0f };   // ⭐ CE-19048 — beside a hull: one behind the other along it
            var side = Vector3.Transform(beside ? Vector3.UnitX : Vector3.UnitY, rot); side.Z = 0f;
            side = side.LengthSquared() < 1e-6f ? Vector3.UnitY : Vector3.Normalize(side);
            float spacing = extras != null ? BoatSpacingM : SpacingM;

            int total = names.Length;
            bool hasPad = TryPadOf(world, hq, out var pad);
            if (hasPad && padSurfaceZ > world.GetComponentRO<SimTransform>(hq).Position.Z + PadRaisedM) pad.Z = padSurfaceZ;   // ⭐ CE-3922 — the roof
            bool allAir = hasPad;
            for (int n = 0; allAir && n < total; n++) allAir = IsAircraftType(world, types[n]);
            AskForGroup(world, hq, group, allAir ? pad : at, rot, info.ForceId);
            for (int n = 0; n < total; n++)
            {
                float off = (n - (total - 1) * 0.5f) * spacing;
                var from = hasPad && IsAircraftType(world, types[n]) ? pad : at;
                AskForItem(world, types[n], names[n], hqNid, from + side * off, rot, info.ForceId, flying ? platformVelocity : null,   // ⭐ CE-13090 — it leaves the rack at the platform's speed
                           extras != null && n < extras.Length ? extras[n] : null);
            }
            world.SetComponent(hq, stock);
            Remember(world, hq, new PendingStrikeGroup
            {
                GroupName = group, DroneNames = names, DroneTypes = types, Play = play ?? "", PlayEach = playEach ?? "", ParamsJson = paramsJson ?? "", AskedAt = (SimInstant)OneManCommand.Now(world),
            });
        }

        /// <summary>⭐ <c>CE-13439</c> — what a carrier's group IS: a civil station's is its service's crew (a police patrol, …), everyone else's an infantry squad.</summary>
        internal static long GroupTypeFor(EntityRepository world, Entity hq)
        {
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t) || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>() is not { } station)
                return Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad;
            return station.Service switch
            {
                Fdp.Toolkit.Tkb.Domain.EmergencyService.Police or Fdp.Toolkit.Tkb.Domain.EmergencyService.ArmedResponse => Hrot.Map.Common.TkbEntityTypes.Unit_PolicePatrol,
                Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire => Hrot.Map.Common.TkbEntityTypes.Unit_FireCrew,
                Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance => Hrot.Map.Common.TkbEntityTypes.Unit_AmbulanceCrew,
                _ => Hrot.Map.Common.TkbEntityTypes.Unit_NewsCrew,
            };
        }

        /// <summary>Is this a type a carrier's group can be?</summary>
        internal static bool IsGroupType(long type)
            => type == Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad
               || type is >= Hrot.Map.Common.TkbEntityTypes.Unit_PolicePatrol and <= Hrot.Map.Common.TkbEntityTypes.Unit_NewsCrew;

        /// <summary>Asks for the group unit.</summary>
        internal static void AskForGroup(EntityRepository world, Entity hq, string group, Vector3 at, Quaternion rot, ForceId force)
            => world.Bus.PublishManaged(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(),
                OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                TkbType = (TkbTypeId)GroupTypeFor(world, hq),
                InitType = ReliableInitType.None,
                InitialComponents = new List<object>
                {
                    new SimTransform { Position = at, Rotation = rot },
                    new EntityInfo { Name = group, ForceId = force },
                },
            });

        /// <summary>Asks for one item of the group (a drone, a boat), linked to its HQ; <paramref name="velocity"/>: it is born moving.</summary>
        internal static void AskForItem(EntityRepository world, long type, string name, int hqNid, Vector3 at, Quaternion rot, ForceId force, Vector3? velocity, object? extra)
        {
            var born = new List<object>
            {
                new SimTransform { Position = at, Rotation = rot },
                new EntityInfo { Name = name, ForceId = force },
                new DroneHqLink { Hq = new EntityLink(new EntityRef(hqNid)) },
            };
            if (velocity is { } v) born.Add(new SimVelocity { Linear = v });
            if (extra != null) born.Add(extra);
            world.Bus.PublishManaged(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(),
                OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                TkbType = (TkbTypeId)type,
                InitialComponents = born,
            });
        }

        /// <summary>Adds <paramref name="group"/> to the groups <paramref name="hq"/> is waiting for.</summary>
        internal static void Remember(EntityRepository world, Entity hq, PendingStrikeGroup group)
        {
            var pending = world.HasManagedComponent<PendingStrikeGroups>(hq) ? ((ISimulationView)world).GetManagedComponentRO<PendingStrikeGroups>(hq).Groups : Array.Empty<PendingStrikeGroup>();
            var next = new PendingStrikeGroup[pending.Count + 1];
            for (int i = 0; i < pending.Count; i++) next[i] = pending[i];
            next[pending.Count] = group;
            world.SetManagedComponent(hq, new PendingStrikeGroups { Groups = next });
        }

        /// <summary>⭐ <c>CE-13111</c> — boats of a wave side by side at the launch point (m): an RHIB is 3.5 m wide.</summary>
        public const float BoatSpacingM = 15f;

        /// <summary>
        /// ⭐ <c>CE-13090</c> (DW-31) — is the platform in the air (<see cref="FlightState.Airborne"/> — its motion model sets it 0 on its gear), and its velocity. A platform
        /// with no flight state (a truck, the post) is never in flight.
        /// </summary>
        public static bool InFlight(EntityRepository world, Entity platform, out Vector3 velocity)
        {
            velocity = world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(platform) ? world.GetComponentRO<SimVelocity>(platform).Linear : Vector3.Zero;
            return world.IsComponentTypeRegistered<FlightState>() && world.HasComponent<FlightState>(platform) && world.GetComponentRO<FlightState>(platform).Airborne != 0;
        }

        public static string GroupNameOf(string hq, int seq)
        {
            string h = hq ?? "";
            if (h.Length > 36) h = h.Substring(0, 36);
            return h + Marker + seq.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string DroneNameOf(string group, int k) => group + " #" + k.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Is <paramref name="name"/> a strike group's (its HQ's name, the marker, a number)?</summary>
        public static bool IsStrikeGroupName(string name)
        {
            int i = name.LastIndexOf(Marker, StringComparison.Ordinal);
            if (i < 0 || i + Marker.Length >= name.Length) return false;
            for (int k = i + Marker.Length; k < name.Length; k++) if (name[k] < '0' || name[k] > '9') return false;
            return true;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13088</c> (§14.10 DW-28 / DW-29) — on the HQ's brain node, each frame: ① a pending strike group whose group and drones all exist here — the drones are
    /// assigned under it and it gets its play; not all there in <see cref="GiveUpSeconds"/> ⇒ the drones that never came go back into the stock. ② An UNUSED drone back
    /// home — alive, on the ground, within <see cref="RecoverM"/> of its HQ's launch point, after it has flown (its battery drained: the motion node drains it only in the
    /// air) — is removed and its HQ's stock gains one. ③ A strike group with no live drone left (and none pending) dissolves. Serial (it writes the HQ's stock while
    /// walking the drones; it creates and removes entities). ⛔⛔ Hot path (R-2084): queries built once; a steady frame with nothing pending allocates nothing.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class DroneStrikeGroupSystem : IEcsModuleSystem
    {
        public const double GiveUpSeconds = 20.0;
        /// <summary>How near its HQ's launch point (m, on the ground plane) a landed drone is taken back into the stock.</summary>
        public const float RecoverM = 25f;
        /// <summary>A battery above this has not flown since it was launched (the motion node drains only an airborne drone).</summary>
        public const float UnflownCharge = 0.999f;

        private readonly bool _gateOnAuthority;
        private EntityQuery? _hqs, _drones, _units;

        public DroneStrikeGroupSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        /// <summary>Diagnostics — groups given their drones, drones taken back, groups dissolved.</summary>
        [field: WorldDerived("diagnostic counter")] public int Assigned { get; private set; }
        [field: WorldDerived("diagnostic counter")] public int Recovered { get; private set; }
        [field: WorldDerived("diagnostic counter")] public int Dissolved { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository world || !world.IsComponentTypeRegistered<DroneStock>()) return;
            double now = OneManCommand.Now(world);
            _hqs ??= world.Query().With<DroneStock>().WithManaged<PendingStrikeGroups>().Build();   // PendingStrikeGroups: CognitiveComponentRegistry
            foreach (var hq in _hqs) if (Owns(world, hq)) Settle(world, hq, now);
            if (world.IsComponentTypeRegistered<DroneHqLink>() && world.IsComponentTypeRegistered<DroneBattery>() && world.IsComponentTypeRegistered<FlightState>())
            {
                _drones ??= world.Query().With<DroneHqLink>().With<DroneBattery>().With<FlightState>().With<SimTransform>().Build();
                foreach (var d in _drones) TryRecover(world, d);
            }
            _units ??= world.Query().With<UnitRoster>().With<EntityInfo>().With<TkbIdentity>().Build();
            foreach (var g in _units) TryDissolve(world, g);
        }

        private bool Owns(EntityRepository world, Entity hq) => !_gateOnAuthority || world.HasAuthority<DroneStock>(hq);

        // ① ──────────────────────────────────────────────────────────────────────────────────────────────────────────────
        private void Settle(EntityRepository world, Entity hq, double now)
        {
            var groups = ((ISimulationView)world).GetManagedComponentRO<PendingStrikeGroups>(hq).Groups;
            List<PendingStrikeGroup>? keep = null;
            bool changed = false;
            var force = world.GetComponentRO<EntityInfo>(hq).ForceId;
            for (int i = 0; i < groups.Count; i++)
            {
                var p = groups[i];
                if (p.Release is { Stage: HatchStage.HandedOver })
                {
                    if (HatchReleases.Runs(world, FindUnit(world, p.GroupName, force), p, now)) changed = true; else (keep ??= new List<PendingStrikeGroup>()).Add(p);
                    continue;
                }
                if (p.Release is { Stage: < HatchStage.AllOut })
                {
                    // ⭐ CE-19028 — still coming out of the hatch: the group is not waited for (nor given up) until the last one is clear
                    var q = HatchReleases.Step(world, hq, p, now);
                    if (!ReferenceEquals(q, p)) changed = true;
                    if (q == null) continue;
                    if (q.Release is { Stage: < HatchStage.AllOut }) { (keep ??= new List<PendingStrikeGroup>()).Add(q); continue; }
                    p = q;
                }
                var group = FindUnit(world, p.GroupName, force);
                bool all = !group.IsNull;
                for (int k = 0; all && k < p.DroneNames.Count; k++) all = !FindDrone(world, p.DroneNames[k], force).IsNull;
                if (all)
                {
                    // ⭐ CE-13316 (drone) — the behaviour each launched VEHICLE takes (a police shift going on the beat), as distinct from the GROUP's
                    //   play above. ⚠ 📐 Measured: assigning a per-vehicle behaviour to the group instead CRASHES the sim ("missing NavigationIntent") —
                    //   a unit is not a thing that drives. Origin Superior, so the type's default cannot take it back.
                    if (p.PlayEach.Length > 0 && world.Bus.IsRegisteredManaged<AssignBehaviorEvent>())
                        for (int k = 0; k < p.DroneNames.Count; k++)
                        {
                            var each = FindDrone(world, p.DroneNames[k], force);
                            if (!each.IsNull)
                                world.Bus.PublishManaged(new AssignBehaviorEvent { Entity = each, BehaviorName = p.PlayEach, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
                        }
                    for (int k = 0; k < p.DroneNames.Count; k++)
                        if (world.Bus.IsRegistered<CmdAssignSubordinate>())
                            world.Bus.Publish(new CmdAssignSubordinate { Subordinate = FindDrone(world, p.DroneNames[k], force), Commander = group, Designation = TacticalDesignation.Wingman });
                    // ⭐ CE-2622 (PLAN_Living_City D-25) / CE-13315 (§21.4) — a STATION's launched group joins the station's commander when that is a
                    //   SupportCommand HQ, else it stays the station's: the same event, once more
                    if (DroneStrikeGroups.IsStation(world, hq) && world.Bus.IsRegistered<CmdAssignSubordinate>())
                        world.Bus.Publish(new CmdAssignSubordinate { Subordinate = group, Commander = DroneStrikeGroups.HeadquartersOf(world, hq), Designation = TacticalDesignation.Support });
                    // ⭐ CE-13122 — a BOAT WAVE's group is a unit of boats, never an infantry squad: no squad SOP of its own (📌 sr-raid-opposed: the default squad SOP
                    //   reacted to the beach sentry — ReactToContact over BoatWave — gave the RHIBs a man's AdvanceTo / CombatPosture and they drifted back to the ship; the
                    //   men aboard keep their own squads' SOPs). Set at Superior, so the type's default cannot take it back.
                    // ⭐ CE-18114 (tutorial, the Living City showcase) — and a STATION's group is a car and its crew, no infantry squad either: 📌 lc-showcase-square — the squad SOP's SquadHold gave
                    //   the police car CombatPosture over the HQ's EmergencyRun, it stopped in the open 170 m short and the ambulance behind drove into it. Its orders come from the HQ alone.
                    if ((ShipToShore.IsWaveName(p.GroupName) || DroneStrikeGroups.IsStation(world, hq)) && world.Bus.IsRegisteredManaged<AssignSopEvent>())
                        world.Bus.PublishManaged(new AssignSopEvent { Entity = group, BehaviorName = Hrot.Map.Definitions.Behavior.BehaviorNames.InertSop, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
                    if (p.Play.Length > 0 && world.Bus.IsRegisteredManaged<AssignBehaviorEvent>())
                        world.Bus.PublishManaged(new AssignBehaviorEvent { Entity = group, BehaviorName = p.Play, JsonParams = p.ParamsJson.Length > 0 ? p.ParamsJson : "{}", Origin = BehaviorOrigin.Superior });
                    if (ShipToShore.IsWaveName(p.GroupName)) ShipToShore.CoverLanding(world, hq, group, p.ParamsJson);   // ⭐ CE-13122 (SR-9) — the landing's own fires
                    if (p.Release != null) (keep ??= new List<PendingStrikeGroup>()).Add(p with { Release = p.Release with { Stage = HatchStage.HandedOver, Since = (SimInstant)now } });   // ⭐ CE-19028 — done when it runs it
                    Assigned++;
                    changed = true;
                    continue;
                }
                if (now - p.AskedAt >= GiveUpSeconds)
                {
                    // the drones that never came are still the stock's
                    var stock = world.GetComponentRO<DroneStock>(hq);
                    for (int k = 0; k < p.DroneNames.Count; k++)
                        if (FindDrone(world, p.DroneNames[k], force).IsNull) DroneStocks.Put(ref stock, p.DroneTypes[k], recovered: false);
                    world.SetComponent(hq, stock);
                    changed = true;
                    continue;
                }
                (keep ??= new List<PendingStrikeGroup>()).Add(p);
            }
            if (!changed) return;
            if (keep == null || keep.Count == 0) world.RemoveComponent<PendingStrikeGroups>(hq);
            else world.SetManagedComponent(hq, new PendingStrikeGroups { Groups = keep.ToArray() });
        }

        // ② ──────────────────────────────────────────────────────────────────────────────────────────────────────────────
        private void TryRecover(EntityRepository world, Entity drone)
        {
            if (world.GetLifecycleState(drone) == EntityLifecycle.TearDown) return;
            if (world.GetComponentRO<FlightState>(drone).Airborne != 0 || world.GetComponentRO<DroneBattery>(drone).Remaining01 > UnflownCharge) return;
            if (world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && world.HasComponent<Fdp.Toolkit.Combat.Components.Health>(drone)
                && world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(drone).Current <= 0f) return;   // a wreck is not stock
            var hq = DroneHqs.HqOf(world, drone);
            if (hq.IsNull || !world.HasComponent<DroneStock>(hq) || !DroneHqs.Stands(world, hq) || !Owns(world, hq) || !world.HasComponent<TkbIdentity>(drone)) return;
            float fwd = 6f;
            if (Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>() is { } dto) fwd = dto.LaunchForwardM;
            var home = DroneHqs.LaunchPointOf(world, hq, fwd);
            var at = world.GetComponentRO<SimTransform>(drone).Position;
            float dx = at.X - home.X, dy = at.Y - home.Y;
            if (dx * dx + dy * dy > RecoverM * RecoverM) return;
            var stock = world.GetComponentRO<DroneStock>(hq);
            if (!DroneStocks.Put(ref stock, (long)world.GetComponentRO<TkbIdentity>(drone).TkbType, recovered: true)) return;
            world.SetComponent(hq, stock);
            if (Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(world, drone, "drone back in its HQ's stock")) world.SetLifecycleState(drone, EntityLifecycle.TearDown);
            else world.DestroyEntity(drone);
            Recovered++;
        }

        // ③ ──────────────────────────────────────────────────────────────────────────────────────────────────────────────
        private void TryDissolve(EntityRepository world, Entity group)
        {
            if (world.GetLifecycleState(group) == EntityLifecycle.TearDown) return;
            if (!DroneStrikeGroups.IsGroupType((long)world.GetComponentRO<TkbIdentity>(group).TkbType)) return;
            if (_gateOnAuthority && !(world.HasComponent<BehaviorState>(group) && world.HasAuthority<BehaviorState>(group))) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(group);
            if (roster.Count == 0) return;   // not given its drones yet (or never: a pending group is settled by ①, an unassigned one is not ours to judge)
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (!m.IsNull && world.IsAlive(m) && world.GetLifecycleState(m) != EntityLifecycle.TearDown) return;
            }
            string gname = (string)world.GetComponentRO<EntityInfo>(group).Name;
            if (!DroneStrikeGroups.IsStrikeGroupName(gname) && !ShipToShore.IsWaveName(gname)) return;   // ⭐ CE-13111 — a boat wave dissolves as a strike group does
            if (Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(world, group, "strike group spent")) world.SetLifecycleState(group, EntityLifecycle.TearDown);
            else world.DestroyEntity(group);
            Dissolved++;
        }

        private static Entity FindUnit(EntityRepository world, string name, ForceId force) => FindAny(world, name, force, unit: true);

        internal static Entity FindDrone(EntityRepository world, string name, ForceId force) => FindAny(world, name, force, unit: false);

        /// <summary>The entity named <paramref name="name"/> of <paramref name="force"/> (a unit with no roster yet is found here too).</summary>
        private static Entity FindAny(EntityRepository world, string name, ForceId force, bool unit)
        {
            foreach (var e in world.Query().With<EntityInfo>().With<TkbIdentity>().Build())
            {
                ref readonly var info = ref world.GetComponentRO<EntityInfo>(e);
                if (info.ForceId != force || (string)info.Name != name) continue;
                bool isUnit = DroneStrikeGroups.IsGroupType((long)world.GetComponentRO<TkbIdentity>(e).TkbType);
                if (isUnit == unit) return e;
            }
            return Entity.Null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13077</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.9b; 🔒 user `2026-12-21`: <i>"the whole radio signal strength is nothing for the brain. This is
    /// something what a muscle must model and calculate … It needs to simply read it from that component"</i>) — a drone's RADIO to its operator, MODELLED on the motion node
    /// (<see cref="RadioLinkSystem"/>, where the drone's position is owned: it knows the walls, the ground, the station and the jammers) and READ by the brain (the pilot's
    /// failsafe), the station and its OSD. ⛔ The brain never computes it. Unmanaged, recorded, the MUSCLE group, topic <c>dtRadioLink</c> 272 (on change).
    /// <para>⛔ SUPERSEDED: the radio fields lived on <see cref="DroneLink"/> and the drone's brain computed them (<c>RemoteLinks.Of</c>); <see cref="DroneLink"/> keeps only the
    /// pilot's telemetry.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.RadioLink)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct RadioLink
    {
        /// <summary>0 … 1 — the signal it has.</summary>
        public float Quality;
        /// <summary>1 inside an enemy jammer's bubble (a radio drone).</summary>
        public byte Jammed;
        /// <summary>1 when it has no usable link: no signal, jammed, no station, or its own radio failed.</summary>
        public byte Lost;
        /// <summary>The satellites it sees: <see cref="RemoteLinks.GpsSatsHealthy"/>, or 0 (GPS lost).</summary>
        public byte GpsSats;
        /// <summary>Diagnostic — the wall panels between it and its station (a radio drone).</summary>
        public byte Walls;
        /// <summary>Diagnostic — 1 when the ground stands between it and its station.</summary>
        public byte TerrainBlocked;
    }

    /// <summary>⭐ <c>CE-13077</c> — THE radio model, and how a reader asks it.</summary>
    public static class RadioLinks
    {
        /// <summary>⭐ DW-17 — the signal one wall panel between the drone and its station takes away (a share of full; ⚠ design value): three walls and the link is gone
        /// (the handoff's "one wall, three walls ⇒ lost").</summary>
        public const float WallLoss = 0.34f;
        /// <summary>The share of the signal left when the ground stands between them (diffraction keeps a little; ⚠ design value).</summary>
        public const float TerrainShare = 0.1f;

        /// <summary>How high above the station's position its antenna is (m) — a man's controller held up, a post's mast.</summary>
        public const float AntennaM = 1.5f;

        [ThreadStatic] private static List<Fdp.Toolkit.Terrain.TerrainWorld.FireCrossing>? t_fire;

        /// <summary>
        /// The radio of <paramref name="drone"/> at <paramref name="at"/> to a station at <paramref name="station"/> (null: none, or off), with its type's
        /// <paramref name="rangeM"/>: the range rule (<see cref="RemoteLinks.Quality"/>), less <see cref="WallLoss"/> per wall panel on the straight line, × <see cref="TerrainShare"/>
        /// behind the ground; jammed inside an enemy bubble; an AI drone on a FIBRE (<see cref="DroneJamming.IsFibre"/>; a device-flown drone is always radio) has range only — no jamming, no walls, no ground. Its own faults
        /// come from its <paramref name="airframe"/> (the brain turns its malfunctions into it — the muscle never reads a malfunction, marksmanship §26).
        /// </summary>
        public static RadioLink Of(EntityRepository w, Entity drone, Vector3 at, Vector3? station, float rangeM, in AirframeCondition airframe, Fdp.Toolkit.World.IWorldQuery? world)
            => Of(w, drone, at, station, rangeM, in airframe, world, Fdp.Toolkit.Tkb.Domain.DroneLinkSource.Hq);

        /// <summary>
        /// ⭐ <c>CE-13083</c> (Drone_War §14.3 DW-24) — the same, by the control model's LINK SOURCE: <c>Hq</c> — the station as above; <c>Relay</c> — the station or the best
        /// relay of its side, whichever gives the better signal, the walls and the ground then counted to THAT end; <c>Satellite</c> — full everywhere, no walls, no ground, cut
        /// only by a satcom jammer. Every source still needs a standing controller (<paramref name="station"/> null ⇒ lost): a satellite link ends at somebody.
        /// </summary>
        public static RadioLink Of(EntityRepository w, Entity drone, Vector3 at, Vector3? station, float rangeM, in AirframeCondition airframe, Fdp.Toolkit.World.IWorldQuery? world,
                                   Fdp.Toolkit.Tkb.Domain.DroneLinkSource source)
        {
            var r = new RadioLink { GpsSats = airframe.GpsLost != 0 ? (byte)0 : RemoteLinks.GpsSatsHealthy };
            if (station is not { } st) { r.Lost = 1; return r; }
            var s = st + new Vector3(0f, 0f, AntennaM);   // the operator's antenna, not his boots: the ground under him never "blocks" his own radio
            float q = RemoteLinks.Quality(Vector3.Distance(at, s), rangeM);
            // ⭐ a drone a DEVICE flies (the trainee's) is ALWAYS radio — the fibre share is the AI drones' (SD-S2c D-106: "a radio link, not the AI's optical fibre", red-proved)
            bool fibre = Fdp.Toolkit.Behavior.Devices.ControlledBy.Of(w, drone).IsNull && DroneJamming.IsFibre(w, drone);
            if (!fibre && source == Fdp.Toolkit.Tkb.Domain.DroneLinkSource.Satellite)
            {
                q = 1f;   // the sky is everywhere: no range, no walls, no ground
                r.Jammed = DroneJamming.InBubble(w, drone, at, satellite: true) ? (byte)1 : (byte)0;
            }
            else if (!fibre)
            {
                if (source == Fdp.Toolkit.Tkb.Domain.DroneLinkSource.Relay && DroneJamming.BestRelay(w, drone, at, out var mast, out float rq) && rq > q) { q = rq; s = mast; }
                r.Jammed = DroneJamming.InBubble(w, drone, at, satellite: false) ? (byte)1 : (byte)0;
                if (world is Fdp.Toolkit.Terrain.TerrainWorldQuery tq && q > 0f)
                {
                    var fire = t_fire ??= new List<Fdp.Toolkit.Terrain.TerrainWorld.FireCrossing>(16);
                    tq.World.QueryFire(at, s, fire, tq.Doors);
                    int walls = 0;
                    for (int i = 0; i < fire.Count; i++) if (fire[i].Kind == "panel") walls++;
                    r.Walls = (byte)Math.Min(255, walls);
                    q -= WallLoss * walls;
                }
                if (world != null && q > 0f && world.GroundEntry(at, s, out _)) { r.TerrainBlocked = 1; q *= TerrainShare; }
            }
            r.Quality = Math.Clamp(q, 0f, 1f);
            r.Lost = r.Quality <= 0f || r.Jammed != 0 || airframe.RadioFault != 0 ? (byte)1 : (byte)0;
            return r;
        }

        /// <summary>The drone's radio, or a lost one when it has none yet.</summary>
        public static RadioLink Read(EntityRepository w, Entity drone)
            => !drone.IsNull && w.IsAlive(drone) && w.IsComponentTypeRegistered<RadioLink>() && w.HasComponent<RadioLink>(drone)
                ? w.GetComponentRO<RadioLink>(drone) : new RadioLink { Lost = 1 };

        /// <summary>Writes the drone's radio on change (added WITH its value — the parallel rule).</summary>
        public static void Write(EntityRepository w, Entity drone, in RadioLink next)
        {
            if (!w.IsComponentTypeRegistered<RadioLink>()) return;
            if (w.HasComponent<RadioLink>(drone))
            {
                ref readonly var now = ref w.GetComponentRO<RadioLink>(drone);
                if (now.Quality == next.Quality && now.Jammed == next.Jammed && now.Lost == next.Lost && now.GpsSats == next.GpsSats
                    && now.Walls == next.Walls && now.TerrainBlocked == next.TerrainBlocked) return;
                w.SetComponent(drone, next);
            }
            else w.AddComponent(drone, next);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13077</c> (Drone_War §13.9b) — each drone's RADIO, on the motion node: every drone with a battery (the unmanned-air rule, <see cref="DroneBatteries"/>) whose
    /// position this node OWNS gets its <see cref="RadioLink"/> from the ONE station rule (<see cref="DroneHqs.StationOf"/> — the device flying it, else its HQ) and
    /// <see cref="RadioLinks.Of"/>. ⭐ Replaces the brain's <c>DroneLinkSystem</c> and the pilot's own link sum. An HQ named but not yet on this node writes nothing
    /// (unknown, not gone). Serial (it reads the station's pose, another entity). ⛔⛔ Hot path (R-2084): the query is built once, a steady frame allocates nothing.
    /// Registered by the motion node's pack after the air motion (the pose of THIS frame).
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]   // ⭐ (behaviors, cross-lane) — the kernel refuses a system with no tick mode (CE-3293): without it every editor scenario crashed at the first step
    public sealed class RadioLinkSystem : IEcsModuleSystem
    {
        private EntityQuery? _drones;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<RadioLink>() || !repo.IsComponentTypeRegistered<DroneBattery>()) return;
            DroneJamming.PrepareFrame(repo);
            var world = Fdp.Toolkit.World.WorldQuery.Of(repo);
            _drones ??= repo.Query().With<DroneBattery>().With<SimTransform>().WithOwned<SimTransform>().Build();
            foreach (var e in _drones) Update(repo, e, world);
        }

        /// <summary>One drone's radio (public for the rails).</summary>
        public static void Update(EntityRepository repo, Entity drone, Fdp.Toolkit.World.IWorldQuery? world)
        {
            if (DroneHqs.HqUnresolved(repo, drone)) return;
            var (_, at) = DroneHqs.StationOf(repo, drone);
            var airframe = repo.IsComponentTypeRegistered<AirframeCondition>() && repo.HasComponent<AirframeCondition>(drone)
                ? repo.GetComponentRO<AirframeCondition>(drone) : AirframeCondition.Healthy;
            var control = DroneControls.Of(repo, drone);   // ⭐ CE-13083 — the link source and range are the control model's
            float range = control.LinkRangeM > 0f ? control.LinkRangeM : RemoteLinks.RangeOf(repo, drone);
            var r = RadioLinks.Of(repo, drone, repo.GetComponentRO<SimTransform>(drone).Position, at, range, in airframe, world, control.LinkSource);
            RadioLinks.Write(repo, drone, in r);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13083</c> (Drone_War §14.2 / DW-23) — THE control model of a drone: its HQ type's <see cref="Fdp.Toolkit.Tkb.Domain.DroneControlDto"/> (the controller decides the
    /// link), else its own type's, else <see cref="Fdp.Toolkit.Tkb.Domain.DroneControlDto.Default"/> (piloted from its HQ). The radio model, the strike play's seats and its
    /// link-loss policy, and the dive's recognition all read THIS — the three modes differ only in its values. No allocation (the TKB's own record is returned).
    /// </summary>
    public static class DroneControls
    {
        public static Fdp.Toolkit.Tkb.Domain.DroneControlDto Of(EntityRepository w, Entity drone)
        {
            var hq = DroneHqs.HqOf(w, drone);
            return OfType(w, hq) ?? OfType(w, drone) ?? Fdp.Toolkit.Tkb.Domain.DroneControlDto.Default;
        }

        /// <summary>The control model <paramref name="e"/>'s own TKB type carries, or null.</summary>
        public static Fdp.Toolkit.Tkb.Domain.DroneControlDto? OfType(EntityRepository w, Entity e)
        {
            if (e.IsNull || !w.IsAlive(e) || !w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()
                || !w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e) || !w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return null;
            var db = w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            return db != null && db.TryGetByType((long)w.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType, out var t)
                ? t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneControlDto>() : null;
        }
    }
}

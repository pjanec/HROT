using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>⭐ <c>CE-13083</c> (Drone_War §14.2 / DW-23) — how a drone is controlled.</summary>
    public enum DroneControlMode : byte
    {
        /// <summary>A pilot flies each drone (an FPV team today): one seat per drone in the air, the pilot recognises the target.</summary>
        Piloted = 0,
        /// <summary>One controller supervises many drones; each guides itself onto the target it was given.</summary>
        Supervised = 1,
        /// <summary>No link needed after launch: the drones find, recognise and strike on their own.</summary>
        Autonomous = 2,
    }

    /// <summary>⭐ <c>CE-13083</c> (DW-24) — where a drone's radio ends.</summary>
    public enum DroneLinkSource : byte
    {
        /// <summary>Its HQ (the post, the launcher): the range rule from the HQ's position.</summary>
        Hq = 0,
        /// <summary>Its HQ or the best RELAY of its side (a vehicle or a drone carrying <see cref="RadioRelayDto"/>) — whichever gives the better signal.</summary>
        Relay = 1,
        /// <summary>A satellite: everywhere, no walls, no ground, a latency; jammed only by a SATCOM jammer (<see cref="JammerDto.Satcom"/>).</summary>
        Satellite = 2,
    }

    /// <summary>⭐ <c>CE-13083</c> (DW-25) — what a drone does when its link is lost.</summary>
    public enum DroneLinkLossPolicy : byte
    {
        /// <summary>The failsafe: hover, then land / return (a piloted drone).</summary>
        Failsafe = 0,
        /// <summary>Its last task for <see cref="DroneControlDto.LastTask"/>, then home (a supervised swarm).</summary>
        LastTaskThenHome = 1,
        /// <summary>The mission goes on (an autonomous swarm).</summary>
        Continue = 2,
    }

    /// <summary>⭐ <c>CE-13083</c> — who recognises a target.</summary>
    public enum DroneRecognition : byte
    {
        /// <summary>The pilot, through the camera.</summary>
        Pilot = 0,
        /// <summary>The drone itself — with <see cref="DroneControlDto.ConfusionChance"/> of taking a decoy for the real thing.</summary>
        Onboard = 1,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13083</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.2 / §14.3 DW-23…DW-25; 🔒 user `2026-12-20`: <i>"I would like our solution architecturally
    /// support both modes … Likely sharing the code that can be shared"</i>) — THE CONTROL MODEL, data on the HQ type and the drone type: the three modes differ ONLY here, the
    /// play, the radio and the dive read it (⛔ no second behaviour per mode). The HQ's wins over the drone's (the controller decides the link); a type with none is Piloted.
    /// ⚠ The Supervised / Autonomous values are DESIGN values — a future capability, not sourced (the handoff).
    /// </summary>
    [TkbDescriptor("Gen.DroneControl")]
    public record DroneControlDto
    {
        public DroneControlMode Mode { get; init; } = DroneControlMode.Piloted;
        /// <summary>How many drones fly at once (pilot seats); 0 = no limit.</summary>
        public int Seats { get; init; } = 3;
        public DroneLinkSource LinkSource { get; init; } = DroneLinkSource.Hq;
        /// <summary>The link's range (m) from its station; 0 = the drone type's own (<see cref="RemoteLinkDto.RangeM"/>).</summary>
        public float LinkRangeM { get; init; }
        /// <summary>The controller's reaction (s) — a pilot's 0.4 s (R-4420), a supervisor's longer.</summary>
        public SimDuration ReactionDelay { get; init; } = 0.4f;
        /// <summary>The time (s) from the decision to the drone committing (a pilot's 0.7 s, R-4420).</summary>
        public SimDuration CommitDelay { get; init; } = 0.7f;
        /// <summary>The link's latency (s) — a satellite's ~0.6 s; ⚠ design value.</summary>
        public SimDuration Latency { get; init; }
        public DroneLinkLossPolicy OnLinkLost { get; init; } = DroneLinkLossPolicy.Failsafe;
        /// <summary>With <see cref="DroneLinkLossPolicy.LastTaskThenHome"/>: how long (s) it keeps its last task.</summary>
        public SimDuration LastTask { get; init; } = 30f;
        public DroneRecognition Recognition { get; init; } = DroneRecognition.Pilot;
        /// <summary>With <see cref="DroneRecognition.Onboard"/>: the chance (0…1) it takes a decoy for the target; ⚠ design value.</summary>
        public float ConfusionChance { get; init; }

        /// <summary>The model a type with none uses: piloted from its HQ.</summary>
        public static readonly DroneControlDto Default = new();
    }

    /// <summary>⭐ <c>CE-13083</c> (DW-24) — a type that RELAYS drone links (a vehicle with a mast, a relay drone): a drone of its side within <see cref="RangeM"/> links through it.</summary>
    [TkbDescriptor("Electronic.RadioRelay")]
    public record RadioRelayDto
    {
        public float RangeM { get; init; } = 5000f;
    }
}

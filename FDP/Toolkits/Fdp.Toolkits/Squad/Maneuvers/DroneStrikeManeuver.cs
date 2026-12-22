using Fdp.Toolkit.Squad.Primitives;

namespace Fdp.Toolkit.Squad.Maneuvers
{
    /// <summary>
    /// ⭐ <c>CE-13085</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.6, DW-20) — a strike GROUP of drones strikes one target: assemble on
    /// their bearings, stop it, assess, finish it (or converge all at once). One shell phase: the play keeps its own stage (Assemble · Stop ·
    /// Converge · Assess · Finish) and re-issues its orders when it changes, as <see cref="SquadEmbarkManeuver"/>'s play ends on its own outcome.
    /// </summary>
    public static class DroneStrikeManeuver
    {
        public const ushort ManeuverKind = 20;
        /// <summary>⭐ <c>CE-13089</c> — the autonomous swarm defending an area (<c>SwarmDefendArea</c>): the same one-phase shell, its own kind.</summary>
        public const ushort SwarmManeuverKind = 21;

        public const ushort PhaseIn = 0;
        public const ushort PhaseAborted = 1;

        public const byte ElementAll = 0;
        /// <summary>A drone waiting at its standoff point · one sent to STOP the target · one sent to FINISH it.</summary>
        public const byte RoleWaiting = 1, RoleStopper = 2, RoleFinisher = 3;

        public static PhaseTransitionEntry[] BuildTransitionTable() =>
            new[]
            {
                new PhaseTransitionEntry { FromPhaseId = PhaseIn, EventKind = PhaseEventKind.Abort, ToPhaseId = PhaseAborted },
            };
    }
}

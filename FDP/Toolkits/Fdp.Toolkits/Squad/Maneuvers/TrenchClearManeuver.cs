using Fdp.Toolkit.Squad.Primitives;

namespace Fdp.Toolkit.Squad.Maneuvers
{
    /// <summary>
    /// ⭐ <c>CE-13049</c> / <c>CE-13018</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §4, §4a) — the trench assault's phase table, stage A
    /// (the way IN): FIND the trench (the bays near the threat, an EQS answer — BoundComplete), the GRENADE before entry (thrown and burst — ShotFired),
    /// ENTER (the file jumps in over the edge — DefiladeReached ⇒ InTrench). Stage B (File · HoldAtCorner · Junction) waits for CE-13043.
    /// <para>Elements: 0 = the file.</para>
    /// </summary>
    public static class TrenchClearManeuver
    {
        public const ushort ManeuverKind = 22;

        public const ushort PhaseFinding = 0;
        public const ushort PhaseGrenade = 1;
        public const ushort PhaseEntering = 2;
        public const ushort PhaseInTrench = 3;
        public const ushort PhaseAborted = 4;

        public const byte ElementFile = 0;

        /// <summary>The file's roles (Trench Fighting §4, research L90): #1 leads and covers ahead, #2 throws, the rest follow.</summary>
        public const byte RoleLead = 1;
        public const byte RoleThrower = 2;
        public const byte RoleFile = 3;

        public static PhaseTransitionEntry[] BuildTransitionTable() =>
            new PhaseTransitionEntry[]
            {
                new() { FromPhaseId = PhaseFinding,  EventKind = PhaseEventKind.BoundComplete,   ToPhaseId = PhaseGrenade  },
                new() { FromPhaseId = PhaseFinding,  EventKind = PhaseEventKind.Abort,           ToPhaseId = PhaseAborted  },
                new() { FromPhaseId = PhaseGrenade,  EventKind = PhaseEventKind.ShotFired,       ToPhaseId = PhaseEntering },
                new() { FromPhaseId = PhaseGrenade,  EventKind = PhaseEventKind.Abort,           ToPhaseId = PhaseAborted  },
                new() { FromPhaseId = PhaseEntering, EventKind = PhaseEventKind.DefiladeReached, ToPhaseId = PhaseInTrench },
                new() { FromPhaseId = PhaseEntering, EventKind = PhaseEventKind.Abort,           ToPhaseId = PhaseAborted  },
                new() { FromPhaseId = PhaseInTrench, EventKind = PhaseEventKind.Abort,           ToPhaseId = PhaseAborted  },
            };
    }
}

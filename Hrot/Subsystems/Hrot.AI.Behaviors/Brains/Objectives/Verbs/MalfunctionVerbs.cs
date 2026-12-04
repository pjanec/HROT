using System;
using System.Text.Json.Nodes;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules.Actions;

namespace Hrot.AI.Behaviors.Brains.Objectives.Verbs
{
    /// <summary>
    /// ⭐ CE-2503 (docs/designs/malfunctions/DESIGN_Malfunctions.md §3, §4) — <c>Malfunction</c>'s params: the target, the kind (its NAME — <c>device.power-loss</c>, <c>drone.gps-loss</c>), and
    /// optional numbers the target's type narrows (≤ 0 / &lt; 0 = the type's own): severity, duration (0 = until something ends it), the expected outcome, the time standard.
    /// </summary>
    public struct MalfunctionParams : IActionArgsCheck
    {
        public EntityLink Target;
        public FixedString32 Kind;
        public float Severity;
        public float Duration;
        public FixedString32 Expected;
        public float Within;
        public MalfunctionParams() { Target = default; Kind = default; Severity = -1f; Duration = -1f; Expected = default; Within = -1f; }

        public readonly string? Check(JsonObject args) => MalfunctionVerbArgs.Check(args, expected: true);
    }

    /// <summary>⭐ CE-2503 — <c>EndMalfunction</c>'s params: the target and the kind whose newest live row ends (Repaired — always honoured).</summary>
    public struct EndMalfunctionParams : IActionArgsCheck
    {
        public EntityLink Target;
        public FixedString32 Kind;
        public EndMalfunctionParams() { Target = default; Kind = default; }

        public readonly string? Check(JsonObject args) => MalfunctionVerbArgs.Check(args, expected: false);
    }

    internal static class MalfunctionVerbArgs
    {
        /// <summary>Authoring check: a kind some code implements, and a known expected outcome.</summary>
        public static string? Check(JsonObject args, bool expected)
        {
            foreach (var (k, v) in args)
            {
                if (v is not JsonValue jv || !jv.TryGetValue<string>(out var s) || s.Length == 0) continue;
                if (string.Equals(k, "kind", StringComparison.OrdinalIgnoreCase) && !MalfunctionKinds.TryGet(MalfunctionKinds.HashOf(s), out _))
                    return $"kind '{s}' is not a malfunction any code implements";
                if (expected && string.Equals(k, "expected", StringComparison.OrdinalIgnoreCase)
                    && !(Enum.TryParse<MalfunctionExit>(s, ignoreCase: true, out var e) && e is MalfunctionExit.Cleared or MalfunctionExit.Isolated or MalfunctionExit.Healed))
                    return $"expected '{s}' is not one of Cleared, Isolated, Healed";
            }
            return null;
        }
    }

    public static partial class ScenarioVerbs
    {
        // ═══════════════════════════════════════ Malfunction / EndMalfunction (CE-2503, MF-1a) ═══════════════════════════════════════

        /// <summary>
        /// ⭐ CE-2503 (📄 DESIGN_Malfunctions.md §3, DR-1 of the drone design) — asks the target for a malfunction through the ONE request path (<see cref="MalfunctionCommands"/>,
        /// Source Trigger) in the serial follow-up (<c>RuleAfterPhase</c>). The TARGET decides at its next tick (accept by its type's <c>Gen.Malfunctions</c>, or refuse — the verdict in the
        /// outcome log). Instant: Success once asked. Failure: the target does not resolve, or the kind is empty.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Malfunction(ref MalfunctionParams p, ref VerbNoState s, Entity self, EntityRepository world)
        {
            var target = p.Target.Ref.Resolve(world);
            if (target.IsNull || !world.IsAlive(target)) return Fail(world, self, "target not found");
            string kind = p.Kind.ToString();
            if (kind.Length == 0) return Fail(world, self, "no malfunction kind");
            float severity = p.Severity, duration = p.Duration, within = p.Within;
            var expected = Enum.TryParse<MalfunctionExit>(p.Expected.ToString(), ignoreCase: true, out var e) ? e : MalfunctionExit.None;
            RuleAfterPhase.Run(world, self, w => MalfunctionCommands.Start(w, target, kind, severity, duration, expected, within, MalfunctionSource.Trigger));
            return NodeStatus.Success;
        }

        /// <summary>⭐ CE-2503 — ends the newest live malfunction of <c>kind</c> on the target (Repaired — always honoured), through the same path. Instant.</summary>
        [SharedAiAction]
        public static NodeStatus EndMalfunction(ref EndMalfunctionParams p, ref VerbNoState s, Entity self, EntityRepository world)
        {
            var target = p.Target.Ref.Resolve(world);
            if (target.IsNull || !world.IsAlive(target)) return Fail(world, self, "target not found");
            string kind = p.Kind.ToString();
            if (kind.Length == 0) return Fail(world, self, "no malfunction kind");
            RuleAfterPhase.Run(world, self, w => MalfunctionCommands.End(w, target, 0, kind, MalfunctionSource.Trigger));
            return NodeStatus.Success;
        }
    }
}

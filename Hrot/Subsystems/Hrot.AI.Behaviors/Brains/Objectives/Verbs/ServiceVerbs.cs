using System;
using System.Numerics;
using System.Text.Json.Nodes;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules.Actions;
using Fdp.Toolkit.Squad.Command;

namespace Hrot.AI.Behaviors.Brains.Objectives.Verbs
{
    /// <summary>
    /// ⭐ <c>CE-13314</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.3, IR-7) — <c>RaiseRequest</c>'s params: the HQ, the request (a
    /// <see cref="RequestKind"/> NAME — <c>Casevac</c>, <c>FireService</c>, <c>Police</c>), the place (a marker; none ⇒ where the trigger stands, else the origin),
    /// how many, and the casualty counts.
    /// </summary>
    public struct RaiseRequestParams : IActionArgsCheck
    {
        public EntityLink To;
        public FixedString32 Kind;
        public EntityLink At;
        public int Count;
        public byte Wia, Kia;

        public readonly string? Check(JsonObject args)
        {
            JsonNode? kind = null, count = null;
            foreach (var (k, v) in args)
            {
                if (string.Equals(k, "kind", StringComparison.OrdinalIgnoreCase)) kind = v;
                else if (string.Equals(k, "count", StringComparison.OrdinalIgnoreCase)) count = v;
            }
            string name = kind is JsonValue kv && kv.TryGetValue<string>(out var s) ? s : "";
            if (!RaiseRequestKinds.TryParse(name, out _)) return $"kind '{name}' is not a request (one of {RaiseRequestKinds.Names})";
            if (count is JsonValue cv && cv.TryGetValue<double>(out var n) && n < 0) return "count is below 0";
            return null;
        }
    }

    /// <summary>⭐ <c>CE-13314</c> (§21.3) — <c>Detonate</c>'s params: the CHARGE to set off — by no one (a timer, a remote: <see cref="Fdp.Toolkit.Combat.Charges.Ask"/>'s "no one").</summary>
    public struct DetonateParams : IActionArgsCheck
    {
        public EntityLink Charge;
        public readonly string? Check(JsonObject args) => null;
    }

    internal static class RaiseRequestKinds
    {
        public static string Names => string.Join(", ", Enum.GetNames<RequestKind>(), 1, Enum.GetNames<RequestKind>().Length - 1);

        /// <summary>A kind by its NAME (case-insensitive), never <see cref="RequestKind.NoRequest"/> and never a number.</summary>
        public static bool TryParse(string name, out RequestKind kind)
        {
            foreach (var k in Enum.GetValues<RequestKind>())
                if (k != RequestKind.NoRequest && string.Equals(k.ToString(), name, StringComparison.OrdinalIgnoreCase)) { kind = k; return true; }
            kind = RequestKind.NoRequest;
            return false;
        }
    }

    public static partial class ScenarioVerbs
    {
        // ═══════════════════════════════════════ RaiseRequest (CE-13314, §21.3) ═══════════════════════════════════════

        /// <summary>
        /// ⭐ <c>CE-13314</c> — a call to an HQ: a <see cref="ReportKind.Request"/> report AS IF this trigger sent it, through the ONE report path
        /// (<see cref="ReportInjection.InjectTo"/>), so it lands in the HQ's <c>CommandPicture.Requests</c> and crosses the wire as a unit's own request does.
        /// Instant: Success once sent. Failure: the HQ does not resolve, the kind is unknown, or this node carries no reports.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus RaiseRequest(ref RaiseRequestParams p, ref VerbNoState s, Entity self, EntityRepository world)
        {
            var to = p.To.Ref.Resolve(world);
            if (to.IsNull || !world.IsAlive(to)) return Fail(world, self, "the addressee was not found");
            if (!RaiseRequestKinds.TryParse(p.Kind.ToString(), out var kind)) return Fail(world, self, $"'{p.Kind}' is not a request");
            if (!world.Bus.IsRegisteredManaged<SquadReportNotification>()) return Fail(world, self, "this node carries no reports");

            var at = p.At.Ref.Resolve(world);
            if (at.IsNull || !world.IsAlive(at) || !world.HasComponent<SimTransform>(at)) at = self;
            Vector3 point = world.HasComponent<SimTransform>(at) ? (Vector3)world.GetComponentRO<SimTransform>(at).Position : Vector3.Zero;
            var report = new CommandReport
            {
                Kind = ReportKind.Request, Subtype = (byte)kind, At = point,
                Count = (byte)Math.Clamp(p.Count, 0, byte.MaxValue), Wia = p.Wia, Kia = p.Kia,
            };
            RuleAfterPhase.Run(world, self, w =>
            {
                if (ReportInjection.InjectTo(w, self, to, report) is { } why) ActionFailure.Set(w, self, why);
            });
            return NodeStatus.Success;
        }

        /// <summary>
        /// ⭐ <c>CE-13314</c> (§21.3) — sets a placed charge off by no one (a timer or a remote — a parked car bomb: no trigger man fires on civilians,
        /// <c>KillZone.Hostile</c>, and <c>DetonateCharge</c> needs a wearer). The ONE charge path: <see cref="Fdp.Toolkit.Combat.Charges.Ask"/>, in the serial
        /// follow-up after the brains' phase (a bus publish). Instant: Success once asked; Failure when the link does not name a charge here.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Detonate(ref DetonateParams p, ref VerbNoState s, Entity self, EntityRepository world)
        {
            var charge = p.Charge.Ref.Resolve(world);
            if (charge.IsNull || !world.IsAlive(charge) || !Fdp.Toolkit.Combat.Charges.IsCharge(world, charge)) return Fail(world, self, "the charge was not found");
            RuleAfterPhase.Run(world, self, w =>
            {
                if (!Fdp.Toolkit.Combat.Charges.Ask(w, charge, Entity.Null)) ActionFailure.Set(w, self, "this node cannot set charges off");
            });
            return NodeStatus.Success;
        }
    }
}

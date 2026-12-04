using System;
using System.Globalization;
using System.Text.Json.Nodes;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;

namespace Hrot.Editor.DebugApi
{
    /// <summary>
    /// ⭐ CE-2504 (📄 docs/designs/malfunctions/DESIGN_Malfunctions.md §3, §8b) — <c>POST /entities/{networkId}/malfunction</c>: the INSTRUCTOR's request to a device or a brain-hosted
    /// entity — start a malfunction of a kind, or end one — through the ONE request path (<see cref="MalfunctionCommands"/>, Source Instructor): applied here when this node owns the
    /// entity, a change-request to its owner otherwise. The entity decides at its next tick; the verdict is read with <c>GET /edits/{requestId}</c> (the <c>/objectives/{id}/control</c> twin).
    /// </summary>
    public sealed partial class DebugApiService
    {
        public (JsonNode? result, string? error) RequestMalfunction(int networkId, JsonNode? body)
        {
            if (!_entityMap.TryGetEntity(networkId, out var entity) || !_world.IsAlive(entity))
                return (null, $"Entity {networkId} not found.");
            if (body is not JsonObject b) return (null, "The body is {op: start | end, kind, severity?, for?, within?, expected?, row?}.");
            string op = Text(b["op"]) ?? "start";
            string? kind = Text(b["kind"]);
            int row = b["row"] is JsonValue rv && rv.TryGetValue<int>(out int r) ? r : 0;
            EditTicket ticket;
            if (string.Equals(op, "start", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(kind)) return (null, "'kind' is required to start a malfunction (e.g. device.power-loss).");
                var expected = MalfunctionExit.None;
                if (Text(b["expected"]) is { Length: > 0 } ex && !(Enum.TryParse(ex, ignoreCase: true, out expected) && expected is MalfunctionExit.Cleared or MalfunctionExit.Isolated or MalfunctionExit.Healed))
                    return (null, $"'expected' is one of Cleared, Isolated, Healed (got '{ex}').");
                ticket = MalfunctionCommands.Start(_world, entity, kind, Num(b["severity"], -1f), Num(b["for"], -1f), expected, Num(b["within"], -1f), MalfunctionSource.Instructor);
            }
            else if (string.Equals(op, "end", StringComparison.OrdinalIgnoreCase))
            {
                if (row <= 0 && string.IsNullOrEmpty(kind)) return (null, "'row' or 'kind' is required to end a malfunction.");
                ticket = MalfunctionCommands.End(_world, entity, (ushort)Math.Clamp(row, 0, ushort.MaxValue), kind, MalfunctionSource.Instructor);
            }
            else return (null, $"'op' is start or end (got '{op}').");

            if (ticket.Route == EntityWriteRoute.Refused)
                return (null, $"Entity {networkId}: nothing was written (this node has no way to ask the owner).");
            return (new JsonObject
            {
                ["networkId"] = networkId, ["op"] = op.ToLowerInvariant(), ["kind"] = kind, ["row"] = row,
                ["requestId"] = ticket.RequestId.ToString(), ["route"] = ticket.Route == EntityWriteRoute.Direct ? "direct" : "requested",
            }, null);

            static string? Text(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
            static float Num(JsonNode? n, float none) => n is JsonValue v && v.TryGetValue<double>(out var d) ? (float)d
                : n is JsonValue s && s.TryGetValue<string>(out var t) && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var p) ? (float)p : none;
        }
    }
}

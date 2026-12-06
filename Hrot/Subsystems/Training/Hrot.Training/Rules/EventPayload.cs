using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>Reads the fields the rules care about out of a progress event's JSON payload (§4.6).</summary>
internal static class EventPayload
{
    public static string? Str(ProgressEventRecord e, string name) =>
        e.Payload is { ValueKind: JsonValueKind.Object } p && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static int? Int(ProgressEventRecord e, string name) =>
        e.Payload is { ValueKind: JsonValueKind.Object } p && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : null;
}

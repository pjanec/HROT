using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hrot.Training;

/// <summary>
/// ⭐⭐ CE-4735 (training stations §16 E-43; user 2026-11-30: <i>"It has to be per concrete device"</i> · <i>"the top priority one that should override everything are
/// the params that are passed in the check-in message"</i>) — the LAYERS of one replica's device params, merged here once: the replica's own (<c>replicas.json</c>
/// <c>params</c>) ← the check-in's params FOR THAT REPLICA (the request's <c>Params</c>, keyed by replica id). The device TYPE's defaults are the behaviour DTO's,
/// under both (a key nobody sets keeps its default). Merged key by key at the top level (a key's value replaces whole, E-43); the deploy server validates the
/// result STRICTLY before the device is made (TST-14).
/// </summary>
public static class DeviceParamsLayers
{
    /// <summary>The check-in's params shape: null, or an object whose every key is a replica of this check-in (or the cabin position, E-56) and whose every value
    /// is an object. A sentence naming the bad key when it is not.</summary>
    public static string? ShapeProblem(JsonElement? checkInParams, IReadOnlyList<string>? replicas, string? position)
    {
        if (checkInParams is not { } p || p.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        if (p.ValueKind != JsonValueKind.Object) return "params must be an object keyed by replica id: {\"<replica>\": {…}}.";
        foreach (var key in p.EnumerateObject())
        {
            bool known = key.Name == position;
            if (!known && replicas is not null) foreach (var id in replicas) if (id == key.Name) { known = true; break; }
            if (!known) return $"params: '{key.Name}' is not a replica of this check-in (params are keyed by replica id).";
            if (key.Value.ValueKind != JsonValueKind.Object) return $"params: '{key.Name}' must be an object of that device's params.";
        }
        return null;
    }

    /// <summary>The merged params of replica <paramref name="replicaId"/>: its own, overridden key by key by the check-in's for it. Null when neither layer sets any.</summary>
    public static JsonElement? ForReplica(JsonElement? replicaParams, JsonElement? checkInParams, string replicaId)
    {
        JsonElement? over = checkInParams is { ValueKind: JsonValueKind.Object } c && c.TryGetProperty(replicaId, out var mine) && mine.ValueKind == JsonValueKind.Object ? mine : null;
        JsonElement? under = replicaParams is { ValueKind: JsonValueKind.Object } u ? u : null;
        if (over is null) return under;
        if (under is null) return over;
        var merged = new JsonObject();
        foreach (var kv in under.Value.EnumerateObject()) merged[kv.Name] = JsonNode.Parse(kv.Value.GetRawText());
        foreach (var kv in over.Value.EnumerateObject()) merged[kv.Name] = JsonNode.Parse(kv.Value.GetRawText());   // ⭐ the check-in wins
        using var doc = JsonDocument.Parse(merged.ToJsonString());
        return doc.RootElement.Clone();
    }
}

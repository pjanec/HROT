using System.Text.Json;
using System.Text.Json.Nodes;
using Fdp.Core.Serialization;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ CE-4953 (DESIGN_Add_Entity_Picker §2k, K-5) — the per-placement *with its men* request, in ONE place (the sibling of <see cref="MacroBirth"/> / <see cref="TerrainBirth"/>): the placement JSON
/// carries the marker under <see cref="MembersKey"/>; <see cref="Split"/> takes it out (the attribute compiler never sees it) and <c>ScenarioSpawnAdapter.ArmPlacement</c> sets
/// <c>SpawnEntityCommand.WithMembers</c> from it — the point commit every host passes. The UI's toggle calls <see cref="Mark"/>.
/// ⛔ Not a marker component: it would be created on the entity.
/// </summary>
public static class MembersBirth
{
    /// <summary>The placement JSON's key for the with-its-men request (not a component attribute).</summary>
    public const string MembersKey = "$members";

    /// <summary>The placement JSON with the with-its-men request added (a null / empty / unparseable JSON becomes just the marker). Marking twice changes nothing.</summary>
    public static string Mark(string? placementJson)
    {
        if (!string.IsNullOrWhiteSpace(placementJson))
        {
            try
            {
                if (JsonNode.Parse(placementJson) is JsonObject obj)
                {
                    obj[MembersKey] = true;
                    return obj.ToJsonString();
                }
            }
            catch (JsonException) { /* an unparseable JSON is replaced by the bare marker, as the placement would have ignored it */ }
        }
        return JsonSerializer.Serialize(new Dictionary<string, bool> { [MembersKey] = true }, FdpJsonOptionsRegistry.DefaultRelaxed);
    }

    /// <summary>The placement JSON without the marker, and whether it carried one (<c>true</c>). Unparseable JSON passes through untouched.</summary>
    public static (string? Json, bool WithMembers) Split(string? placementJson)
    {
        if (string.IsNullOrWhiteSpace(placementJson) || !placementJson.Contains(MembersKey, StringComparison.Ordinal)) return (placementJson, false);
        try
        {
            if (JsonNode.Parse(placementJson) is not JsonObject obj || !obj.Remove(MembersKey, out var node)) return (placementJson, false);
            bool on = node is JsonValue v && v.TryGetValue<bool>(out var b) && b;
            return (obj.Count == 0 ? null : obj.ToJsonString(), on);
        }
        catch (JsonException) { return (placementJson, false); }
    }
}

using Fdp.Core;

namespace Hrot.Common;

/// <summary>⭐ Player Join S2-d (D-14) — the scenario's gameplay settings, on the World Environment entity. Absent ⇒ the server uses <see cref="DefaultRespawnDelaySeconds"/>. 0 ⇒ a dead Player observes for good.</summary>
[ComponentId(GlobalComponentIds.GameplaySettings)]
[DataPolicy(DataPolicy.Default)]
public struct GameplaySettings
{
    public const float DefaultRespawnDelaySeconds = 10f;

    public SimDuration RespawnDelaySeconds;
}

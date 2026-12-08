using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Common;

/// <summary>⭐ Player Join S2-b (D-11) — marks an AREA entity (TKB "Spawn Area", outline as any area) a role's man may spawn inside, for <see cref="Side"/>, facing <see cref="FacingDeg"/> (compass-free yaw, degrees about Z, 0 = +X).
/// <para>⭐ CE-4728 (training stations §19 TST-1, §7 E-20…E-25) — or a SPAWN POINT (<see cref="Mode"/> = <see cref="SpawnAreaMode.Point"/>): the man stands exactly at the entity's position, facing
/// <see cref="FacingDeg"/>; it needs no outline, it is never picked at random (only when a request names it) and it holds one man at a time. <see cref="Role"/> = the one <c>DeployRole</c> it accepts
/// (none = any); <see cref="Site"/> = the training site it belongs to (none = no site). All three APPENDED: an existing area reads Area / none / none.</para></summary>
[ComponentId(GlobalComponentIds.SpawnArea)]
[DataPolicy(DataPolicy.Default)]
public struct SpawnArea
{
    public ForceId Side;
    [Fdp.Core.HeadingDegrees(Fdp.Core.HeadingSense.Anticlockwise)]   // ⭐ CE-4855 — a math yaw (0 = +X, anticlockwise): a turned paste / macro placement turns it by minus the turn
    public float FacingDeg;
    /// <summary>⭐ CE-4728 — an area (a random free point inside the outline) or a point (exactly here).</summary>
    public SpawnAreaMode Mode;
    /// <summary>⭐ CE-4728 — the <c>DeployRole</c> entity a POINT accepts; none = any role.</summary>
    public EntityRef Role;
    /// <summary>⭐ CE-4728 — the training site a POINT belongs to (stations E-20, E-23: a trainee spawned here is associated with it); none = no site.
    /// <para>⭐ CE-4776 (DESIGN_Training_Data_And_Rules §43) — an <see cref="EntityLink"/>, the AUTHORED reference type (as <c>ControlledEntities</c>' slots): a scenario file writes the site as <c>"@Lane1"</c> (or a GUID) and the
    /// scenario loader fills <c>.Ref</c> with its network id — a plain <see cref="EntityRef"/> could not be authored (a scenario file may not name an entity by network id, S8). Read <c>Site.Ref</c>.</para></summary>
    public EntityLink Site;
}

/// <summary>⭐ CE-4728 — how a <see cref="SpawnArea"/> places a man.</summary>
public enum SpawnAreaMode : byte
{
    /// <summary>A random free point inside the area's outline (Player Join S2-c).</summary>
    Area = 0,
    /// <summary>Exactly the entity's position and facing; one man at a time (stations TST-1).</summary>
    Point = 1,
}

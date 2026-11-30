using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Common;

/// <summary>
/// ⭐⭐ CE-4732 (training stations §19 TST-4 — this design OWNS it) — WHOSE man this is: stamped by the DEPLOY SERVER in the man's creation components (with
/// its final value, never by the station) once the training service confirmed the check-in (TST-8). <see cref="TraineeKey"/> = the trainee's key,
/// <see cref="CheckIn"/> = the check-in id, <see cref="Site"/> = the training site of the spawn point he was sent to (none = no site, E-23), <see cref="RunId"/> =
/// the run (empty until the one id table, CE-4739). ⛔ No attempt id (attempts live with the evaluation instance, data-and-rules §18). Unmanaged, recorded.
/// </summary>
[ComponentId(GlobalComponentIds.TraineeOf)]
[DataPolicy(DataPolicy.NoScenario)]
public struct TraineeOf
{
    public FixedString64 TraineeKey;
    public FixedString32 CheckIn;
    public EntityRef Site;
    public FixedString64 RunId;
}

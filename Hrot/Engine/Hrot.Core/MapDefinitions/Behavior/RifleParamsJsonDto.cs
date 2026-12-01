using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ CE-3511 (training §22 RW-S2, M-4; R-3122) — the WEAPON DEVICE's params (649, the one device for every replica kind, RW-2). <c>sightHeightM</c>: how far the
    /// PHYSICAL replica's sight line sits above its bore (m) — measured on the replica, so it rides the replica row's own params (E-43 layer ②), never the weapon type;
    /// 0 / absent = the bore IS the sight line (R-2's zero, unchanged). The zero solves with it (<c>PointMass.ZeroAngle</c>: 6.5 cm moves a 100 m zero by ~0.65 mrad).
    /// An unknown key is refused by the strict read; the validator refuses a height outside 0…0.3 m.
    /// </summary>
    [ParamsDto]
    public struct RifleParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.DeviceRifle;

        /// <summary>The replica's sight height above its bore (m); 0 = none.</summary>
        public float SightHeightM;

        /// <summary>The largest sight height the validator accepts (m) — an optic on a high mount is ~7 cm; 30 cm is no rifle.</summary>
        public const float MaxSightHeightM = 0.3f;
    }
}

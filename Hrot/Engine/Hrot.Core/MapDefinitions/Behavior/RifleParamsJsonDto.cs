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

        /// <summary>⭐ CE-3512 (RW-8, R-7) — the weapon's fire modes as <c>Fdp.Toolkit.Tkb.Domain.FireModes</c> flags (Safe 1 · Semi 2 · Burst 4 · Auto 8), written by the DEPLOY SERVER
        /// into the device's params at creation from the weapon it carries; 0 = every mode. A lever position the weapon lacks reads SAFE.</summary>
        public int FireModes;

        /// <summary>The largest <see cref="FireModes"/> value (all four flags).</summary>
        public const int MaxFireModes = 15;

        /// <summary>The largest sight height the validator accepts (m) — an optic on a high mount is ~7 cm; 30 cm is no rifle.</summary>
        public const float MaxSightHeightM = 0.3f;
    }
}

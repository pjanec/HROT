namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-4644 (docs/designs/weapons/DESIGN_Weapon_Malfunctions.md WS-1) — the weapon device's malfunction kinds, as hashes (the <see cref="DeviceMalfunctions"/> pattern). The behaviour that
    /// acts on them is the device's own (<c>RifleBehavior</c>); nothing outside the device reads them.
    /// </summary>
    public static class WeaponMalfunctions
    {
        /// <summary>A stoppage: while it stands the device reports no trigger press; the CHARGE press clears it.</summary>
        public static readonly int Stoppage = MalfunctionKinds.HashOf("weapon.stoppage");
    }
}

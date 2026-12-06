using Fdp.Core;

namespace Hrot.UI.Common.Map3D;

/// <summary>What a station's view shows (⭐ B-5, CE-4786; DESIGN_Simulated_Devices §3v-B S8-1): the plain eye, a bound or sight DEVICE, the WEAPON SIGHT of the weapon he aims, the COCKPIT of the aircraft he flies, or (⭐ CE-4751, §3v-C) a VEHICLE SEAT's eyepoint — a cabin's shared view.</summary>
public enum ViewSourceKind : byte { Eye = 0, Device = 1, WeaponSight = 2, Cockpit = 3, VehicleSeat = 4 }

/// <summary>
/// ⭐⭐ B-5 (CE-4786; DESIGN_Simulated_Devices §3v-B, S8-1 / S8-2) — the ONE answer to "what is this view showing", computed once a frame by <c>PossessionStation.Source</c>. <see cref="ScopeKey"/> is the network id the 3-D layer keeps the HUD run of
/// (<c>HudScopes.Keep</c>): a device's own, the weapon platform's (the man's, for a weapon of his own) or the aircraft's; 0 for the eye. The station draws its crosshair / lock box / barrel ring / spread ring only for <see cref="ViewSourceKind.Eye"/> (S8-4).
/// </summary>
public readonly struct ViewSource
{
    public readonly ViewSourceKind Kind;
    /// <summary>The device, the weapon platform or the aircraft (Null for the eye).</summary>
    public readonly Entity Entity;
    /// <summary>The mount of the weapon (<see cref="ViewSourceKind.WeaponSight"/>), else 0.</summary>
    public readonly int Mount;
    public readonly long ScopeKey;

    public ViewSource(ViewSourceKind kind, Entity entity, int mount, long scopeKey) { Kind = kind; Entity = entity; Mount = mount; ScopeKey = scopeKey; }

    public static ViewSource Eye => default;
    public bool IsEye => Kind == ViewSourceKind.Eye;
    public override string ToString() => Kind + (ScopeKey != 0 ? "#" + ScopeKey : "");
}

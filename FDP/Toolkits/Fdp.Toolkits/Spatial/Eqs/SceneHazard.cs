using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>What a secondary device may be carried as — the SOP's standoff differs (SP-4).</summary>
    public enum SecondaryDevice : byte { Unknown = 0, PersonBorne = 1, VehicleBorne = 2 }

    /// <summary>
    /// ⭐⭐ <c>CE-13321</c> (SP-4; 📄 Urban Incident §9) — THE HAZARD RADIUS of a scene, the number the planner puts in <see cref="EqsSensor.KeepOutRadius"/>:
    /// the larger of the charge's injury reach (its warhead's TKB entry) and the police type's standoff against a SECONDARY device. Pure.
    /// </summary>
    public static class SceneHazard
    {
        public static float RadiusM(WarheadDto? charge, SecondaryDevice device, SecondaryStandOffDto standOff)
        {
            float blast = charge?.BlastInjuryRadiusM ?? 0f;
            float sop = device switch
            {
                SecondaryDevice.PersonBorne => standOff.PersonBorneM,
                SecondaryDevice.VehicleBorne => standOff.VehicleBorneM,
                _ => standOff.UnknownM,
            };
            return System.MathF.Max(blast, sop);
        }
    }
}

using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐ CE-10005 — which aircraft fights in the air (one rule: the brain's air combat and the Unit form's pilot-skill row, CE-18067).</summary>
    public static class Fighters
    {
        /// <summary>A fixed-wing that carries an air-to-air mount on its type.</summary>
        public static bool Is(EntityRepository world, Entity self)
        {
            if (Locomotions.Of(world, self) != LocomotionClass.FixedWing) return false;
            for (int i = 0; i < 8; i++)
            {
                var m = CombatTkb.MountOf(world, self, i);
                if (m == null) break;
                if (m.Category == WeaponCategory.AirToAir) return true;
            }
            return false;
        }
    }
}

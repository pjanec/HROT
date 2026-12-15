using System;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐ <c>CE-11116</c> (R-11025; docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md P-2) — the TKB type of a solid-damage entity (one cell's collapsed garages and sheds). Bare, like
    /// <see cref="TreeDamageTkb"/>'s: the collapses travel on <c>SolidDamage</c> / <c>dtSolidDamage</c>. Hidden from the Add Entity palette - only a blast or a player's hull makes one.
    /// </summary>
    public static class SolidDamageTkb
    {
        public const long Type = Fdp.Toolkit.Terrain.SolidDamages.TkbType;   // the toolkit requests it (SolidDamageSystem)
        public const string Name = "Solid damage";

        public static bool Is(long tkbType) => tkbType == Type;

        public static void RegisterAll(ITkbDatabase tkb)
        {
            if (tkb == null) throw new ArgumentNullException(nameof(tkb));
            var t = new TkbTemplate(Name, Type);
            t.AddDescriptor(new TkbMasterDto { CustomName = Name, HideFromPalette = true });
            tkb.Register(t);
        }
    }
}

using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core;
using Hrot.Core.Tkb;
using Hrot.Map.Common;

namespace Hrot.Map.Common.Tests
{
    /// <summary>
    /// ⭐ <c>CE-2595</c> (user `2026-12-17`: "give rifleman 200 the regular soldier body") — the NED catalogue's men on foot carry the regular
    /// soldier's BODY: the same animation definition as the InfantrySoldier 2002 (<see cref="UrbanCombatTkbCatalog.BuildMannequinAnimationDef"/>), so they
    /// can stand, crouch and lie down. 📐 Measured live (front-foxhole-vs-rifle): a Rifleman 200's entity had no <c>StanceIntent</c> / <c>StanceStatus</c> at
    /// all — every drop to prone and crouch his brain asked for was inert, and the scenario read him as upright for ever.
    /// 🔴 Red-proof: drop <c>WithSoldierBody</c> from the rifleman builder ⇒ no animation definition ⇒ red.
    /// </summary>
    public class NedSoldierBodyTkbTests
    {
        private static readonly TkbDatabase Db = HrotEnvironment.CreateTkb();

        [Theory]
        [InlineData(TkbEntityTypes.Infantry_Rifleman)]
        [InlineData(TkbEntityTypes.Infantry_Officer)]
        [InlineData(TkbEntityTypes.Infantry_AutomaticRifleman)]
        [InlineData(TkbEntityTypes.Infantry_Sniper)]
        [InlineData(TkbEntityTypes.Infantry_StingerGunner)]
        public void ANedManOnFoot_HasTheRegularSoldiersBody_WithItsStances(long type)
        {
            var anim = Db.GetByType(type)?.GetDescriptor<CharacterAnimationDefDto>();
            Assert.NotNull(anim);
            var regular = Db.GetByType(TkbEntityTypes.Urban_InfantrySoldier)!.GetDescriptor<CharacterAnimationDefDto>()!;
            Assert.Equal(regular.SupportedStances, anim!.SupportedStances);   // the SAME body as the regular soldier
            Assert.Contains(StanceId.Prone, anim.SupportedStances);
            Assert.Contains(StanceId.Crouched, anim.SupportedStances);
        }
    }
}

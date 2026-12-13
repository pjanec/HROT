using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Tkb;
using Hrot.Map.Definitions.Tkb;

namespace Hrot.Map.Common.Tests
{
    /// <summary>
    /// ⭐ CE-4953 (DESIGN_Add_Entity_Picker §2k, K-2 / K-3 / K-4) — the men of a composite placed with its men: the real squad's roster, names and layout, in the unit's own frame.
    /// ✅ Red-proof: swap the A / B sides in <c>CompositeMembers.Of</c> ⇒ the offsets go red; drop <c>FireTeam</c> from the squad's slots ⇒ the teams go red.
    /// </summary>
    public class CompositeMembersTests
    {
        private static TkbCompositionDef Squad()
        {
            var db = new TkbDatabase();
            NedTkbCatalog.RegisterAll(db);
            Assert.True(db.TryGetByType((TkbTypeId)TkbEntityTypes.Unit_InfantrySquad, out var t));
            var comp = t.GetDescriptor<TkbCompositionDef>();
            Assert.NotNull(comp);
            return comp!;
        }

        [Fact]
        public void TheSquad_IsALeaderAndTwoFireTeamsOfFour_WithTheRolesThePlaysRead()
        {
            var men = CompositeMembers.Of(Squad(), "Squad 1");
            Assert.Equal(9, men.Count);
            Assert.Equal(1, men.Count(m => m.Designation == TacticalDesignation.SquadLeader));
            Assert.Equal((TkbTypeId)TkbEntityTypes.Infantry_Officer, men[0].TkbType);
            Assert.Equal(FireTeam.None, men[0].FireTeam);
            foreach (var team in new[] { FireTeam.A, FireTeam.B })
            {
                var t = men.Where(m => m.FireTeam == team).ToList();
                Assert.Equal(new[] { TacticalDesignation.TeamLeader, TacticalDesignation.AutomaticRifleman, TacticalDesignation.Grenadier, TacticalDesignation.Wingman },
                             t.Select(m => m.Designation).ToArray());
                Assert.Equal(new TkbTypeId[] { (TkbTypeId)TkbEntityTypes.Infantry_Rifleman, (TkbTypeId)TkbEntityTypes.Infantry_AutomaticRifleman,
                                               (TkbTypeId)Hrot.Core.Tkb.UrbanCombatTkbCatalog.TkbGrenadier, (TkbTypeId)TkbEntityTypes.Infantry_Rifleman },
                             t.Select(m => m.TkbType).ToArray());
            }
        }

        [Fact]
        public void TheNames_AreTheUnitsNameThenTheTeamThenTheRole()
        {
            var names = CompositeMembers.Of(Squad(), "Squad 1").Select(m => m.Name).ToArray();
            Assert.Equal(new[]
            {
                "Squad 1 Leader",
                "Squad 1 A Team Leader", "Squad 1 A Automatic Rifleman", "Squad 1 A Grenadier", "Squad 1 A Rifleman",
                "Squad 1 B Team Leader", "Squad 1 B Automatic Rifleman", "Squad 1 B Grenadier", "Squad 1 B Rifleman",
            }, names);
        }

        [Fact]
        public void TheLayout_LeaderTwoAhead_TeamAColumnThreeLeft_TeamBThreeRight_ThreeApart()
        {
            var men = CompositeMembers.Of(Squad(), "S");
            Assert.Equal(new Vector3(2f, 0f, 0f), men[0].Offset);                                   // +X = ahead in the body frame
            var a = men.Where(m => m.FireTeam == FireTeam.A).Select(m => m.Offset).ToArray();
            var b = men.Where(m => m.FireTeam == FireTeam.B).Select(m => m.Offset).ToArray();
            Assert.Equal(new[] { new Vector3(0, 3, 0), new Vector3(-3, 3, 0), new Vector3(-6, 3, 0), new Vector3(-9, 3, 0) }, a);   // +Y = left
            Assert.Equal(new[] { new Vector3(0, -3, 0), new Vector3(-3, -3, 0), new Vector3(-6, -3, 0), new Vector3(-9, -3, 0) }, b);
        }

        [Fact]
        public void ASlotWithCountAndNoTeam_IsNumbered_AndSpreadAcrossTheLeaderRow()
        {
            var comp = new TkbCompositionDef { Subordinates = new[] { new TkbChildSlot { TkbType = (TkbTypeId)TkbEntityTypes.Infantry_Rifleman, Count = 3, Designation = TacticalDesignation.Wingman } } };
            var men = CompositeMembers.Of(comp, "P");
            Assert.Equal(new[] { "P Member 1", "P Member 2", "P Member 3" }, men.Select(m => m.Name).ToArray());
            Assert.Equal(new[] { 3f, 0f, -3f }, men.Select(m => m.Offset.Y).ToArray());
            Assert.All(men, m => Assert.Equal(2f, m.Offset.X));
        }
    }
}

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
                                               (TkbTypeId)TkbEntityTypes.Infantry_Grenadier,   /* ⭐ CE-4987 — the US grenadier (was the urban 2004) */ (TkbTypeId)TkbEntityTypes.Infantry_Rifleman },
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

        private static TkbDatabase Db() { var db = new TkbDatabase(); NedTkbCatalog.RegisterAll(db); return db; }

        private static TkbCompositionDef Of(TkbDatabase db, long type)
        {
            Assert.True(db.TryGetByType(type, out var t));
            return t.GetDescriptor<TkbCompositionDef>()!;
        }

        /// <summary>
        /// ⭐ CE-4980 (walk 6 S-2) — a platoon's members are its 3 SQUADS, named by echelon, carrying their own composition, side by side as far apart as a squad is wide
        /// (6 m) plus the gap; a company's platoons further still. ✅ Red-proof: ignore <c>unitOf</c> ⇒ the squads become "P Member 1…3" with no composition.
        /// </summary>
        [Fact]
        public void APlatoonsMembers_AreItsSquads_NamedByEchelon_SideBySide_ApartByTheirWidthAndTheGap()
        {
            var db = Db();
            var units = CompositeMembers.UnitsIn(db);
            var squads = CompositeMembers.Of(Of(db, TkbEntityTypes.Unit_InfantryPlatoon), "1st Platoon", units);
            Assert.Equal(new[] { "1st Platoon Squad 1", "1st Platoon Squad 2", "1st Platoon Squad 3" }, squads.Select(m => m.Name).ToArray());
            Assert.All(squads, m => Assert.NotNull(m.Composition));
            float apart = 2f * 3f + CompositeMembers.UnitGap;   // a squad reaches 3 m to either side (its fire-team columns)
            Assert.Equal(new[] { apart, 0f, -apart }, squads.Select(m => m.Offset.Y).ToArray());
            Assert.All(squads, m => Assert.Equal(0f, m.Offset.X));

            var platoons = CompositeMembers.Of(Of(db, TkbEntityTypes.Unit_InfantryCompany), "A Company", units);
            float platoonApart = 2f * (apart + 3f) + CompositeMembers.UnitGap;
            Assert.Equal(new[] { platoonApart, 0f, -platoonApart }, platoons.Select(m => m.Offset.Y).ToArray());

            Assert.Equal(27, CompositeMembers.MenIn(Of(db, TkbEntityTypes.Unit_InfantryPlatoon), units));
            Assert.Equal(81, CompositeMembers.MenIn(Of(db, TkbEntityTypes.Unit_InfantryCompany), units));
            Assert.Equal(9,  CompositeMembers.MenIn(Of(db, TkbEntityTypes.Unit_InfantrySquad), units));
        }

        /// <summary>CE-4980 — a composition that names ITSELF stops at <see cref="CompositeMembers.MaxDepth"/> instead of recursing forever.</summary>
        [Fact]
        public void ACompositionThatContainsItself_StopsAtTheDepthLimit()
        {
            TkbCompositionDef? self = null;
            self = new TkbCompositionDef { Echelon = "Loop", Subordinates = new[] { new TkbChildSlot { TkbType = (TkbTypeId)999, Count = 2, Designation = TacticalDesignation.Wingman } } };
            System.Func<TkbTypeId, TkbCompositionDef?> unitOf = _ => self;
            Assert.Equal(2, CompositeMembers.Of(self, "L", unitOf).Count);
            Assert.Equal(0, CompositeMembers.MenIn(self, unitOf));   // no men at all — and it returned
        }
    }
}

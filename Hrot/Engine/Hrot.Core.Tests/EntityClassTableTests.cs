using System;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.Map.Definitions.Tkb;
using Xunit;

namespace Hrot.Map.Common.Tests
{
    /// <summary>
    /// ⭐ CE-2138 (C2, docs/DESIGN_Orders_Params_Entity_Classes.md §2 rule K1, R-279 / R-280 (behaviors)) — the ONE hard-coded
    /// class table. Its D2b worry ("names in code rot silently") gets these rails instead of a data file.
    /// </summary>
    public class EntityClassTableTests
    {
        private static TkbDatabase BuiltIn()
        {
            var db = new TkbDatabase();
            NedTkbCatalog.RegisterAll(db);
            UrbanCombatTkbCatalog.RegisterAll(db);
            return db;
        }

        /// <summary>No two classes of equal specificity overlap, so "the most specific class" is never a tie.</summary>
        /// <summary>⭐ CE-2394 — a type's chain is built once and kept: the same order as before (general → specific), the same instance on
        /// the next call, and no allocation after the first (the map asks it per entity per frame). ✅ Red-proof: build it on every call ⇒
        /// the allocation and the identity assertions go red.</summary>
        [Fact]
        public void CE2394_AChainIsBuiltOnce_InOrder_AndAsksAllocateNothing()
        {
            var t = new EntityClassTable(new[]
            {
                new EntityClass("Specific", "Specific", DisTypeMask.Parse("1.1.*.1.*.*.*")),
                new EntityClass("General", "General", DisTypeMask.Parse("1.*.*.*.*.*.*")),
                new EntityClass("Middle", "Middle", DisTypeMask.Parse("1.1.*.*.*.*.*")),
            });
            var dis = new DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = 1, Subcategory = 2, Specific = 3 };
            var first = t.Chain(dis);
            Assert.Equal(new[] { "General", "Middle", "Specific" }, new[] { first[0].Name, first[1].Name, first[2].Name });
            Assert.Same(first, t.Chain(dis));
            Assert.True(t.ChainContains(dis, "Middle"));
            Assert.False(t.ChainContains(dis, "Nope"));
            long before = GC.GetAllocatedBytesForCurrentThread();
            bool any = false;
            for (int i = 0; i < 1000; i++) { any |= t.ChainContains(dis, "Specific"); var c = t.Chain(dis); any |= c.Count == 3; }
            Assert.True(any);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Fact]
        public void CE2138_TheBuiltInTable_HasNoTies()
        {
            var ties = EntityClassTable.Default.Ties().Select(t => $"{t.A.Name} {t.A.Mask} / {t.B.Name} {t.B.Mask}").ToList();
            Assert.True(ties.Count == 0, string.Join(", ", ties));
        }

        /// <summary>⭐ <c>CE-3229</c> (Civilians §7.8 A-1) — the toolkit's armed rule tests the <c>Civilian</c> class with its own constant
        /// (the toolkit cannot reference this table); the two must name the same DIS types. Probed on the class's corners and on its
        /// neighbours (SecurityForce 3.1.*.3, a soldier 3.1.*.1, a land platform 1.1.*.2).</summary>
        [Fact]
        public void CE3229_TheArmedRulesCivilianClass_IsTheTablesCivilianClass()
        {
            var civilian = EntityClassTable.Default.Find("Civilian");
            Assert.NotNull(civilian);
            foreach (var dis in new[] { "3.1.0.130.0.0.0", "3.1.225.120.1.1.0", "3.1.0.139.0.0.0", "3.1.0.140.0.0.0", "3.1.0.50.0.0.0", "3.1.0.11.0.0.0", "1.1.0.130.0.0.0", "3.2.0.130.0.0.0" })   // ⭐ R-1067 — the SISO civilian range 120-139, its edges and neighbours
            {
                Assert.True(DISEntityType.TryParse(dis, out var t), dis);
                Assert.Equal(civilian!.Mask.Matches(t), Fdp.Toolkit.Combat.Armament.IsCivilianClass(t));
            }
        }

        /// <summary>A duplicate name or an identical mask refuses to build (the default table built, so it has neither).</summary>
        [Fact]
        public void CE2138_ADuplicateNameOrMask_IsRefused()
        {
            var tank = new EntityClass("Tank", "Tank", DisTypeMask.Parse("1.1.*.1"));
            var ex = Assert.Throws<ArgumentException>(() => new EntityClassTable(new[] { tank, tank with { Mask = DisTypeMask.Parse("1.1.*.2") } }));
            Assert.Contains("Tank", ex.Message);
            ex = Assert.Throws<ArgumentException>(() => new EntityClassTable(new[] { tank, tank with { Name = "Mbt" } }));
            Assert.Contains("1.1.*.1", ex.Message);
            Assert.NotEmpty(EntityClassTable.Default.Classes);
        }

        /// <summary>Every built-in type with a DIS type has a class, and its picker path names every level it pins.</summary>
        [Fact]
        public void CE2138_EveryBuiltInType_ResolvesToANamedClassPath()
        {
            var unnamed = new System.Collections.Generic.List<string>();
            foreach (var t in BuiltIn().GetAll().Where(t => t.DisType.Value != 0))
            {
                if (EntityClassTable.Default.MostSpecific(t.DisType) is null) unnamed.Add($"{t.Name}: no class");
                foreach (var level in DisNameTable.Default.Path(t.DisType))
                    if (level.StartsWith("Kind ") || level.StartsWith("Domain ") || level.StartsWith("Country ") || level.StartsWith("Category "))
                        unnamed.Add($"{t.Name}: {level}");
            }
            Assert.True(unnamed.Count == 0, string.Join(", ", unnamed));
        }

        /// <summary>⭐ Weapon systems WS-1 (R-2016, DESIGN_Weapon_Systems §5) — a weapon system is Kind 1 · Domain 1 · ⭐ R-1067: Category 42 (a gun) or
        /// 43 (a launcher), SISO's fixed gun / fixed missile launcher (50 is SISO's Unmanned), its kind the subcategory; the air FPV drone's Category 50 stays a Jet.</summary>
        [Fact]
        public void WS1_AWeaponSystem_IsLandCategory50_ItsKindTheSubcategory()
        {
            var hmg = new DISEntityType { Kind = 1, Domain = 1, Country = CountryTable.UnitedStates, Category = DisCodes.LandCategory.FixedGun, Subcategory = DisCodes.WeaponSystem.GunHmg };
            Assert.Equal(new[] { "Platform", "LandPlatform", "WeaponSystem", "FixedGun", "HmgWeaponSystem" },
                         EntityClassTable.Default.Chain(hmg).Select(c => c.Name));
            Assert.Equal("SentryWeaponSystem", EntityClassTable.Default.MostSpecific(hmg with { Subcategory = DisCodes.WeaponSystem.GunSentry })!.Name);
            Assert.Equal("ManpadsWeaponSystem", EntityClassTable.Default.MostSpecific(hmg with { Category = DisCodes.LandCategory.FixedLauncher, Subcategory = DisCodes.WeaponSystem.LauncherManpads })!.Name);
            Assert.Equal("FixedGun", EntityClassTable.Default.MostSpecific(hmg with { Subcategory = 0 })!.Name);
            Assert.NotEqual("WeaponSystem", EntityClassTable.Default.MostSpecific(hmg with { Domain = 2 })!.Name);
        }

        /// <summary>⭐ <c>CE-3220</c> (civilians B-2, CV-1, R-3013; DESIGN_Civilians_And_Crowd_Control §7.2) — every civilian type's most specific
        /// class is <c>Civilian</c>, every security-force type's is <c>SecurityForce</c>, under <c>LandPerson</c> — the class the picker, the
        /// 3-D model and the behaviour lookup share (R-280).</summary>
        [Fact]
        public void CE3220_TheCivilianFamily_AndTheSecurityForces_HaveTheirOwnClasses()
        {
            var db = BuiltIn();
            CivilianTkbCatalog.RegisterAll(db);
            foreach (var (type, cls) in new[]
            {
                (TkbEntityTypes.Civilian_AdultMale, "Civilian"), (TkbEntityTypes.Civilian_AdultFemale, "Civilian"),
                (TkbEntityTypes.Civilian_Child, "Civilian"), (TkbEntityTypes.Civilian_Elderly, "Civilian"),
                (TkbEntityTypes.Security_Shield, "SecurityForce"), (TkbEntityTypes.Security_Baton, "SecurityForce"),
                (TkbEntityTypes.Security_Launcher, "SecurityForce"), (TkbEntityTypes.Security_Patrol, "SecurityForce"),   // ⭐ CE-13351 — the patrol policeman
                (TkbEntityTypes.Security_ArmedResponse, "SecurityForce"),   // ⭐ CE-13391
            })
            {
                var dis = db.GetByType(type)!.DisType;
                // ⭐ R-1067 — the SISO v37 organisation level sits below the class (Civilian › CivilianPeople 130; SecurityForce › LawEnforcement 50)
                Assert.Equal(new[] { "Person", "LandPerson", cls, cls == "Civilian" ? "CivilianPeople" : "LawEnforcement" }, EntityClassTable.Default.Chain(dis).Select(c => c.Name));
            }

            // ⭐ ui finding F-4 (§7.6) — each person type says who it is, so the outfits need not guess from a name or a height
            foreach (var (type, age, sex) in new[]
            {
                (TkbEntityTypes.Civilian_AdultMale, AgeBand.Adult, PersonSex.Male),
                (TkbEntityTypes.Civilian_AdultFemale, AgeBand.Adult, PersonSex.Female),
                (TkbEntityTypes.Civilian_Child, AgeBand.Child, PersonSex.Unspecified),
                (TkbEntityTypes.Civilian_Elderly, AgeBand.Elderly, PersonSex.Unspecified),
                (TkbEntityTypes.Security_Launcher, AgeBand.Adult, PersonSex.Unspecified),
            })
            {
                var person = db.GetByType(type)!.GetDescriptor<PersonDto>();
                Assert.NotNull(person);
                Assert.Equal((age, sex), (person!.Age, person.Sex));
            }
        }

        /// <summary>The chain runs general → specific; a grouping class (a list) sits between its level and its member.</summary>
        [Fact]
        public void CE2138_TheChain_RunsGeneralToSpecific()
        {
            var t72 = BuiltIn().GetByType(TkbEntityTypes.Tank_T72)!.DisType;
            Assert.Equal(new[] { "Platform", "LandPlatform", "Armor", "Tank" },
                         EntityClassTable.Default.Chain(t72).Select(c => c.Name));
            Assert.Equal("Tank", EntityClassTable.Default.MostSpecific(t72)!.Name);

            var uh60 = BuiltIn().GetByType(TkbEntityTypes.Heli_UH60)!.DisType;
            Assert.Equal(new[] { "Platform", "AirPlatform", "Helicopter", "UtilityHelicopter" },
                         EntityClassTable.Default.Chain(uh60).Select(c => c.Name));

            Assert.Null(EntityClassTable.Default.MostSpecific(default));
            Assert.Equal("United States", DisNameTable.Default.CountryName(CountryTable.UnitedStates));
        }

        /// <summary>Only a class pinning exactly one DIS level is a picker folder; a list or range class is not.</summary>
        [Fact]
        public void CE2138_OnlyExactLevelClasses_NameALevel()
        {
            Assert.True(EntityClassTable.Default.Find("Tank")!.NamesALevel);
            Assert.True(EntityClassTable.Default.Find("LandPlatform")!.NamesALevel);
            Assert.True(EntityClassTable.Default.Find("Platform")!.NamesALevel);
            Assert.False(EntityClassTable.Default.Find("Armor")!.NamesALevel);
            Assert.False(EntityClassTable.Default.Find("Helicopter")!.NamesALevel);
        }

        // ── CE-2139 (C3, rule K2, R-278) — units have their own DIS Kind ───────────────────────────────────────────────────

        /// <summary>Each built-in unit is Kind 11, land, its country kept, Category = arm, Subcategory = the echelon its
        /// composition names; its most specific class is its own, and no platform class (tank masks included) matches it.</summary>
        [Theory]
        [InlineData(TkbEntityTypes.Unit_TankPlatoon, UnitArm.Armor, "TankPlatoon", 1)]
        [InlineData(TkbEntityTypes.Unit_TankPlatoon_Auto, UnitArm.Armor, "TankPlatoon", 2)]
        [InlineData(TkbEntityTypes.Unit_InfantrySquad, UnitArm.Infantry, "InfantrySquad", 1)]
        public void CE2139_AUnit_HasItsOwnKind_ArmEchelonAndVariant(long type, UnitArm arm, string cls, int variant)
        {
            var t = BuiltIn().GetByType(type)!;
            var dis = t.DisType;
            Assert.Equal(UnitDis.Kind, dis.Kind);
            Assert.Equal((byte)1, dis.Domain);
            Assert.Equal(CountryTable.UnitedStates, dis.Country);
            Assert.Equal((byte)arm, dis.Category);
            Assert.Equal((byte)UnitDis.EchelonOf(t.GetDescriptor<TkbCompositionDef>()!.Echelon), dis.Subcategory);
            Assert.Equal((byte)variant, dis.Specific);
            Assert.Equal(cls, EntityClassTable.Default.MostSpecific(dis)!.Name);
            Assert.DoesNotContain(EntityClassTable.Default.Chain(dis), c => c.Mask.ExactValue(0) != UnitDis.Kind);
            Assert.False(EntityClassTable.Default.Find("Tank")!.Mask.Matches(dis));
            Assert.Equal(t.DisType.ToString(), t.GetDescriptor<TkbMasterDto>()!.DisType);
        }

        /// <summary>The reverse: a tank's chain holds no unit class.</summary>
        [Fact]
        public void CE2139_ATank_MatchesNoUnitClass()
        {
            var t72 = BuiltIn().GetByType(TkbEntityTypes.Tank_T72)!.DisType;
            Assert.DoesNotContain(EntityClassTable.Default.Chain(t72), c => c.Mask.ExactValue(0) == UnitDis.Kind);
        }

        /// <summary>The builder reads the echelon from the composition (one source) and refuses a non-composite or a misspelt echelon.</summary>
        [Fact]
        public void CE2139_AsLandUnit_ReadsTheEchelon_AndRefusesWhatItCannotType()
        {
            var db = new TkbDatabase();
            var b = new NedTkbBuilder(db);
            b.DefineVehicle(9001, "Coy").AsComposite(9001, c => c.Echelon = "company").AsLandUnit(9001, UnitArm.MechanizedInfantry, CountryTable.Germany);
            var dis = db.GetByType(9001)!.DisType;
            Assert.Equal((byte)UnitEchelon.Company, dis.Subcategory);
            Assert.Equal((byte)UnitArm.MechanizedInfantry, dis.Category);
            Assert.Equal("MechanizedInfantryUnit", EntityClassTable.Default.MostSpecific(dis)!.Name);

            b.DefineVehicle(9002, "Tank");
            Assert.Throws<InvalidOperationException>(() => b.AsLandUnit(9002, UnitArm.Armor, CountryTable.UnitedStates));
            b.DefineVehicle(9003, "Typo").AsComposite(9003, c => c.Echelon = "Platon");
            var ex = Assert.Throws<ArgumentException>(() => b.AsLandUnit(9003, UnitArm.Armor, CountryTable.UnitedStates));
            Assert.Contains("Platon", ex.Message);
        }
    
        /// <summary>⭐ <c>CE-13481</c> (DESIGN_Sea_Animals SA-1) — the dolphin (719) and the shark (720): life forms in the water, sea animals by class, never a person; they move as <c>SeaAnimal</c> with their own brain, neutral.</summary>
        [Theory]
        [InlineData(719, 16)]
        [InlineData(720, 17)]
        public void CE13481_TheSeaAnimals_AreAnimalsInTheWater_WithTheirOwnBrain(long type, int species)
        {
            var tkb = new TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(tkb);
            var t = tkb.GetByType(type)!;
            Assert.Equal((3, 4), (t.DisType.Kind, t.DisType.Domain));
            Assert.Equal("SeaAnimal", EntityClassTable.Default.MostSpecific(t.DisType)!.Name);
            foreach (var man in new[] { "Infantry", "Civilian", "SecurityForce" }) Assert.False(EntityClassTable.Default.ChainContains(t.DisType, man));
            Assert.Equal(LocomotionClass.SeaAnimal, t.GetDescriptor<LocomotionDto>()!.Class);
            Assert.Null(t.GetDescriptor<VehicleParametersDto>());
            Assert.Equal("SeaAnimalHsm", t.GetDescriptor<BehaviorProfileDto>()!.DefaultBehavior);
            Assert.Equal(ForceId.Neutral, t.GetDescriptor<BehaviorProfileDto>()!.Faction);
            Assert.Equal((byte)species, t.GetDescriptor<AnimalTemperamentDto>()!.Species);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4623</c> AB-1 (DESIGN_Animals §4a, AR-19) — every animal type 700…711 is in the built-in TKB with its DIS, its MOST SPECIFIC class is
        /// its species (never a person class), its chain holds <c>LandAnimal</c> or <c>AirAnimal</c> and NEVER <c>Infantry</c> / <c>Civilian</c> /
        /// <c>SecurityForce</c>; it moves as a <c>Quadruped</c> or a <c>Bird</c> (never <c>Pedestrian</c> — AR-1), spawns NEUTRAL (AR-6) and carries its
        /// temperament row; the riding horse has a rider seat that fires WHILE riding and a second firing seat; no class ties. 🔴 Red-proof: drop the
        /// <c>LandAnimal</c> row ⇒ red.
        /// </summary>
        [Fact]
        public void CE4623_EveryAnimalType_IsAnAnimalByClassAndMovement_Neutral_NeverAPerson()
        {
            var tkb = new TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(tkb);
            var table = EntityClassTable.Default;
            string[] species = { "Cattle", "Sheep", "Horse", "Horse", "Horse", "Dog", "Cat", "Bird", "Bird", "Poultry", "Pig", "Goat" };
            for (int i = 0; i < 12; i++)
            {
                long type = 700 + i;
                var t = tkb.GetByType(type);
                Assert.True(t != null, $"type {type}");
                var dis = t!.DisType;
                Assert.Equal(3, dis.Kind);
                Assert.Equal(species[i], table.MostSpecific(dis)!.Name);
                bool air = type is 707 or 708;   // flies
                // ⭐ R-1067 — SISO puts the HEN (709) among the air birds (3.2.*.200.22, chicken); it still walks (its row's Flies, not its DIS)
                Assert.True(table.ChainContains(dis, air || type == 709 ? "AirAnimal" : "LandAnimal"), $"{type} is an animal by class");
                foreach (var man in new[] { "Infantry", "Civilian", "SecurityForce" }) Assert.False(table.ChainContains(dis, man), $"{type} is no {man}");
                var loco = t.GetDescriptor<LocomotionDto>();
                Assert.Equal(air ? LocomotionClass.Bird : LocomotionClass.Quadruped, loco!.Class);
                if (!air) Assert.Equal(CarKinem.Core.VehicleClass.Quadruped, t.GetDescriptor<VehicleParametersDto>()!.VehicleClass);
                Assert.Equal(ForceId.Neutral, t.GetDescriptor<BehaviorProfileDto>()!.Faction);
                Assert.Equal((byte)i, t.GetDescriptor<AnimalTemperamentDto>()!.Species);
            }
            var riding = tkb.GetByType(703)!.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(2, riding.Seats.Count);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, riding.Seats[0].Role);
            Assert.False(riding.Seats[0].FiresStoppedOnly);                     // R-4269: the rider fires WHILE riding
            Assert.True(riding.Seats[0].TraverseMaxDeg > riding.Seats[0].TraverseMinDeg);
            Assert.Single(tkb.GetByType(704)!.GetDescriptor<CarrierDefDto>()!.Seats);   // the war horse: the rider only
            Assert.Empty(table.Ties());
        }
    }
}

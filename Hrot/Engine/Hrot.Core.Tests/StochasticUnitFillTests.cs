using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Aggregate;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Hrot.Core.Tkb;
using Hrot.Map.Definitions.Tkb;

namespace Hrot.Map.Common.Tests
{
    /// <summary>⭐ CE-8016 (agg-behaviors' F-9) — a stochastic unit's slots and holdings from the SAME composite the physical units are built from.</summary>
    [Collection("FdpWorkerPool")]   // ⚠ sets the process-wide KillerVictimTkb.PersonalSoldiers — serial with C8LadderStochasticTests
    public class StochasticUnitFillTests
    {
        private static TkbDatabase Db()
        {
            // ⭐ CE-4953 — the production catalogue (every host runs it): the squad's grenadier (2004) lives in the UrbanCombat set, not in NedTkbCatalog alone
            return HrotEnvironment.CreateTkb();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4987</c> — a squad is ONE body: every man of the roster has the rifleman's health, vision and DIS type (country 225); the grenadier differs
        /// only by his hand grenades on mount 1 (M67 entry 0, smoke entry 1). 📐 Measured (tutorial T4b): the urban grenadier (2004) had health 100, vision
        /// 150 m and DIS 3.1.0.1 against the others' 25 / 500 m / 3.1.225.1. 🔴 Red-proof: the roster's grenadier back on 2004 ⇒ health and vision differ.
        /// </summary>
        [Fact]
        public void CE4987_ASquad_IsOneBody_TheGrenadierOnlyAddsGrenades()
        {
            var db = Db();
            var rifleman = db.GetByType((TkbTypeId)TkbEntityTypes.Infantry_Rifleman)!;
            float health = rifleman.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto>()!.MaxHealth;
            float vision = rifleman.GetDescriptor<Fdp.Toolkit.Tkb.Domain.SensorCapabilitiesDto>()!.VisionRange;
            var men = StochasticUnitFill.Leaves(db, (TkbTypeId)TkbEntityTypes.Unit_InfantrySquad);   // the composite's leaves, the way every host reads it
            Assert.Equal(9, men.Count);
            foreach (var man in men)
            {
                var t = db.GetByType(man.Type);
                Assert.True(t != null, $"{man.Designation}: type {(long)man.Type} not in the catalogue");
                Assert.Equal(health, t!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto>()!.MaxHealth);
                Assert.Equal(vision, t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.SensorCapabilitiesDto>()!.VisionRange);
                Assert.Equal(rifleman.DisType.Country, t.DisType.Country);
            }
            var mounts = db.GetByType((TkbTypeId)TkbEntityTypes.Infantry_Grenadier)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>()!.Mounts;
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.WeaponCategory.Grenade, mounts[1].Category);
            Assert.Equal(new[] { (ulong)TkbEntityTypes.Munition_M67Grenade, (ulong)TkbEntityTypes.Munition_SmokeGrenade }, mounts[1].Loadout.ConvertAll(l => l.AmmoGuid).ToArray());
        }

        [Fact]
        public void APlatoon_Flattens_ToTwentySevenMen_NineLeaders_EachSlotKeyedByItsLeaf_AndChildTypeInvertsIt()
        {
            var db = Db();
            int dropped = StochasticUnitFill.Build(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon, out var slots, out var holdings);
            Assert.Equal(0, dropped);
            Assert.Equal(27, slots.Count);   // ⭐ CE-4953 — a squad is a leader and two fire teams of four: 9 men (was 1 + 9 = 10)
            Assert.Equal(0, holdings.Count);
            int leaders = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots.Slots[i];
                if (s.Role == SlotRole.Leader) leaders++;
                Assert.True(slots.IsUp(i));
                Assert.Equal(i + 1, s.CompositeSlot);   // every leaf is a man here, so leaf index = slot index
                // ⭐ CE-4953 — the squad's roster (DESIGN_Add_Entity_Picker §2k K-2): leader, then per team TL / AR / Grenadier / Rifleman
                long expected = (i % 9) switch
                {
                    0 => TkbEntityTypes.Infantry_Officer,
                    2 or 6 => TkbEntityTypes.Infantry_AutomaticRifleman,
                    3 or 7 => TkbEntityTypes.Infantry_Grenadier,   // ⭐ CE-4987 — the US grenadier (was the urban 2004)
                    _ => TkbEntityTypes.Infantry_Rifleman,
                };
                Assert.Equal((TkbTypeId)expected, StochasticUnitFill.ChildType(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon, s.CompositeSlot));
                Assert.Equal(UnitAmmunition.BasicLoad(db, (TkbTypeId)expected), s.Ammo);
            }
            Assert.Equal(9, leaders);   // each squad's leader and its two team leaders
            Assert.True(slots.Slots[1].Ammo > 0, "a rifleman carries his basic load");
        }

        [Fact]
        public void ATankPlatoon_IsOneHoldingOfFour_TrackedVehicles_NoSlots()
        {
            var db = Db();
            StochasticUnitFill.Build(db, (TkbTypeId)TkbEntityTypes.Unit_TankPlatoon, out var slots, out var holdings);
            Assert.Equal(0, slots.Count);
            Assert.Equal(1, holdings.Count);
            var h = holdings.Items[0];
            Assert.Equal((TkbTypeId)TkbEntityTypes.Tank_M1Abrams, h.Type);
            Assert.Equal(4, h.Count);
            Assert.Equal(4, h.Operational);
            Assert.Equal(HoldingKind.Vehicle, h.Kind);
            Assert.Equal(HoldingMobility.Tracked, h.Mobility);
            Assert.Equal((uint)(4 * UnitAmmunition.BasicLoad(db, (TkbTypeId)TkbEntityTypes.Tank_M1Abrams)), h.Ammo);
        }

        [Fact]
        public void ACompany_IsEightyOneMen_AndItsEchelonIsCompany()
        {
            var db = Db();
            StochasticUnitFill.Build(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryCompany, out var slots, out _);
            Assert.Equal(81, slots.Count);   // ⭐ CE-4953 — 3 × 3 squads of 9
            Assert.Equal(2, StochasticUnitFill.EchelonOf("Company"));
            Assert.Equal(1, StochasticUnitFill.EchelonOf("Platoon"));
            Assert.Equal(0, StochasticUnitFill.EchelonOf("Squad"));
        }

        /// <summary>⭐ CE-18087 (tutorial T73) — a unit placed as one can start short of ammunition: it reads full before it has any slots; a tenth gives every man a tenth of his own load and sets
        /// the platoon's echelon; the fill system then keeps it (and feeds the role → soldier map, without which its ammunition colour is unknown); a physical unit has no such share.
        /// 🔴 Red-proofs: the slot loop of <c>SetAmmunition</c> dropped ⇒ still full; the system's authored arm dropped ⇒ no map.</summary>
        [Fact]
        public void CE18087_AUnitsAmmunitionIsAuthored_AndTheFillLeavesIt()
        {
            var before = KillerVictimTkb.PersonalSoldiers;
            KillerVictimTkb.PersonalSoldiers = null;
            try
            {
                using var w = new EntityRepository();
                w.RegisterComponent<AggregateUnit>(); w.RegisterComponent<UnitSlotTable>(); w.RegisterComponent<UnitHoldings>(); w.RegisterComponent<TkbIdentity>();
                w.SetSingletonManaged<ITkbDatabase>(Db());
                Entity Unit(AggregateResolution r)
                {
                    var e = w.CreateEntity(); w.AddComponent(e, new AggregateUnit { Resolution = r });
                    w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon }); return e;
                }
                var platoon = Unit(AggregateResolution.Stochastic);
                Assert.False(StochasticUnitFill.TryAmmunition(w, Unit(AggregateResolution.Physical), out _));
                Assert.True(StochasticUnitFill.TryAmmunition(w, platoon, out float share)); Assert.Equal(1f, share);
                StochasticUnitFill.Build(Db(), (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon, out var full, out _);

                Assert.True(StochasticUnitFill.SetAmmunition(w, platoon, 0.1f));
                new StochasticUnitFillSystem().Execute(w, 0.1f);

                var slots = w.GetComponentRO<UnitSlotTable>(platoon);
                Assert.Equal(27, slots.Count);
                for (int i = 0; i < slots.Count; i++) Assert.Equal((int)MathF.Round(full.Slots[i].Ammo * 0.1f), (int)slots.Slots[i].Ammo);
                Assert.Equal(1, w.GetComponentRO<AggregateUnit>(platoon).Echelon);
                Assert.NotNull(KillerVictimTkb.PersonalSoldiers);
                Assert.True(UnitAmmunition.TryShare(w, platoon, out share)); Assert.Equal(0.1f, share, 2);
                Assert.True(StochasticUnitFill.SetAmmunition(w, platoon, 1f)); Assert.True(StochasticUnitFill.TryAmmunition(w, platoon, out share)); Assert.Equal(1f, share, 2);

                long bytes = System.GC.GetAllocatedBytesForCurrentThread(); StochasticUnitFill.TryAmmunition(w, platoon, out _);   // the form reads it every frame
                Assert.Equal(0, System.GC.GetAllocatedBytesForCurrentThread() - bytes);
            }
            finally { KillerVictimTkb.PersonalSoldiers = before; }
        }

        [Fact]
        public void TheSystem_FillsAnAuthoredStochasticUnit_Once_SetsItsEchelon_GivesItAContactPool_FeedsThePersonalWeapons_AndLeavesAPhysicalUnitAlone()
        {
            var before = KillerVictimTkb.PersonalSoldiers;
            KillerVictimTkb.PersonalSoldiers = null;
            try
            {
                using var w = new EntityRepository();
                w.RegisterComponent<AggregateUnit>(); w.RegisterComponent<UnitSlotTable>(); w.RegisterComponent<UnitHoldings>(); w.RegisterComponent<TkbIdentity>();
                w.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>();
                w.SetSingletonManaged<ITkbDatabase>(Db());
                var stoch = w.CreateEntity();
                w.AddComponent(stoch, new AggregateUnit { Resolution = AggregateResolution.Stochastic });
                w.AddComponent(stoch, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon });
                var phys = w.CreateEntity();
                w.AddComponent(phys, new AggregateUnit { Resolution = AggregateResolution.Physical });
                w.AddComponent(phys, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon });

                var sys = new StochasticUnitFillSystem();
                sys.Execute(w, 0.1f);

                Assert.Equal(27, w.GetComponentRO<UnitSlotTable>(stoch).Count);
                Assert.Equal(1, w.GetComponentRO<AggregateUnit>(stoch).Echelon);
                Assert.False(w.HasComponent<UnitSlotTable>(phys));
                // ⭐ CE-8021 (F-11) — its own contact pool, so its sensing reports somewhere; a physical unit is left alone
                Assert.True(w.HasComponent<Fdp.Toolkit.Squad.SquadCognitiveState>(stoch));
                Assert.False(w.HasComponent<Fdp.Toolkit.Squad.SquadCognitiveState>(phys));
                Assert.NotNull(KillerVictimTkb.PersonalSoldiers);
                Assert.Equal((TkbTypeId)TkbEntityTypes.Infantry_Rifleman, KillerVictimTkb.PersonalSoldiers![SlotRole.Rifleman]);

                // once: a hit slot stays hit
                w.GetComponentRW<UnitSlotTable>(stoch).Slots[0].Health = (Half)0f;
                sys.Execute(w, 0.1f);
                Assert.Equal(0f, (float)w.GetComponentRO<UnitSlotTable>(stoch).Slots[0].Health);
            }
            finally { KillerVictimTkb.PersonalSoldiers = before; }
        }

        /// <summary>⭐⭐ CE-8307 (R-8382 / R-8385; DESIGN_Split_One_Level.md) — the split's DIRECT children: a platoon (305) gives its 3 SQUADS, each a
        /// unit (302, echelon 0) over leaves 1–9 / 10–18 / 19–27 (the ranges tile the flattened leaves exactly); a squad (302) gives its 9 men,
        /// key == leaf (so a squad's split keys its men as before); a company (306) gives 3 platoons of 27. The share of a platoon's table for squad 2
        /// is its slots 10–18 renumbered 1–9 — the squad's OWN leaves. ✅ Red-proofs: <c>leaf += leaves</c> dropped ⇒ every squad starts at 1 ⇒ red ·
        /// <c>SplitsIntoUnits</c> true for a squad ⇒ red.</summary>
        [Fact]
        public void CE8307_ThePlatoonsComposition_IsItsThreeSquads_OverTheirLeafRanges_ASquadsIsItsMen()
        {
            var db = Db();
            var platoon = StochasticUnitFill.Composition(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon);
            Assert.Equal(3, platoon.Count);
            for (int s = 0; s < 3; s++)
            {
                Assert.Equal(s + 1, platoon[s].Key);
                Assert.Equal((TkbTypeId)TkbEntityTypes.Unit_InfantrySquad, platoon[s].Type);
                Assert.True(platoon[s].IsUnit);
                Assert.Equal(0, platoon[s].Echelon);
                Assert.Equal(1 + 9 * s, platoon[s].FirstSlot);
                Assert.Equal(9, platoon[s].Slots);
            }
            Assert.True(StochasticUnitFill.SplitsIntoUnits(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon));
            Assert.Equal(3, StochasticUnitFill.DirectChildren(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon));

            var squad = StochasticUnitFill.Composition(db, (TkbTypeId)TkbEntityTypes.Unit_InfantrySquad);
            Assert.Equal(9, squad.Count);
            var leaves = StochasticUnitFill.Leaves(db, (TkbTypeId)TkbEntityTypes.Unit_InfantrySquad);
            for (int k = 0; k < 9; k++)
            {
                Assert.False(squad[k].IsUnit);
                Assert.Equal(k + 1, squad[k].Key);
                Assert.Equal(k + 1, squad[k].FirstSlot);   // key == leaf: a squad's men keep their names and keys
                Assert.Equal(leaves[k].Type, squad[k].Type);
                Assert.Equal(leaves[k].Designation, squad[k].Designation);
            }
            Assert.False(StochasticUnitFill.SplitsIntoUnits(db, (TkbTypeId)TkbEntityTypes.Unit_InfantrySquad));

            var company = StochasticUnitFill.Composition(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryCompany);
            Assert.Equal(3, company.Count);
            Assert.Equal(55, company[2].FirstSlot);
            Assert.Equal(27, company[2].Slots);
            Assert.Equal(1, company[2].Echelon);

            StochasticUnitFill.Build(db, (TkbTypeId)TkbEntityTypes.Unit_InfantryPlatoon, out var slots, out _);
            var share = BusResolutionSwitch.ShareOf(in slots, platoon[1]);
            Assert.Equal(9, share.Count);
            for (int j = 0; j < 9; j++)
            {
                Assert.Equal(j + 1, share.Slots[j].CompositeSlot);
                Assert.Equal(slots.Slots[9 + j].Role, share.Slots[j].Role);
            }
        }
    }
}

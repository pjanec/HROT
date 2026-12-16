<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the table of IG sites below
stale-below: nothing
related-designs:
  - docs/DESIGN_Unique_Dis_Entity_Types.md — owns R-1067 / R-1068: every built-in type its own DIS (SISO-REF-010 v37), the ONE DisCodes file, no DIS in scenarios
  - docs/blueprints/batches/NOTE_Ui_To_UnrealIg_Traffic_Dis_Types.md — the traffic DIS the IG already reads (unchanged: cars 81 / 82 / 83)
-->
# NOTE ui → unreal-ig — the built-in DIS types moved to SISO (CE-6557, R-1067)

🔒 User, `2026-12-16`: *"We can not duplicate DIS entity types for different look of entitied, EVER"* · *"the HROT specific DIS entity types (or their parts)
constants must be centrailized in one file. Those that are used to branch logic, like the MG vs other weapon"* · *"DIS table approved, build"*.

⭐ Every built-in TKB type now has its OWN DIS, SISO-REF-010 v37 wherever SISO has one (the table: [DESIGN_Unique_Dis_Entity_Types.md](../../DESIGN_Unique_Dis_Entity_Types.md) §9).
⭐ The codes live in ONE file, `FDP/Engine/Fdp.Core/DisCodes.cs`; the IG gets them as a GENERATED header,
`tools/unreal/HrotTerrain/Source/HrotDps/Public/HrotDisCodes.g.h` (rail `DisCodesUnrealHeaderTests` keeps it equal — never edit it by hand).
⛔ ui did NOT edit the IG's C++ (no Unreal build here). These sites key on numbers that moved:

| IG site | keys on (old) | ⭐ now | the change |
|---|---|---|---|
| `HrotDpsWorld.cpp` `AddDis("1.1.225.6.9")` (Serval, jammer) | HMMWV subcategory 9 | jammer 113 = `1.1.225.6.1.34.200` | the prefix `1.1.225.6.1.34.200` (longest prefix still wins); every HMMWV still starts `1.1.225.6` |
| `AddDis("1.2.0.20.99")` (dragon) | subcategory 99 | `1.2.0.20.199` (`HrotDisCodes::Hrot::DragonSub`) | the prefix `1.2.0.20.199` |
| `bWeaponSystem = DisParts[3] == "50"` (gun-sized box) | land category 50 | guns **42**, launchers **43** (`LandCategory::FixedGun` / `FixedLauncher`; 50 is SISO's Unmanned) | `== FixedGun \|\| == FixedLauncher` |
| `KitOfPerson`: `bCivilian = Parts[3] == "2"` | category 2 | civilians **120-139** (`LifeFormCategory::CivilianFirst..Last`; 130 civilian); police 50-89; soldiers 10-49, irregulars 90-119 | a range test |
| `HrotDpsLife.cpp` `FamilyOfDisCategory(category)` (animals by category 200-209) | one category per species | SISO: **land 200 = mammal, the species in the SUBCATEGORY** (`Mammal::Cow 60`, `Sheep 40`, `Goat 41`, `Pig 50`, `Horse 80`, `HorseWithRider 90`, dogs 1-39, `Cat 220`, `Rabbit 221`); **air 200 = bird** (`AirLifeForm::Duck 13`, `Chicken 22` — the hen is an AIR bird that walks); a flock = Extra `IrregularFlock` (4) | family by (domain, subcategory) |
| `HrotSoundscape.cpp` `EngineOfKit` | land 6 jeep, 81-83 car, air 4 / 20 / 21 | unchanged (HMMWV and the technicals stay 6) | none |
| the tank / IFV / aircraft prefixes (`1.1.225.1`, `1.1.222.1`, `1.1.225.2`, `1.2.225.*`) | category level | unchanged at that level (the specific / subcategory below is now SISO's) | none |

⭐ Also gone: the engineer vehicles' HROT `1.1.*.9.1-3` (bulldozer = SISO D9R `1.1.225.3.22`, mine clearer = ABV `1.1.225.3.31`, AVLB = `1.1.225.3.4.1`); the
floating-bridge truck `1.1.225.7.200`; cultural features are domain **1** (land), not 0; the MiG-29 is SISO `1.2.222.1.2`. The IG keys these by TKB id today, so nothing breaks.

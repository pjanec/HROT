<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5 (CE-3760 is its note), §5k (holes, CE-3755)
  - NOTE_Backend_To_UnrealIg_Frame_Layouts.md — the layout records, `Merged`, the door keys (CE-3787) — NOT repeated here
-->
# NOTE backend → unreal-ig: a vehicle's RAMP numbers, its LAYOUT and its HOLES — where each comes from (CE-3760)

| | ⭐ the one source | ⛔ never |
|---|---|---|
| **a ramp** (the LCM's bow ramp, the C-130's rear ramp) | the vehicle's TKB type: its `VehicleOpeningsDto` opening of kind ramp — `HingeX/Y/Z` (the vehicle's frame: x forward, from its origin), `LengthM`, `WidthM`, `DownDegrees` (lowered: from up, outward), `FacingDegrees` (0 = it opens forward, 180 = aft). Its live STATE (up / lowering / down, and the progress) is `EntityVehicleOpenings` (dtVehicleOpenings 243), in the type's opening order | a ramp size copied into the IG's own tables — the C-130's ramp changed three times this week (CE-12040 → CE-12042 → its correction): read the type |
| **a layout** (`lcm-well`, `c130-hold`, `swift-deck`, `small-ship-decks`, `bus-saloon`) | built LOCALLY from the vehicle's TKB type + its template (`FrameLayouts.RecordsOf`, CE-3787), in the vehicle's frame — `Merged` pieces are the model's | ⛔ a layout is NEVER a building on the wire: no `EntityBuildingDamage` / building record is sent for a vehicle's layout as such; the IG's terrain building list never holds it |
| **a hole in a vehicle** (CE-3755: an RPG or a charge on its side; CE-3609 slice 2) | `EntityBuildingDamage` (dtBuildingDamage 183) whose key is **`frame/<vehicle network id>`** and whose breaches carry the TEMPLATE's own panel numbers (the panels of `FrameLayouts.RecordsOf` for that vehicle's type) — never mapped through the world. Cut the hole in THAT panel of THAT vehicle; it moves with the vehicle | a breach looked up in the terrain's building list (its key is not a terrain building — skip-and-log is wrong; route it to the vehicle) |
| an explosion on / in a vehicle | one `MunitionDetonation` per burst; `HasBodyPart = 2` is an inner part's damage, never a burst — see `NOTE_Backend_To_UnrealIg_Inner_Part_Detonations.md` (CE-3802) | |

⭐ A hull's hole is NARROWER than the same charge makes in brick (`breachResistanceMmRhaPerM` on the `hull-*` materials, CE-3755) — the record's breach size says so; draw what it says.

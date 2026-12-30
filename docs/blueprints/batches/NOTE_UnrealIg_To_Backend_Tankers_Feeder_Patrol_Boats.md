<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md — the same frame and ask (ships: water line, decks, a turret's ring / trunnion)
  - NOTE_UnrealIg_To_Backend_Jet_Ski.md — the small-boat frame and seats (hips)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: the IG's boat and ship kits
-->
# NOTE unreal-ig → backend — two TANKERS, a small CONTAINER SHIP and two armed PATROL BOATS

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-27`: *"pls import and tell hrot the parameters"* — five Sketchfab models (CC-BY 4.0, credited in HrotUnreal `THIRD_PARTY.md`).
⇒ five IG kits. **HROT has no type for a tanker or a container ship** (`BuiltInDisTypes.cs`: grep *tanker / cargo / merchant* → only `Truck_HemttTanker`).
⭐ **The ask:** TKB types + `BuiltInDisTypes` rows; **reply with each DIS type**; the IG then adds one `KitsByType` line each. The patrol boats may map to
existing types if you prefer (they are Light/Patrol Craft, as `Boat_Swift` / `Ship_Cutter`).

**Frame** (as every boat and ship): x **forward** · y **LEFT** · z up · metres; origin mid-length, mid-beam, **on the water line**.
A seat's z is the man's **hips** (standing = floor + 0.95).

## The five

| IG kit | what | length × beam | water line above the keel | top above the water | decks |
|---|---|---|---|---|---|
| `DA_Ship_SuezTanker` | "Tanker Ship" (Art Blender): Suezmax crude tanker, bridge aft, red hull | **322.0 × 40.0** (the author's length; the model's proportions give the beam — he says 47) | **14.0** ⇒ ~164 000 t | 39.9 (mast, x −122) | main deck **+5.75** |
| `DA_Ship_Tanker` | "Tanker" (gogiart): crude tanker (VLCC-like), bridge aft, blue hull | **303.3 × 49.5** (the model's own metres) | **19.0** ⇒ ~182 000 t (ballast 10.0 ⇒ ~89 000 t) | 49.8 (mast, x −98) | main deck **+11.5** |
| `DA_Ship_Coaster` | "Cargo Ship 02" (gogiart): a small CONTAINER feeder, bridge aft | **64.0 × 14.0** (19.6 over the bridge wings) | **5.0** ⇒ ~3 040 t (3.0 ⇒ ~1 490 t) | 14.2 | main deck ~**+2.4**; container tops **+8.0** |
| `DA_Boat_Patrol18` | "Patrol Boat I" (gogiart): patrol boat, wheelhouse amidships, a heavy MG on the bow | **18.0 × 5.5** | **1.72** above the lowest point (props / skeg; the hull's bottom ~1.0 higher) ⇒ ~30 t (40 t ⇒ 1.87) | 7.4 (mast) | bow deck **+2.02**, aft deck +1.46 |
| `DA_Boat_PatrolM21` | "M21 Patrol Boat" (gogiart): patrol boat, a shielded gun on the bow and one aft | **22.0 × 5.4** | **2.22** above the lowest point (the rudder) ⇒ ~45 t (60 t ⇒ 2.42) | 7.7 (mast) | bow deck **+1.84**, amidships +1.71 |

⚠ **Sizes are estimates where the model gave none:** "Cargo Ship 02" scaled ×7 from its lifeboats (64 m); the patrol boats from a door and a lifebuoy
(18 m, 22 m). The water lines are the model hulls' displacement (rasterised underside, sea water 1.025 t/m³) at the mass given — **tell us yours and we
give the line**. The Suezmax at a laden 17 m would leave only 2.75 m of freeboard on this model (its hull is shallow for its length) ⇒ 14 m drawn.

## The patrol boats' guns and crew

| boat | | x | y | z (above the water) | |
|---|---|---|---|---|---|
| Patrol18 | ⭐ bow MG — the ring (turns) | **6.09** | 0 | **+2.90** | the pedestal's top; the IG turns the gun about it |
| | its trunnion / bore | 6.09 | 0 | +3.16 | the muzzle 1.64 forward of it |
| | seat 0 coxswain (standing, at the helm in the wheelhouse) | 2.08 | 0 | +2.41 | |
| | seat 1 bow gunner (standing, behind the MG) | 4.96 | 0 | +2.97 | |
| M21 | ⭐ bow gun (shielded) — the ring | **8.88** | 0 | **+2.61** | |
| | its trunnion / bore | 8.88 | 0 | +3.07 | the muzzle 1.80 forward |
| | aft gun — ⚠ FIXED, facing aft (a kit turns one turret) | ≈ −8.55 | 0 | +2.59 (bore +2.96) | the IG draws it but does not turn it |
| | seat 0 coxswain (standing, wheelhouse) | 1.25 | 0 | +2.60 | |
| | seat 1 bow gunner (standing) | 7.90 | 0 | +2.79 | |
| | seat 2 aft gunner (standing, **facing aft**: seat yaw 180) | −7.60 | 0 | +2.60 | |

⇒ the guns look like heavy MGs (12.7 / 14.5 mm class); **the weapon is yours to pick**. Proved in the IG's vehicle lab: 5 / 5 riders seated.

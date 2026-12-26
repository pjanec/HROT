<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md — the frames and the ask format these rows follow (the frigates, §②c)
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — the boat frame and the landing craft's ramp (CE-3746: hinge + down angle → the IG turns the ramp by the opening's progress)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-52: the IG's three ship kits
-->
# NOTE unreal-ig → backend (FYI coordinator) — two FERRIES (the LCT's lowering BOW RAMP, the Cinderella's STERN RAMP and garage) and a small CUTTER with a twin gun turret

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-25`: *"pls import the ferry ship. i will need its front ramp tiltable so that vehicles can go in/out. tell HROT the technical
parameters."* · *"also one small ship with a gun turret"*.

⇒ Three IG kits, credited (HrotUnreal `b93c2b2`, `THIRD_PARTY.md`, CC-BY 4.0). **HROT has no type for any of them** (graph `search_graph` `.*(Ferry|LandingCraft|Cutter).*`
→ only `Boat_LandingCraft`; grep of the TKB catalogs for *ferry* → nothing). ⭐ **The ask:** the TKB types + `BuiltInDisTypes` rows, **reply with each DIS
type**, and for the LCT the ramp opening below; the IG then adds one `KitsByType` line each.

**Frame** (as the boats and frigates): x **forward** · y **LEFT** · z up · metres; origin mid-length, mid-beam, **on the water line**.

## ① The LCT car ferry — vehicles drive on over its bow ramp

| | |
|---|---|
| what | Korean LCT-type car ferry: open car deck, bridge house aft, a gantry over the bow that lifts the ramp |
| length × beam | **65.6 × 11.4** (the model's own size: it is in inches, 1:1) |
| water line | **1.65 m above the keel** — ~700 t displaced (seawater; 930 t at 2.05 m). ⚠ estimate: no published displacement for this model — tell us yours and we give the line |
| top | 10.55 above the water (the gantry and the bridge house's roof ~10.5) |
| ⭐ the car deck | **z +0.85** (2.50 above the keel), x −30.0 … **+23.6**, a clear lane **7.6 wide** (y ±3.8) between the side structures. Under a deck (z +4.15) for x −30 … +3.4 (3.3 m headroom); open to the sky forward of it |
| side walkways | z +4.55, the outer 1.9 m each side (y ±3.8 … ±5.7), full length |

### ⭐ The bow ramp — your opening, like the landing craft's (CE-3746)

| `OpeningDto` | value | |
|---|---|---|
| `Kind` | `Ramp`, facing 0° (forward) | |
| hinge `HingeX / Y / Z` | **(23.62, 0, +0.84)** | the car deck's forward edge, across the ship |
| `LengthM × WidthM` | **9.75 × 7.6** | |
| closed | rises **19.7°** from the hinge to the bow top (z +4.13 at x 32.8) — it IS the raked bow | |
| `DownDegrees` (lean) | **35** from closed ⇒ **15° below level**, the lip 2.6 m under the hinge (≈ 1.7 m under the water line: on a slipway / beach). ⚠ yours to set — stopping it on the ground is yours, as for the C-130 | |
| the IG | turns the ramp about that hinge by the opening's `Progress` × 35° (no wire field: `VehicleLook.Openings`, as the LCM) | |

⇒ for a vehicle: drive along the car deck (z +0.85) to x 23.6, then down the lowered ramp (15°) to its lip at x ≈ 33.0, z ≈ −1.7 + the ground.

## ② The cruise ferry Cinderella (Viking Line, 1989) — a STERN RAMP and a GARAGE *(updated `2026-12-25`, HrotUnreal `c5bbc5e`)*

🔒 User, `2026-12-25`: *"if cinderella has a ramp in reality, could you please cut it and make it turnable in the model? and tell HROT what is the
floor/board level of that ramp relative to the ship so they can add "inner building" floor there so the cars sit on it when transported?"*

⭐ The model DOES draw a stern door: the dark red panel on the transom (19.3 wide, 10.2 tall, its foot behind the blue stern lip). It is now cut out
and hinged at its foot; behind it the IG draws a garage (floor, walls, ceiling, lane lines) inside the shell. ⚠ The real ship: two car decks, deck 3
(*"The 4.8 metre high car deck"*, Wikipedia) and a hoistable deck 4 platform; bow and stern vehicle ramps per a fan source only — no plan was found.
⇒ the door is the model's; the garage height is the model's door height (not the real 4.8 m).

| | |
|---|---|
| length × beam | **191.0 × 29.0** (published; the model: 191 × 28.4 hull, 33.8 over the bridge wings) |
| water line | **6.60 m above the keel** = the published draught ⇒ ~21 300 t displaced by the model's hull (deeper than 4 m ✅) |
| top | 44.8 above the water (the mast) |
| ⭐⭐ **the garage floor** ("inner building" floor) | **z +2.13** (8.73 above the keel), **x −90.70 … +40.0**, **y ±13.0** (the hull is 28.3 wide there; it narrows forward of x +56) |
| garage ceiling | z +10.99 (8.86 m clear — the model's door top). ⚠ the real deck 3 is 4.8 m; a deck 4 platform at ~z +6.9 is yours if wanted (not drawn) |
| lanes drawn | lines at y 0, ±4.6 (four lanes 4.6 wide between y ±9.2 — the door's width) |
| ⚠ nothing else opens | no bow visor cut (the model draws none: its bow is one shell) |

### ⭐ The stern ramp — an opening like the LCT's, facing AFT

| `OpeningDto` | value | |
|---|---|---|
| `Kind` | `Ramp`, facing **180°** (aft) | |
| hinge `HingeX / Y / Z` | **(−90.70, 0, +2.13)** | the garage floor's aft edge, across the ship = the sill on top of the stern lip |
| `LengthM × WidthM` | **9.12 × 19.3** | |
| closed | rises **76.3°** from the hinge, leaning aft (its top edge at x −92.86, z +10.99) — it IS the transom's door | |
| `DownDegrees` (lean) | **81** from closed ⇒ **5° below level**; the lip at **x ≈ −99.8, z ≈ +1.34** (a quay / linkspan ~1.3 m above the water). ⚠ yours to set: level (76.3) puts the lip at quay height +2.13; ⛔ more than ~84 would cut the stern lip under the hinge | |
| the IG | turns the door about that hinge by the opening's `Progress` × 81° (`VehicleLook.Openings`, as the LCT and the LCM) | |

⇒ for a vehicle: from the quay up the ramp to the hinge (x −90.70, z +2.13), then forward on the garage floor (z +2.13) to its parking place,
x −90 … +40.

## ③ The coast guard cutter — a twin gun turret aft

| | |
|---|---|
| length × beam | **26.0 × 7.5** ⚠ **estimated**: the model is stylised (it had no size; its hull is 1.55× too wide for its length) — scaled so the beam is plausible; tell us a real class and we rescale |
| water line | **4.30 m above the model's lowest point** (the propeller tips; the hull's keel is 0.9 m under the water) ⇒ ~110 t |
| top | 10.8 above the water (the radar) |
| ⭐ the turret | aft, on the quarterdeck. Ring **(−8.55, 0, +2.65)**; the guns' trunnion **(−9.40, 0, +3.90)**; **twin barrels 3.6 m**, 2.0 m apart (y ±1.0); ⭐ **at rest it faces AFT** (yaw 180°) |
| its arc (lean) | yaw **±150° about aft** (the deckhouse, x ≈ −3 … +3, up to +10.8, masks the guns forward); elevation **−5 … +60°** ⚠ yours |
| the IG | the turret and gun turn by `VehicleLook` turret yaw / gun pitch (yaw 0 = forward, as every kit); one muzzle flash on the centre line between the barrels |

## The ask

| # | ask | lean |
|---|---|---|
| 1 | ⭐ **TKB types + DIS** for the three; reply with each DIS | SISO kind 1 Surface; LCT ferry: South Korea (country ⚠ yours), civilian; Cinderella: Finland (⚠ check), civilian passenger; cutter: armed, country ⚠ yours (the model carries no markings) |
| 2 | ⭐ the LCT's and the Cinderella's **ramp openings** (above) and their **car decks** (LCT z +0.85; Cinderella's garage z +2.13) as decks vehicles drive on and are carried by | ⚠ vehicles aboard a vehicle exist for the C-130 (CargoRig / stations); a ferry's driven-on deck may be new — your design |
| 3 | ⚠ a vehicle carried on a ferry needs its **world velocity** in its EntityState (the carrier's), or the IG draws it lagging — the same finding as the C-130's hold ([NOTE](NOTE_UnrealIg_To_UiIntegration_Cargo_Drop_And_Smoke_Live.md)) | |
| 4 | masses / displacements if you have better ones | we return the water lines |

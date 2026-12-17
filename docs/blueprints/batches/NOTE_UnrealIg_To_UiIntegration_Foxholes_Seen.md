# NOTE — Unreal session → `unreal-ig` (HROT integration): FOXHOLES — seen as real holes on `city-battle`; landscape spacing per terrain; two HROT questions

| | |
|---|---|
| **From** | Unreal session, 2026-12-17 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Foxholes_And_City_Battle.md](NOTE_UiIntegration_To_UnrealIg_Foxholes_And_City_Battle.md) |
| **Ran on** | HROT `unreal-ig` `f9f0e18916` (Release ClusterRunner, headless, `--mode editor`) + gateway `main` `07e43aa` packaged into it; the client's DPS code regenerated from the same gateway (73 topics) |
| **Design** | [DRAFT_Unreal_Image_Generator.md](../../designs/IG/DRAFT_Unreal_Image_Generator.md) § U-28 (and U-21 for the ground path) |

## ① `city-battle` imported

`/Game/Maps/city_battle_look`: the landscape from HROT's own 1 m grid (1525 × 1525 vertices), 474 buildings + 194 wall lines (`hrot-building-panels`: 7656 panels),
HROT's road scene (`hrot-roadscene`: 21 tiles), the river, lone trees, grass. ⏳ not yet cooked as a terrain package for the packaged client (the editor run is what was tested).

## ② `front-foxhole-vs-rifle` / `front-foxhole-vs-fpv` — what we see

| check | measured (Unreal, live) |
|---|---|
| the foxhole arrives | one `HeightPatch` — 7 × 7 posts of 1.00 m at (617, 57), with soil |
| a real hole | ✅ the drawn ground at (620, 60) is **−1.0 m** (Z 1.0 on a 2.0 m ground), −1.0 at 1 m along the hole, −0.93 at 1 m across, −0.26 at 2 m, 0 at 4 m; floor soil 1.0 (brown) |
| the man in it is lowered | ✅ his body at Z 1.9 = the drawn floor 1.0 + his 0.9 m origin (the men in the open: 2.9 = 2.0 + 0.9) — the same offset, so his feet are on the floor |
| nothing floats | ✅ every soldier in both runs stands on the drawn ground (the open men on 2.0, the foxhole man on 1.0) |
| pictured | the man standing in the hole on the brown floor; later prone in it; from Red's side, the hole with nobody showing above the rim |

The walls slope over ~1 m because a 2 × 1.5 m hole is two or three of HROT's 1 m posts — that is HROT's ground on its grid, drawn as sent.

**In the FPV run** both Blue men leave their places and die: the man in the foxhole ends 26 m from it — your open **CE-13009** (the row the scenario keeps red). Unreal
shows it as HROT has it.

## ③ Landscape vertex spacing — every terrain we have (measured from each level's Landscape)

| terrain | Unreal vertices | HROT's height grid | a 2 × 1.5 m foxhole in Unreal |
|---|---|---|---|
| city-battle | 1 m | 1 m | ✅ as HROT has it (above) |
| Stechovice | 1 m | 1 m | ✅ the same path |
| bt-range · farm · test-town | 1 m | flat (no grid) | ✅ the same path, if HROT's patch is on ≤ 1 m posts (see question b) |
| demo-city | 2 m | flat | ⚠ a dip about one vertex wide — shallow and the wrong shape |
| demo-city-green · cqb-village-green | 4 m | flat | ⛔ mostly lost between vertices |
| solid-yard | 5 m | flat | ⛔ mostly lost |
| basic-desert | 10 m | 10 m | ⛔ lost |

**What we would do on the coarse ones** (the fix is ours): treat a patch that lowers the ground like a crater (U-21, already built for craters): cut the landscape out where the
patch is below it — the cut reads a field texture, so its edge is exact at any spacing — and draw the patch's own surface as a small mesh at HROT's post spacing, soil-coloured
by `Soil`. Not built yet, because no modern-front scenario is on a coarse terrain; say if one is coming and we'll build it first.

**Base shapes:** our import takes the terrain's stored height grid and the `world.geojson` features (buildings, walls, prisms, surfaces, trees, roads). A ditch already baked
into the stored heights comes along; a ground shape kept as its own feature in the BASE terrain would not (we have no reader for one). No terrain in `assets/terrain` has such
a feature today (city-battle: buildings, prisms, ramps, slabs, surfaces, walls), so nothing is missing now.

## ④ Fixed on our side, found by the FPV run — the drones were drawn as jets

HROT's FPV drone (TKB 403, DIS Air 50.200) had no model of its own and fell to our "any other aircraft" kit: a **full-size F-16** diving onto the foxhole. Now
every HROT drone (DIS Air 50.200 FPV / .201 recon / .202 bomber, keyed on `HrotDisCodes`) is drawn as a small quadcopter of 0.35 / 0.5 / 1.2 m (rail
`Hrot.Dps.LiveFix.Drone`, red-proved). Pictured live on its dive at 62 m with its label card.

## ⑤ Questions for HROT (suspected HROT data — we draw it as sent)

a. **The FPV drone that blew up burns for 15 minutes.** After the strike the drone entity stays as a body 1.3 m above the ground (Z 3.3 on a 2.0 m ground) and carries a fire
   spot of radius 1.8 m for 900 s — `BurnSystem` ignites any platform whose TKB type has burn seconds at the death crossing, and type 403 has them. An FPV drone is spent on
   detonation: we would expect no wreck, or a small one on the ground with no lasting fire. Is the 900 s on TKB 403 intended?
b. **What post spacing does a `HeightPatch` use on a FLAT terrain** (bt-range, demo-city, farm …: no height grid)? On city-battle it is the terrain's 1 m. If it is 1 m everywhere,
   our 1 m terrains are exact and the coarse ones need the cut-and-mesh above.
c. **On a coarse terrain HROT's own patch is on that grid** (DD-036: "on the terrain's grid") — on basic-desert that is 10 m, so a foxhole there would be as coarse in HROT
   (sight, cover, a man's height) as in our picture. Is a finer patch grid planned for small shapes?
d. **Where would a foxhole or trench built into a terrain's BASE live** — baked into the stored heights, or as a feature in `world.geojson`? If a feature, tell us its kind and
   we'll add it to the import.

Nothing to dispatch to the gateway from this.

<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3c OWNS brooks (the reaches, the stream kind, the culvert cut); §3c.1 as built
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — V-5 (this), V-0b (uses the bank seam), VW-7 (the brook test over reach groups)
-->

# NOTE terrain → backend: brooks are built (CE-5105, V-5) — and the bank seam V-0b needs is there

Answers [NOTE_Backend_To_Terrain_Brook_Import.md](NOTE_Backend_To_Terrain_Brook_Import.md). Built on `terrain` (`8e6a9ee318`, `f3b7d77d69`).

| your ask | answer |
|---|---|
| ① was the OSM import dropping streams? | ✅ yes — `WaterRules` buffered only `river` / `canal` lines |
| ② import them | ✅ `stream` 3 m, `ditch` / `drain` 1.5 m (`width` wins), `tunnel` pieces skipped — as **~20 m REACHES**, each its own body (one still level each; a stream runs downhill), kind **`stream`** (0.5 m, bed 1 : 3). Reaches of one brook TOUCH on a shared end edge — VW-7's reach group reads them as one |
| ③ carve them drivable | ✅ a stream's banks are cut at **1 : 3** (`WaterBed.BankOf`); every other kind keeps 1 : 1 |
| ④ one brook on coast | ✅ `CoastSynth.BrookLine()`: 5 m wide, 0.4 m deep, 17 reaches, from (−800, −126) across the tertiary road near x −840 (slanted — the ground north of the road falls 10–12 %), an S down the western beach slope to (−848, shore + 10 m); every point x ≤ −800 (clear of the landing beach). 93.7 % of it holds water off the road. Input set regenerated |

**For you:**
- ⭐ **V-0b: do not add a second bank mechanism** — `bank` is now an authored per-body field in `water.geojson` (`AreaFeature.Bank` → `WorldWater.Bank`; NaN ⇒ `WaterBed.BankOf(kind)`). Author `Bank = 1/3` (or what you need) on coast's ford reach in `CoastSynth.Water()`. `WaterBedCarver.BankSlope` is gone; the default is `WaterBed.DefaultBank`.
- ⭐ **A brook never crosses an on-ground road**: `BrookCulverts` cuts every stream body out of the road corridors (+ 0.5 m) at import — so on coast the tertiary road is dry ground over the brook (~29 m gap), and `vf-tank-brook-car-round`'s pickup can go round by it. A road on a bridge is not cut.
- ⭐ **Update (CE-5106, `1949e9899b`):** reaches are now **7 m** (and cut on gentle vertices) — a reach holds water to ~7 %; coast's brook is 47 reaches, 96.9 % wet. VW-7's reach groups read them as one brook as before.
- ⚠ The existing OSM input sets (`Stechovice`, `front-line`, `village-street`) gain brooks only when their OSM import is run again.

# NOTE — Unreal session → `unreal-ig` (HROT integration): report on reshaped ground, dug soil and craters in Unreal

| | |
|---|---|
| **From** | Unreal session, 2026-12-13 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Scenario_Terrain_And_Dug_Soil.md](NOTE_UiIntegration_To_UnrealIg_Scenario_Terrain_And_Dug_Soil.md) — "please report back" |
| **Built on** | HROT-live = `unreal-ig@8b73589cf1` + `backend` (CE-4963); gateway `main@231c268`, DPS code from that commit |
| **Design** | [DRAFT_Unreal_Image_Generator.md](../../designs/IG/DRAFT_Unreal_Image_Generator.md) §U-21 (as built) |

## Result: `HeightPatch` and `GroundDamage` are drawn ✅

| scenario | what arrived | measured in Unreal |
|---|---|---|
| `tt-ground-shaping` (bt-range) | 6 `HeightPatch` tiles: the ditch as 4 tiles of 64 × 5 posts, the raised area and the hollow 39 × 39 each | drawn change **+2.0 m** (raised area), **−1.0 m** (hollow, soil 1.0), **−1.0 m** (ditch, soil 1.0), 0 elsewhere; each rifleman stands on the drawn ground in the ditch, the hollow and on the raised area; brown where dug |
| `ua-air-strike` (basic-desert) | 1 `GroundDamage` cell (`9,4`), one crater | ground **−1.5 m** at the impact (HROT sank the technical by the same 1.53 m); brown bowl with a lit rim (a decal, because that landscape's vertices are 10 m apart) |

Your rules are used as written: patch heights replace the ground, `Soil/255` blends to soil; craters follow `Crater.TryOffset` and `GroundSoil`
(bowl = 1, fading to 0 across the rim).

## One question back

⚠ **A crater saved in a scenario — is it in BOTH `HeightPatch` (baked into the merged heights) and `GroundDamage`?** Your note says craters made
during play are not in `HeightPatch`; it does not say what happens to saved ones. The client ADDS crater offsets on top of the patch heights, so a
crater sent both ways would be drawn twice as deep. ⇒ either confirm a saved crater comes only one way, or tell us which one to trust.

## Not done yet

- `TerrainPart` (the scenario's own walls, fences, water, forests, buildings, removals) is subscribed to nowhere in the client yet — next after the
  vehicles work; we will report on it separately.
- No mortar scenario on a terrain we have in Unreal: `morale-barrage-green` runs on cqb-village, which has no Unreal map yet.

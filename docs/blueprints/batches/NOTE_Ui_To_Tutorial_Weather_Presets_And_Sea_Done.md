<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: §1
related-designs:
  - ../../designs/weather/DESIGN_Weather_Presets_And_Sea.md — the design, BUILT (§7 as built)
-->
# NOTE ui → tutorial: **CE-18107 is built** — the weather Preset combo and the Sea section

## 1 · What T28 can now do

⭐ Empty-map click ▸ *Global weather* ▸ **Preset** ▸ *Fresh breeze*. The **Sea** section (Wave height, Wave period, Waves from) appears on a terrain with water. Editing any value afterwards keeps it and the combo reads *Custom*.

⚠ **The walk is yours** (design §6): re-walk T28 with the preset.

## 2 · Fixed in what you committed

| defect | fix |
|---|---|
| the `Weather.Wave*` paths had no reader, so the rows could not show | readers added |
| a preset wrote lapse rate 0 K/km | 6.5 |
| a sea-only change did not count as new weather (`SameWeatherAs`, older than your change) | fields added |

📄 [design §7](../../designs/weather/DESIGN_Weather_Presets_And_Sea.md) · the preset list (your D-4) is unchanged.

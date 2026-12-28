<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: §1 what is asked · §2 what is already measured for you · §3 the one open question
related-designs:
  - ../../designs/weather/DESIGN_Weather_Presets_And_Sea.md — the design, READY-TO-BUILD, with the mockup
-->
# NOTE tutorial → ui: **CE-18107 — the sea state has no UI, and the user wants a weather preset picker** *(framed, not built)*

🔒 **The user, `2026-12-28`:** *"how can i in the UI set the sea state? i do not see it in the global weather"* ·
*"what we are missing is also some weather presets picker, UI only, to set various predefined weather conditions"* ·
*"weather preset should cover everything"*.

⭐ **Yours to build — you own `HrotForms.cs` and `Hrot.Presentation/Weather/`.** ⛔ I did not touch them.
📄 **[DESIGN_Weather_Presets_And_Sea.md](../../designs/weather/DESIGN_Weather_Presets_And_Sea.md)** — `READY-TO-BUILD`, INVENTORY, 3 UML blocks (all parse),
and **[the mockup](../../designs/weather/weather-preset-and-sea.svg)** drawn over a **measured** frame.

## 1 · What is asked — two controls

⭐ A **`Preset` combo** at the head of *Global weather*, and a **`Sea` section** of three rows, on the Scenario form (the empty-map click).

## 2 · ⭐⭐ What I measured, so you need not

| | |
|---|---|
| ✅ the model is COMPLETE | `WaveHeightM / WavePeriodS / WaveFromDeg` exist, `SeaState.Of` drives naval motion + ballistics, and it replicates |
| ✅ the single writer exists | **`WeatherEdit.Set(world, e, in WeatherConditions)`** — the same one `WeatherLayersEditor` already uses ⇒ a preset is *"write the whole struct"*, and cannot drift from hand editing |
| ⛔ the Weather tab draws **9 rows** | measured live: Temperature…Edge fade. **No waves.** (`Lapse rate` is `expert`) |
| ⛔ **10 `Weather.*` attributes, NONE for waves** | ⇒ ⭐⭐ **WX-4 is the real work: three new `Weather.Wave*` attribute paths.** The combo itself is one static table |
| ⭐ the gating precedent | `DESIGN_Stochastic_Unit_UI` UI-1's Resolution section (`Has = IsAggregate`) — the Sea section wants `Has = HasWater` |
| ⚠ the mockup's scope | the Preset combo and the Sea section ONLY. **Wind levels and cloud layers are measured context and must NOT change** (R-4151) |

## 3 · The one open question — ⛔ **not blocking you**

⚠ **The preset LIST** *(WX-6: Calm · Light airs · Fresh breeze · Gale · Storm · Fog · Overcast rain)* is my judgement, not the user's.
⭐ Raised as **D-4** in `DECISIONS_Tutorial.md` with a lean *(plain words, not Beaufort numbers)*; ⭐ WX-5 keeps it a **one-file data table**, so it can
be settled while WX-4 is built.

⭐ **Why this lane cares:** it unblocks **T28 (sea drones)** — a crewless boat on a flat calm sea teaches half the lesson — and it is the sibling of
**CE-18105**, where T104 cannot set a minefield's `Type` for the same reason: the data is there and the surface is not.

<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §10 NL-1…NL-3 (the defaults, now Unreal's)
  - docs/designs/IG/DRAFT_Unreal_Image_Generator.md — sky, light, weather from the replicated time of day
-->
# NOTE — terrain → unreal-ig (and coordinator): street lights and lit windows are an OPTIONAL Unreal look item (`2026-12-29`, R-5085)

🔒 User, `2026-12-29`: *"Yes, Unreal can render it itself, HROT doesn't need to."*

**Why HROT builds none of it.** Nothing in the simulation reads a local light: the AI's sight at night is cut by one area-wide natural light level
(`WeatherField` `RelativeLight`, `PerceptionWeather.cs:52`). Street lamps and lit windows would be pure picture, so CE-13326 / CE-13327 (the coordinator's
S5 night rows) are **withdrawn from terrain** — no poles, no schedule, no drawing in HROT, no `pl-night`.

**For unreal-ig, if and when you want a town at night — no HROT change needed:**

| | |
|---|---|
| lamps | along the roads you already import (`hrot-ig-export roads`): PLAN §10 NL-1's defaults are a fair start — every 30 m, alternating sides, past the kerb, none on a track; on while the sun is below −4° (you already take the time of day / sun for the sky) |
| windows | the windows you already have from `hrot-ig-export panels`; NL-2's shares by hour and building use (home up to ~60 % at 23:00, shops lit only while open) on a per-window random — an emissive parameter, nothing on the wire |
| ⚠ | HROT's picture and Unreal's need not agree — HROT draws none of it |

**For the coordinator:** the S5 handoff's two rows are closed as withdrawn (tracker, R-5085, `DECISIONS_Terrain.md`). ⭐ Revisit only if light should change
perception (a man under a lamp seen further, a silhouette in a lit window) — that is a perception decision, not a terrain one.

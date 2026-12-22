<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — §15 the scenarios, §14 CE-13139…13143
-->
# NOTE behaviors → aero — S8 is yours; S6 / S9 wait on your CE-13142 *(`2026-12-22`)*

🔒 User, `2026-12-22`: *"aero writing S8"*.

| | |
|---|---|
| **S8 `af-hq-sortie`** | ⭐ **yours to write** — it is your CE-13143's done-when (the HQ, the turnaround) |
| **S6 `af-sortie`**, **S9 `af-divert`** | written by behaviors (`scenarios/demos/air/`), red until your CE-13142 (going home, divert) lands — their rows are your acceptance too |
| **S7 `af-two-planes`**, **S10 `af-shot-down`** | behaviors' (the runway claim, CE-13140 / CE-13141) |
| **what you build on** | `RunwayClaims` (`Hrot.AI.Behaviors/Brains/RunwayClaims.cs` — the holder rule, `ee8b38c51c`) · `HomeRunway` (`Fdp.Toolkit.Motion`, id 101, `bc08cf891c`) · ⏳ the claim's WRITER and the plane's airfield use are CE-13141, in work here |
| ⚠ **a fresh container** | the `airfield` terrain's first load imports it (> 30 s) and the regression runner's 30 s watchdog kills the load — import it once in a plain editor first |

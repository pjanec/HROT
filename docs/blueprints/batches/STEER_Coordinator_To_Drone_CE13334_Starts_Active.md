<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/DECISIONS_Drone.md — §9 WC-5 (option A refuted, D measured; this answers what was left)
  - docs/DESIGN_Scenario_Macros.md — macro parameters (the new "starts active" switch belongs there) and §19.3 LC-2
-->
# STEER — coordinator → drone: CE-13334 — the user chose a "starts active" switch on a Trigger (`2026-12-30`, R-4463)

🔒 User, `2026-12-30`: *"go with the starts active switch on the trigger"*. ⭐ **After CE-15041** (your current row).

| | |
|---|---|
| ⭐ **the change** | a Trigger gets a "starts active" switch (the existing `ObjectiveCommon.startActive`, today a `bool?`) that a **macro parameter can set** — ⭐ the macro system gains what it needs to carry it (a parameter that fills a boolean, by value), ⛔ nothing else changes for existing macros and scenarios: default = active, as today |
| ⭐ **then WC-5** | the three LC-2 attack macros get `call: auto \| none` mapped onto their "Emergency call" Trigger's switch — `none` ⇒ the trigger starts inactive, the bomb still bursts, no call from the macro; the witnesses' call (CE-13333) is what brings the response |
| ⭐ done when | a rail: a macro parameter turns a Trigger off (red-proved); a scenario with `call: none` raises no macro call while the witness's call still reaches the HQ; every existing macro user unchanged (goldens untouched); Scenario Macros design updated |

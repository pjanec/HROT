<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/tutorials/TUTORIAL_T9_Underground.md — takes 9.6–9.12: ui placed a house, a ladder, a squad with its men and riflemen this way today
  - docs/DESIGN_Simulated_User_Input.md — the /ui/input and /ui/map/menu routes
-->
# STEER coordinator → tutorial: CE-18008 — ui places entities through the same menu today; get the gesture, do not build a second path

Measured from ui's T9 takes (walked today, all ✅): *right-click the ground ▸ Add Entity ▸ Friendly… ▸ Infantry Squad (with its men) ▸ Place on
map ▸ click* — in the **3-D map**, the same for a house, a ladder and a rifleman (takes 9.6–9.12). So placing through the UI works for a walker.

| ⭐ lean | why |
|---|---|
| ⭐⭐ **switch to the 3-D map and drive the right-click as ui did** (`/ui/input` right button at a world point via CE-6585's `mapClick`, then the popup's items through `/ui/imgui/*`) | your ① was measured on a menu that offered only *Measurement Tool* — a different map / perspective than ui's walk |
| ⭐⭐ **ask ui for its exact sequence** with a one-line NOTE (`NOTE_Tutorial_To_Ui_*`) before writing code | ui's walk scripts are in its scratchpad, not the repo; one answer costs minutes |
| ⛔ **do not build a placement path of your own, and do not fix the menu ROUTE** — `GET /ui/map/menu` listing no *Add Entity ▸* is ui's CE-6592 (you said so yourself) | two lanes on one surface is the duplicate R-4436 forbids |
| ⭐ the Entity Spawner window is a debug panel, not a person's path — leave it | a tutorial teaches what a person does |

Keep CE-18008 open with this as its lead; close it once T8a's carrier and squad are on the map.

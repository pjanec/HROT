<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R88, CE-13268)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 9, R88) and its outline; this file is T98's takes
  - ../../DESIGN_Terrain_Base_Edits.md — OWNS remove building · make enterable
  - ../../designs/group-maneuvers/DESIGN_City_Battle_Showcase.md — OWNS the wreck in the street (§11 O-2)
-->
# Tutorial T98 — Editing the built world

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a baked solid block made enterable, a baked house removed, a killed tank's wreck closing a gate.

✅ **Models at the start:** `te-make-enterable` · `te-remove-building` pass; ⛔ `wreck-blocks-street` is red ("the charge bursts") —
[NOTE](../../blueprints/batches/NOTE_Ui_To_Behaviors_Wreck_Blocks_Street_Red.md). The charge is left out.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 98.1 | 🖥 | *New Scenario…* ▸ **bt-range** ▸ `tutorials/tut-98-editing-the-built-world` | Baked houses. | ✅ |
| 98.2 | 🖥 | *View ▸ Windows ▸ Scenario ▸ Terrain* ▸ buildings flyout ▸ **Make enterable** ▸ click *Solid Block* | A block gets floors and a door. | ✅ |
| 98.3 | 🖥 | flyout ▸ **Remove building** ▸ click *House A* | The house is gone; the ground is level. | ✅ |
| 98.4 | 🖥 | two **Rifleman** (`Walker`, `Walker2`) ▸ *Brain ▸ Assign* **Move to location** ▸ *Pick Map*: the block's centre · across the old house; speed 1.5 | Two orders. | ✅ |
| 98.5 | 🎬 | (key) Walker goes in by the door; Walker2 walks straight across | No wall where the house was. | ✅ (key) |
| 98.6 | 🖥 | *New Scenario…* ▸ **roadblock-street** ▸ `tut-98b-the-wreck-in-the-gate`: **T-72** in the gate, **M1** 60 m west ▸ *SOP* **BasicVehicleSop** | A gate and a tank in it. | ✅ |
| 98.7 | 🎬 | (key) the M1 kills the T-72 | The hulk closes the gate. | ✅ (key) |

## 2. What the walk found

No editor gap. ⚠ After arriving, an idle man fidgets (Walker2 drifts north after ~25 s): the key judges the walk up to 22 s.

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-98-editing-the-built-world` | the two building models in one scene | ✅ 7 of 7 pass |
| `scenarios/tutorials/tut-98b-the-wreck-in-the-gate` | the kill and the wreck (no cue for the obstacle itself; the model's rail holds that) | ✅ 2 of 2 pass |

No goldens.

<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §1 what it teaches · §2 the takes · §3 weak spots
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R104 (this row, CE-13343)
  - docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md — OWNS what makes a solid building fall
  - TUTORIAL_T92_Rams_And_Crushes.md — OWNS *Ram target* against vehicles
-->
# T114 — Bulldozers and shells

## 1 · What it teaches

A small solid building can fall: to a bulldozer's blade, or to enough explosive. A big one, or a pickup's bumper, is another matter.
Models: `sc-dozer-sheds`, `sc-garage-shelled` (both green). Answer key `scenarios/tutorials/tut-114-bulldozers-and-shells` on `solid-yard`:
⭐ **PASS 15 / 15**, golden recorded (`2027-01-01`): five sheds under the blade, the garage and the small shed under shells, the big house and the pickup's shed stand

## 2 · The takes — walked `2027-01-01`, through the UI only

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 114.1 | 🖥 | *New scenario…* ▸ **solid-yard** ▸ `tutorials/tut-114-bulldozers-and-shells` ⚠ the walker uses `POST /scenario/new` | A yard of small brick buildings. |
| 114.2 | 🖥 | right-click ▸ Add Entity ▸ Friendly… ▸ **Bulldozer (D9-class)**, drag toward the sheds | It looks where you drag. |
| 114.3 | 🖥 | **Orders ▸ + Add task ▸ Ram target**, *Pick Map* just behind the first shed, **Speed** 4; four more, one shed each; **Apply** | One push per shed. |
| 114.4 | 🖥 | **M109 155 mm self-propelled howitzer**; **Fire at point** on the garage, the small shed, the big house, **Rounds** 3 each; **Apply** | Three targets, three rounds each. |
| 114.5 | 🖥 | **Pickup (Toyota)** before another shed; **Ram target** behind it, **Speed** 8 | The same order, a smaller machine. |
| 114.6 | 🎬 | Preview: sheds fall under the blade, the bulldozer drives on over the heaps | It pushes straight through. |
| 114.7 | 🎬 | the garage and the small shed are heaps; the big house stands | Explosive per square metre decides. |
| 114.8 | 🎬 | the pickup stands at its wall | No blade, no way through. |

## 3 · Weak spots — shown, not hidden

| what you see | why | scenario |
|---|---|---|
| a building is whole, then a heap: no half-fallen wall | one collapse per solid; parts of a wall are the breach's ([T14](../PLAN_Tutorials.md)) | `sc-garage-shelled` |
| *Target* and *At* both stand in *Ram target*; a building can only be *At* | a building is no unit that could be picked | `sc-dozer-sheds` |

**Editor gaps found:** none that stop or mislead a person. The walker's own: a task's number is typed with Ctrl+click (`set_task_number`, `task_row` in `scripts/ui_walk.py`).

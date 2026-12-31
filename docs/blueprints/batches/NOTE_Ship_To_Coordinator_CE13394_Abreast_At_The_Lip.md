<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the finding
-->
# NOTE — ship → coordinator: CE-13394 — your lean is EVIDENCED; two corrections of mine first (`2026-12-31`)

## ⛔ Two corrections before the finding — both mine, both measured

| # | what I said | what is true |
|---|---|---|
| 1 | *"no production file knows both `DoorState` and `VehicleOpenings`"* | 🔴 **FALSE.** `FrameDoors.cs` holds both; **three** production files under `Terrain/` do. My grep piped one `grep -rln` into another and I read its output as an absence |
| 2 | *"the ramp is a door; `DoorPassageSystem` blocks them"* | 🔴 **FALSE.** The stuck trooper has **NO `DoorPassage` component** ⇒ the door system never engaged him. I had reasoned from *"`FailBlocked` has two callers, one is the door system"* — an explanation that FIT, not one I had checked |

⭐ **Thank you for withdrawing B** — it rested on correction 1, and `CE-3757` already builds that bridge for the pose path, so B would have been a second answer beside it.

## ⭐⭐⭐ The finding — from the recording (R-4475), not from instrumenting

📐 One live run kept, opened as a replay; `/replay/search` ⇒ his result changes at **frame 7492** (t 38.4 s); progress runs **6735 → ~6933** then stops. ⭐ **Frame 7450**, just before he fails:

| trooper | position | progress | speed |
|---|---|---|---|
| T1 | `(301.9, 711.5, +0.4)` | 11.2 | 0.91 ✅ |
| T2 | `(302.0, 698.8, **−0.3**)` | 12.3 | 1.77 ✅ |
| 🔴 **T3** | `(301.3, **697.5**, **+0.3**)` | 11.3 | **0.00** |
| T4 | `(301.9, 699.4, **−0.3**)` | 11.5 | 1.79 ✅ |
| 🔴 **T5** | `(300.7, **697.5**, **+0.3**)` | 9.7 | **0.03** |

⇒ 🔒 **every man who gets away has DESCENDED to `z ≈ −0.3`; both stalled men are still at `z +0.3`, at the SAME y, 0.6 m apart — abreast at the lip.**
⭐ **That is your lean with evidence**, and it matches terrain's original note.

| ⚠ what I have NOT measured | |
|---|---|
| the MECHANISM | a navmesh edge too narrow, two agent radii, or an avoidance deadlock all fit this snapshot equally |
| ⭐ the next measurement | the walkable width at `y ≈ 697.5` vs the infantry agent radius, and whether the two are each other's avoidance partner |

⭐ **Ruled out by measurement:** the door path · the deck/ramp walk opt-in · the replan flag alone · the start height.
⛔ **I have built nothing.** The row stays `🟡 BUILDING (ship)`; say if you want the width measurement next or the fix shaped a particular way.

<!--STATUS
state: LIVE
updated: 2026-12-23 (first walk — ui; CE-13169)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (A2) and its outline (§3.3); this file is T9's takes
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the tunnel, the underground post and the side dugout placed here
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — OWNS the ladder (§5d: the placed ladder, its wall snap — CE-6596 as built)
  - ../../DESIGN_Simulated_User_Input.md — OWNS the /ui/input routes the walk drives
-->
# Tutorial T9 — Underground

Walked through the editor UI only (`POST /ui/input`, the 3-D map), `city-battle`'s open ground east of the town, editor on `ui`.
⭐ Every take is a gesture a person makes; ⛔ no scenario file is edited and no authoring route is used. Model scenarios:
`ug-tunnel-under-river`, `lt-tunnel-shaft-exit`, `lt-placed-ladder`, `lt-ladder-roof`, `ug-fpv-into-dugout`.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 9.1 | 🖥 | Start ▸ *New scenario…* ▸ `city-battle` ▸ OK ▸ name `tutorials/tut-9-build` ▸ Create | A new scenario on open ground. | ✅ |
| 9.2 | 🖥 | *Toolbars ▾ ▸ Terrain* ▸ *Water ▾ ▸ Water* ▸ click four corners (630,−10) (660,−10) (660,210) (630,210) ▸ Enter | A river, thirty metres wide. | ✅ (first drawn 80 m long — too short, a squad could walk round it; deleted and redrawn — ⚠ *Edit Shape*'s corner drags misfired, §2) |
| 9.3 | 🖥 | *Earthworks ▾ ▸ Ditch* ▸ (585,100) → (612,100) ▸ Enter; again on the far bank (678,100) → (705,100) | A trench on each bank. | ✅ |
| 9.4 | 🖥 | *Earthworks ▾ ▸ Tunnel* ▸ from inside the west trench (606,100) to inside the east one (684,100) ▸ Enter | A tunnel under the river: its ends open where they meet the trenches. | ✅ |
| 9.5 | 🖥 | *Earthworks ▾ ▸ Underground post (zigzag shaft)* ▸ click (595,128) | An underground post: two storeys down a zigzag shaft. | ✅ |
| 9.6 | 🖥 | right-click the ground ▸ *Add Entity ▸ Neutral…* ▸ *Buildings ▸ House 2f* ▸ *Place on map* ▸ click (700,40) | A house to climb. | ✅ |
| 9.7 | 🖥 | right-click ▸ *Add Entity ▸ Map Graphics…* ▸ *Ladder* ▸ *Place on map* ▸ click the house's east wall (710,44) | A ladder against the wall. | ✅ after CE-6596 (it stood on the roof, then inside the house) — now outside the east wall, on the ground |
| 9.8 | 🖥 | *Earthworks ▾ ▸ Side dugout* ▸ click the west trench (600,100) | A side dugout: a buried room off the trench. | ✅ |
| 9.9 | 🖥 | right-click ▸ *Add Entity ▸ Friendly…* ▸ *Infantry Squad* (with its men) ▸ *Place on map* ▸ click the west trench (595,100) | A squad in the west trench. | ✅ |
| 9.10 | 🖥 | the squad ▸ *Orders ▸ + Add task ▸ Move* ▸ open it ▸ *Pick Map* in the east trench (692,100) ▸ Apply | Cross to the far bank. | ✅ |
| 9.11 | 🖥 | right-click ▸ *Add Entity ▸ Friendly…* ▸ *Rifleman* ▸ place at (716,44) ▸ *Orders ▸ + Add task ▸ Move* ▸ *Pick Map* on the roof's middle ▸ Apply | Up the ladder, onto the roof. | ✅ after CE-6597 (the roof pick came back at z 0) |
| 9.12 | 🖥 | *Add Entity ▸ Friendly… ▸ Rifleman* ▸ *Place on map* ▸ move over the side dugout's room ▸ **PgDn** ▸ click (600,105) | A man in the buried room (PgDn: the level below). | ✅ (born at −1.1, level −1) — ⚠ nothing on screen shows the chosen level, §2 |
| 9.13 | 🖥 | right-click ▸ *Add Entity ▸ Hostile…* ▸ search *fpv* ▸ *FPV drone* ▸ place at (600,−250) ▸ *Orders ▸ + Add task ▸ Attack* ▸ Target ▸ type *Rifleman 2* ▸ pick ▸ Apply | A Red FPV drone, sent at the man in the dugout. | ✅ (born airborne, 35 m) |
| 9.14 | 🖥 | *File ▸ Save Scenario As…* ▸ `tutorials/tut-9-underground` ▸ Save | The answer key. | ✅ (⚠ the dialog offered the library ROOT, §2) |
| 9.15 | 🎬 | ▶ Preview: the squad goes down into the tunnel, under the river, up into the far trench; the climber goes up the ladder to the roof; the FPV comes in low and into the dugout | Under the river · up the ladder · into the dugout. | see §3 |

## 2. What the walk found

| id | P | what | owner | state |
|---|---|---|---|---|
| CE-6596 | P1 | a ladder placed on a house the author placed stood on its roof (the snap saw only the base terrain; the roof's level was kept) | ui | ✅ fixed (`0b3199a6`) |
| CE-6597 | P1 | a Move destination picked on the roof came back at z 0 — the climber would go to the ground floor | ui | ✅ fixed (`a079e14d`) |
| CE-6598 | P1 | a Tunnel drawn from a trench opens 1.6 m BELOW its boards — nobody can enter it; the squad's Move fails (unreachable) | backend | 📋 [NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Tunnel_End_Opens_Below_The_Trench_Boards.md) |
| CE-6592 | P3 | a house only from *Add Entity ▸ Neutral… ▸ Buildings* (no Buildings row on the Terrain strip) · a locked ladder's menu opens empty · a ladder offered unit items · *Edit Shape* corner drags on a water area misfired (the river became a triangle) · PgDn's chosen level is shown nowhere while placing · a deleted water area's dashed outline stayed drawn · *Save As* offered the library root for a scenario opened from `tutorials/` | ui | 📋 open (added to the row) |

## 3. The answer key — `scenarios/tutorials/tut-9-underground` ⚠

Saved from the editor (*Save Scenario As* `tutorials/tut-9-underground`), copied into git with its `checks.json` (runFor 240).
`scripts/scenario-regression.sh tut-9-underground` at `4ed6d9d1` (729 s wall):

| row | kind | result |
|---|---|---|
| (F1) ≥ 6 of Squad 1 reach the east trench | outcome | ⛔ — the tunnel cannot be entered from the trench ([CE-6598](../../blueprints/Blueprint_Issues_Tracker.md)); the squad's Move ends Failed at 59 s |
| (R1) nobody wades the river | ⭐ realism | ✅ — ⚠ vacuous while nobody moves |
| (F2) Rifleman 1 on the roof's middle | outcome | ✅ 21.25 s (after CE-6596 + CE-6597) |
| (F2b) and above 7.5 m at the end | outcome | ✅ |
| (R2) upright on the ladder | ⭐ realism | ✅ |
| (F3) the FPV hurts the man in the side dugout's room | outcome | ✅ 12.25 s |

⚠ **Verdict: ⚠ — the ladder climb and the FPV into the dugout work; the crossing under the river is blocked by CE-6598 (backend).**
Measured live in Preview: one squad man ordered from the map menu to the far trench is *FailedUnreachable* at once; the tunnel's ends sit at −1.1
inside the trenches' V, the boards at 0.5. ⛔ The scenario is not bent to pass (pits instead of trenches would hide the gap the tutorial found).
**Golden: none** until F1 is green. ⚠ The squad's Move was picked before CE-6597 (z 0); a re-pick would carry the board height — left as walked.

**Re-walk `2026-12-23` (ui, R-4436):** take 9.9 again on the fixed product — the old squad deleted (its menu ▸ Delete ▸ *Delete Infantry Squad 1 and its 9 men*), a new *Infantry Squad* with its men placed in the west trench at (595, 100): all nine men now stand on its boards, one per bay (CE-6604); take 9.10 again — *Move* ▸ *Pick Map* (692, 100), Z typed 0.5 (a 2-D pick carries no height) ▸ Apply; saved. Backend's CE-6598 is in (the tunnel steps up to the boards). `scripts/scenario-regression.sh tut-9-underground` at `820a1bb6`: F1 ⛔ still — the march sends the men OUT over the lip (CE-13017) and they are stranded on the bank; 2 of 9 go through the tunnel. ⇒ [CE-6605](../../blueprints/Blueprint_Issues_Tracker.md) (a user decision: it narrows R-4406). F2, F2b, F3, R1, R2 ✅.

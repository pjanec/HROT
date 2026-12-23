<!--STATUS
state: LIVE
updated: 2026-12-23 (first walk, in progress — ui; CE-13169)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key (not yet)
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
| 9.2 | 🖥 | *Toolbars ▾ ▸ Terrain* ▸ *Water ▾ ▸ Water* ▸ click four corners (630,60) (660,60) (660,140) (630,140) ▸ Enter | A river, thirty metres wide. | ✅ |
| 9.3 | 🖥 | *Earthworks ▾ ▸ Ditch* ▸ (585,100) → (612,100) ▸ Enter; again on the far bank (678,100) → (705,100) | A trench on each bank. | ✅ |
| 9.4 | 🖥 | *Earthworks ▾ ▸ Tunnel* ▸ from inside the west trench (606,100) to inside the east one (684,100) ▸ Enter | A tunnel under the river: its ends open where they meet the trenches. | ✅ |
| 9.5 | 🖥 | *Earthworks ▾ ▸ Underground post (zigzag shaft)* ▸ click (595,128) | An underground post: two storeys down a zigzag shaft. | ✅ |
| 9.6 | 🖥 | right-click the ground ▸ *Add Entity ▸ Neutral…* ▸ *Buildings ▸ House 2f* ▸ *Place on map* ▸ click (700,40) | A house to climb. | ✅ |
| 9.7 | 🖥 | right-click ▸ *Add Entity ▸ Map Graphics…* ▸ *Ladder* ▸ *Place on map* ▸ click the house's east wall (710,44) | A ladder against the wall. | ✅ after CE-6596 (it stood on the roof, then inside the house) — now outside the east wall, on the ground |

## 2. What the walk found

| id | P | what | owner | state |
|---|---|---|---|---|
| CE-6596 | P1 | a ladder placed on a house the author placed stood on its roof (the snap saw only the base terrain; the roof's level was kept) | ui | ✅ fixed (`0b3199a6`) |
| CE-6597 | P1 | a Move destination picked on the roof came back at z 0 — the climber would go to the ground floor | ui | ✅ fixed |
| CE-6592 | P3 | a house only from *Add Entity ▸ Neutral… ▸ Buildings* (no Buildings row on the Terrain strip) · a locked ladder's menu opens empty · a ladder offered unit items | ui | 📋 open (added to the row) |

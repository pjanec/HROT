<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; CE-13177)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R2) and its outline; this file is T13's takes
  - ../../designs/engineering/DESIGN_Bridge_Laying.md — OWNS the assault bridge layer, the LayBridge order and the laid bridge (§12 the model scenario)
  - ../../UX/DESIGN_Rule_Editor_UX.md — OWNS the rule editor: the Order step's settings (§2.4, CE-6609 / CE-6612)
  - ../../UX/DESIGN_Condition_Editor.md — OWNS the friendly conditions: "has finished its orders" (§4, CE-6608)
  - ../../DESIGN_Terrain_Editor_UX.md — OWNS drawing terrain areas (the river; CE-6610) and selecting them (CE-6611)
  - ../../UX/DESIGN_New_Scenario_And_Recipe.md — OWNS New from a recipe (CE-6607)
  - ../../DESIGN_Simulated_User_Input.md — OWNS the /ui/input routes the walk drives
-->
# Tutorial T13 — Bridging

Walked through the editor UI only (`POST /ui/input`, the map menu routes), from the `basic-desert` recipe, editor on `ui`.
⭐ Every take is a gesture a person makes; ⛔ no scenario file is edited and no authoring route is used. Model scenarios:
`bl-assault-crossing` (green at the start: 6/6), `bl-floating-bridge`.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 13.1 | 🖥 | Start ▸ *New scenario…* ▸ *From a recipe* ▸ `basic-desert` ▸ name `tutorials/tut-13-bridging-build` ▸ Create | A new scenario on the desert. | ✅ after CE-6607 (it saved an EMPTY file and stayed named after the recipe — a Save would have overwritten it) |
| 13.2 | 🖥 | *Toolbars ▾ ▸ Terrain* ▸ *Water ▾ ▸ Water* ▸ click four corners (−5,60) (605,60) (605,72) (−5,72) ▸ Enter | A river, twelve metres wide, across the whole map. | ✅ after CE-6610 (the fourth corner closed it as a TRIANGLE, 1.6 m wide at the crossing) |
| 13.3 | 🖥 | right-click the ground ▸ *Add Entity ▸ Friendly…* ▸ search *bridge* ▸ *Assault Bridge Layer* ▸ *Place on map* ▸ click (80,20) | An assault bridge layer: a 26-metre span on its back. | ✅ |
| 13.4 | 🖥 | the layer ▸ *Orders ▸ + Add task* ▸ *Lay bridge* ▸ *Near bank ▸ Pick Map* (80,50) ▸ *Far bank ▸ Pick Map* (80,82) ▸ Apply | Lay the bridge from this bank to that one. | ✅ |
| 13.5 | 🖥 | right-click ▸ *Add Entity ▸ Friendly…* ▸ *Infantry Squad* (with its men) ▸ place at (60,22); again at (100,22) | Two squads wait on the near bank. | ✅ |
| 13.6 | 🖥 | right-click the layer ▸ *Add rule about this unit…* ▸ *More… ▸ Trigger* ▸ *When ▸ Add condition ▸ has finished its orders* ▸ who: *Assault Bridge Layer 1* | When the bridge is laid… | ✅ after CE-6608 (no condition could say it) |
| 13.7 | 🖥 | *Do ▸ + Add step ▸ Order* ▸ *Order: Move* ▸ Target *Infantry Squad 1* ▸ *the order's settings ▸ Location* (72,108); again for *Infantry Squad 2* at (88,108) | …both squads cross. | ✅ after CE-6609 (no field for WHERE) and CE-6612 (the saved scenario then refused to load) |
| 13.8 | 🖥 | *Settings ▸ Title* `Bridge laid` ▸ Apply | Name the rule. | ✅ |
| 13.9 | 🖥 | *File ▸ Save Scenario As…* ▸ `tut-13-bridging` ▸ Save | The answer key. | ✅ (the dialog opened in `tutorials/` — CE-6592 ⑪) |
| 13.10 | 🎬 | ▶ Preview: the layer drives to the near bank and holds while the span goes out (≈ 300 s, fast-forward); the bridge appears; both squads march over the deck to the far bank | Lay the bridge · cross on it. | ✅ live: laid ≈ 310 s, all 18 men on the far bank by 406 s |

## 2. What the walk found

| id | P | what | owner | state |
|---|---|---|---|---|
| CE-6607 | P1 | New from a recipe: the new file was written EMPTY (no header, no terrain) and the editor stayed named after the recipe — a Save would have overwritten the recipe | ui | ✅ fixed (`71138c71`, `d138a4c9`) |
| CE-6608 | P2 | no friendly rule condition could wait for a unit's work — "the bridge is laid" was Expert-only | ui | ✅ fixed (`d06c04c1`): *has finished its orders* |
| CE-6609 | P1 | a rule's *Order* step had no field for the order's own settings — *Move* with nowhere to go | ui | ✅ fixed (`a75a7dd2`) |
| CE-6610 | P1 | a long thin area (the river) closed as a triangle on its fourth corner | ui | ✅ fixed (`0dbf5a7f`) |
| CE-6611 | P2 | a drawn terrain area cannot be picked on the map (inside, edge or corner; 2-D or 3-D) even with the Terrain strip open; the ORBAT tree selects it but offers no Delete | ui | ⏳ open |
| CE-6613 | P2 | a rule made in the editor could not be named by a check (`who: "Bridge laid"` — its title is not its entity name; the verify cast kept its own name copy) | ui | ✅ fixed (`06131d72`, `df60cf48`, `b8e7e14c`) |
| CE-6614 | P1 ⭐ realism | men walk up to 5 m INTO the river while waiting to cross: the ground mesh drops a water cell only when its centre is wet, and the cells are the 10 m height grid's | ui | ⏸ cause measured; the fix moves every water scenario's mesh — asked in [DECISIONS_Ui](../../blueprints/batches/DECISIONS_Ui.md) |
| CE-6612 | P1 | the scenario with that Order step was REFUSED at load (`ArgsRef -1` beside `params`) — my own CE-6609 regression | ui | ✅ fixed (`a9a7957b`) |
| CE-6592 | P3 | the rule's *who* starts blank though it was opened with *Add rule about this unit…* · the *Add a step* picker lists raw names (`Action_AdvanceCursor`, `DemoCounterNodes`) · *Save All (nothing changed)* right after an Apply | ui | ⏳ recorded |

## 3. The answer key — `scenarios/tutorials/tut-13-bridging`

Saved from the editor (*Save Scenario As* `tutorials/tut-13-bridging`), copied into git with its `checks.json` (runFor 520).
`scripts/scenario-regression.sh tut-13-bridging` at `b8e7e14c` (368 s wall, threaded + parallel sim):

| row | kind | result |
|---|---|---|
| (F1) the rule *Bridge laid* fired | outcome | ✅ (after CE-6613) |
| (F2) the layer laid its span | outcome | ✅ |
| (F3) ≥ 8 of Squad 1 on the far bank | outcome | ✅ |
| (F4) ≥ 8 of Squad 2 on the far bank | outcome | ✅ |
| (R1) nobody wades the river | ⭐ realism | ⛔ 351.5 s — Squad 2's men wait inside the river's edge ([CE-6614](../../blueprints/Blueprint_Issues_Tracker.md), asked) |

⏳ **The floating-bridge half** (outline: engineers build a floating bridge; a column crosses) is not walked: its model `bl-floating-bridge` is RED at the start (6 / 7 — Tank 2 never reaches the far bank; 7 / 7 at CE-4693's close) — a regression to chase before that half is built.

⭐ **`2026-12-24` — `tut-13-bridging` PASS 6/6.** R1's real cause was CE-6617 (a wedge slot beside the deck lay in the river and the man waded to it — the march now files him on the lead's trail), not CE-6614's cell size (retracted); R1 is split per squad (men only — the squad unit's marker matched the old pattern).

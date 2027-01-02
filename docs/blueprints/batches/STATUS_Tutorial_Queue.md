<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the NOW section; below it is history
-->
# STATUS — tutorial lane queue

## ⭐⭐⭐ NOW — [CE-13494](NOTE_Coordinator_To_Tutorial_CE13494_Police_Shouts.md) the police shouts *(`2027-01-02` 15:25)*

✅ CE-13491, CE-13492: [note](NOTE_Tutorial_To_Coordinator_Stolen_Car_Search_And_Carjacker_Done.md), smoke 78 / 78.

✅ CE-13472 ⑥: [note](NOTE_Tutorial_To_Coordinator_CE13472_Hurt_Fighter_Done.md), smoke 78 / 78.

✅ CE-13180 (T16): [note](NOTE_Tutorial_To_Coordinator_T16_Done.md).

✅ CE-13472, but for ⑥ (a decision): [note](NOTE_Tutorial_To_Coordinator_CE13472_Police_And_Prisoners_Done.md), smoke 78 / 78.

✅ CE-13466, CE-13467: [note](NOTE_Tutorial_To_Coordinator_Stolen_Car_And_Open_By_Path_Done.md), smoke 78 / 78.

✅ CE-13440, CE-13443: [note](NOTE_Tutorial_To_Coordinator_Debug_Api_Fixed.md), smoke 78 / 78.

Before it:

CE-13436 and the tutorials T89–T97, T103–T105 are done, smoke 78 / 78: [note](NOTE_Tutorial_To_Coordinator_CE13436_And_Tutorials_T89_T105_Done.md). Open: CE-18134. Worth one more run when aero's CE-13434 is in: `lc-showcase-square` (31 / 35 before the merge).

## ⛔ HISTORY — [HANDOFF_Coordinator_To_Tutorial_S6_The_Dog_Buffalo](HANDOFF_Coordinator_To_Tutorial_S6_The_Dog_Buffalo.md): CE-13371, then CE-13352, then CE-13379 *(`2026-12-31` 01:30)*

| # | row | state |
|---|---|---|
| 1 | score the showcase with CE-18119 | ✅ **18 / 21** on `tutorial` 22:39 (merged tree, before ship's brake and aero's jump) |
| 2 | **CE-13369** go round a standing vehicle | ✅ DONE; `ir-dispatch` passes. ⭐ And setting off beside one: straight on until the tail is clear (`ir-incident-medics`: the knock killed the man aboard) |
| 2a | **CE-13371** a vehicle held for good near its stand is on its stand | ✅ BUILT, 604 rails green; its scenarios to run |
| 2b | **CE-18121** two men pick up one casualty | 🟡 written, its rails running |
| 3 | score again | ⭐ **`lc-showcase-square` 20 / 21** at 01:06 (the tree of 00:38, before 2 / 2a / 2b); red: *a casualty is taken aboard an ambulance* |
| 3a | **CE-18120** the monitor's water reaches every burning room of the storey | ✅ DONE; the five fire scenarios pass |
| 4 | finish CE-13352, CE-13398, CE-18128 | ✅ **25 / 25** in the nice city, smoke 77 / 78 ([report](REPORT_Tutorial_Living_City_Showcase.md)) |
| 5 | **CE-13379** a dog attacking people, an escaped buffalo | ✅ DONE, 11 / 11 each, smoke 78 / 78 ([note](NOTE_Tutorial_To_Coordinator_CE13379_Dog_And_Buffalo_Done.md)) |
| 6 | **CE-13425** the animals in the nice city | ✅ DONE, 13 / 13 each, smoke 78 / 78 ([note](NOTE_Tutorial_To_Coordinator_CE13425_Animals_In_The_Nice_City_Done.md)) |
| 7 | **CE-13430** T119 | moved to drone by the coordinator |
| 8 | **CE-18134** `pl-witness` flipped once | 📋 open, it passes; cause unknown |
| 9 | **CE-13343** T114 bulldozers and shells | ✅ DONE, key 15 / 15 |

**Notes sent:** to ship: [the cow nudge](NOTE_Tutorial_To_Ship_The_Cow_Nudge_Now_Applies_To_Parked_Cars.md) (settled here with CE-13369) · [the brake stops for standing men](NOTE_Tutorial_To_Ship_Your_Brake_Stops_For_Standing_Men.md) (✅ fixed by ship 23:47).

**The 22:39 run.** `lc-showcase-square`: *the police report the scene secure* is green at 212.25 s (CE-18119). Red: *no vehicle or man of the services is lost* (212.25 s, `Hospital post strike 2 #1`), *it goes in to its stand*, *a casualty is taken aboard*: all
three are the jump, now at 212 s, the second the ambulances are called in (**aero**, CE-18118). `ir-police-cordon` and `ir-command-handover` pass. `ir-incident-medics` red, 4 rows, 2 of them its known reds (**aero** CE-18118 / **ship** CE-18117, as drone traced).


## ⭐ BATCH 3 (from drone) — T89–T92 · **IN FLIGHT**

Dispatched at `fbda9ba9ad`; drone never started it. Started marker `a551f2fa3`.

| row | design | models | walk |
|---|---|---|---|
| **T89** Pilots and radars | ✅ | ⚠ **3/4** — the drone never climbs back after the warning clears *(noted to `aero`)* | ✅ takes 89.1–89.3 |
| **T90** Damage at sea | ✅ | ✅ **4/4, 25 rows** | ⏳ |
| **T91** Loading, recovering and range | ✅ | ✅ **5/5, 32 rows** | ✅ takes 91.1–91.2 |
| **T92** Rams and crushes | ✅ | ✅ **4/4, 16 rows** | ⏳ |

⭐ **Models: 16 of 17, 73 green rows.**

## ⭐⭐ Built this batch — **three harness gaps found by walking, all fixed**

| | |
|---|---|
| ✅ **CE-18105** *(part)* | the **Home runway** details view publishes — ⛔ it had been NULL, which blocked T91's central lesson |
| ✅ **CE-18110** | a **tool strip** publishes its tiles, its ▾ bar's rect, its open family's rows and **`anyToolArmed`** — built in the BASE class so every strip gains it |
| ⭐ **CE-18109** *(generalised)* | the recipe that beats an ImGui combo: ⛔ do not instrument the popup — ⭐ **publish the row rects the view already computes** |

⇒ ⭐⭐ **T91's chain is walkable end to end**: draw a runway from the Earthworks palette, and the F-16 takes `Runway · 09/27 (900 m)` as home.

## ⏳ Next

1. **T92's walk** *(`bt-range`, the fastest terrain)*, then **T90's** *(`coast`)*.
2. Report batch 3 with its gate table.

## ⚠ Waiting on others — ⛔ never blocking

`aero` (T89's recovery) · `behaviors` (three outcome reds) · `coordinator` (is `hill-attack` right for T105?) · `agg-ui` (T96) · `terrain` (`osm-two-insets-drive`).

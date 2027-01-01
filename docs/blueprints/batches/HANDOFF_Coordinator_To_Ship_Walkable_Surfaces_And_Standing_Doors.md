<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the rows
-->
# HANDOFF — coordinator → ship: CE-13470, CE-13469 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **after CE-16050 — CE-13470 first (small), then CE-13469**. From the user's live look in Unreal; unreal-ig measured each from the wire. Realism first (R-3130).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13470** | GETTING IN / OUT WHILE THE CAR MOVES ([dog attack](batches/NOTE_UnrealIg_To_Coordinator_Dog_Attack_Live.md)): officer 1553 started getting out at 102.19 s while the car drove ~12 m/s (enter crossings kept coming as it drove ~116 m in 10 s), and leaving, the car moved off inside his 5.47 s boarding. ⇒ a door crossing (in or out) starts only when the vehicle STANDS, and the vehicle holds still until every crossing through its doors has ended. ✅ DONE WHEN: a rail (a crossing never starts above 0.3 m/s; the vehicle's speed is 0 during every crossing); rows in `lc-showcase-dog-attack` and `lc-car-doors`; `hv-squad-rear-ramp` / `hv-hmmwv-doors` still green. |
| **CE-13469** | PEOPLE WALK WHERE NOBODY CAN: ① 31 of 196 concertgoers end up ON TOP OF THE PARK TREES (z 14.9–16.2 m) and turn there helplessly ([crowd panic](batches/NOTE_UnrealIg_To_Coordinator_Crowd_Panic_Live.md)); ② a dog chasing a civilian — both go INTO A HOUSE THROUGH A GLAZED WINDOW (low parapet) instead of the door, and the civilian then leaves THROUGH THE ROOM'S WALL ([dog attack](batches/NOTE_UnrealIg_To_Coordinator_Dog_Attack_Live.md)). ⇒ a tree crown is not walkable; a glazed window is not a doorway; no person or animal passes a wall. ✅ DONE WHEN: rails on the walking mesh (no walkable surface on a tree crown; a glazed window is not a link; no path through a wall); `lc-showcase-crowd-panic` — nobody above 2 m off the ground (except on stairs / floors); `lc-showcase-dog-attack` — the chase enters and leaves a house only by a door, nobody crosses a wall; the smoke. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.

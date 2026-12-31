<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h the door crossings (drone's)
  - docs/DESIGN_Player_Join.md — the possessed player and the use key
-->
# HANDOFF — coordinator → terrain: the player's use key boards by the door he stands at — CE-13420 (`2027-01-01`, overnight)

Dispatched at `1f241020c7`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for the crowd-panic showcase and the personal space).
🔒 User: *"a human player's avatar taking a vehicle using 'use' key can enter vehicle via its door."*

| | as it is (measured) | to build |
|---|---|---|
| the menu | `OperatorUse.cs` offers Drive / Board / Man / Get out within `VehicleReach` (`:129`); the seat is chosen by ROLE | the seats served by the door NEAREST him / the one he aims at; the entry labelled by the door (*"Get in (front right)"*); a door whose seats are full ⇒ refused with the reason |
| the crossing | `EmbarkNodes.cs:202` walks him to the chosen seat's door — maybe round the car — then `BoardingDoors.TryEnter` | he crosses THE door he is at (no walk round); the IG plays the clip |
| getting out | `Get out` → `EmbarkedStateSystem` → `TryExit` by his seat's door | unchanged — check it for a possessed man |
| no doors | boards beside the hull | unchanged |

⭐ Gates: rails (possessed at 178's front-right door ⇒ the front-right seat, no walk round; full seats ⇒ refused), a scripted-station scenario (`body.use`), the parallel checks, smoke. ⭐ Neighbours: drone CE-13418 (the door data — ⛔ do not change `BoardingDoors` / `OpeningDto`; ask through me), aero CE-13419. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.

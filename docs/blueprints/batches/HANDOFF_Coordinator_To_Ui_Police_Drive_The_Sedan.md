<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h the doors (the cruiser's lab numbers)
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — the police calls that use the car
-->
# HANDOFF — coordinator → ui: the police drive the sedan, not the Defender — CE-13441 (`2027-01-01`)

Dispatched at `e306386730`. Your scope is FROZEN at that sha. ⭐ Start: **right after CE-13439** (both are the responders' types — do them together if it is cleaner). 🔒 User: *"Can we replace it with the American police car, the sedan? We have fine-tuned the animations for getting in and getting out from this car from both the front seats and the rear seats. It's likely the ideal car for the police in every living city scenario."*

| row | what |
|---|---|
| **CE-13441** | THE POLICE DRIVE THE SEDAN (`Car_PoliceCruiser`, TKB 178), NOT THE DEFENDER (166): 📐 measured — the police station's fleet is `(Car_DefenderPolice, 4)` (`NedTkbCatalog.cs:2809-2810`); only the Defender is registered as the POLICE emergency service (`Emergency(...)`, `:2710`); the cruiser exists with four doors and Unreal's lab numbers (`:2648-2676`, CE-13418) but crews only ONE policeman (seat 0, the driver) — seats 1–3 are the caged back bench. ⇒ ① the cruiser's FRONT PASSENGER seat, crewed by a second policeman (Unreal's lab: the passenger mirrored, front-right door 1), the back bench kept for prisoners; ② it is the police emergency service (beacon, siren, lights — as the Defender's today) and the police station's fleet; ③ every living-city scenario / showcase that places a Defender as the police car uses the cruiser (📐 placed directly: `lc-beacon`, `lc-carpark-ramp`, `lc-underground`, `ir-scene-queries` — keep a Defender only where the scenario tests the Defender itself, and say so); ④ the Defender stays in the catalogue (a rural / gendarmerie car), ⛔ not deleted. Done: rails (the station launches cruisers crewed by two; a patrol of two gets in and out by the front doors, a prisoner by the rear); every changed scenario green with its golden renewed and the cause named; the smoke. |

⭐ Neighbours: drone CE-13433 (the crossing names its vehicle on the wire), ship CE-13421 (doors / ramps code) — ⛔ do not change `BoardingDoors`; the seat and the station fleet are TKB data. ⭐ Rows: [NOTE_Coordinator_To_Ui_What_Others_Do.md](NOTE_Coordinator_To_Ui_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.

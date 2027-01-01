<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the rows
-->
# HANDOFF — coordinator → ship: CE-16034 (`2027-01-01`)

Dispatched at `80eb338216`. Your scope is FROZEN at `80eb338216`; documents that change after it are FYI only. ⭐ Start: **now**. You found it; nobody took it. Look at CE-2351 (behaviors, the same scenario) and close both if it is one cause.

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-16034** | - [ ] **CE-16034** · `RW-S` 📋 **OPEN `2026-12-26` (coordinator → SHIP lane `2027-01-01` 19:15 — ship is idle and found the evidence; take CE-2351 too if it is the same cause; filed by ship from its group run) — `uc-convoy-hit`: THE CARRIER STOPS AND UNLOADS 62 m SHORT OF THE CHARGE.** 5 of 10, identical at `781c8ebda1`. 📐 Live: the APC drives its route at 8 m/s to y 138 (the charge is at y 200), and at 15 to 16 s it stops, its behaviour ends and five of its seven men get out; the Trigger man stands at (641, 170), 32 m ahead. ⇒ ⛔ not a refused route, as the older notes supposed. ⭐ Suspect, NOT measured: the convoy now sees the Trigger man and reacts to him. ⚠ If so it is realistic and the scenario must hide him better (R-3130), not the reaction change. Terrain's bisect window: `67759555..563e8c0c` ([queue](batches/STATUS_Terrain_Queue.md)). · ⭐ `2027-01-01` (ship): now 3 of 10, the same at `28a260fbe5` (before CE-16047) and after CE-13447. 📐 Between 5 s and 20 s the APC goes from 500 to 0 health at the same place (652, 138) and its crew dies aboard; the charge has not gone off, so it is shot (the Insurgent RPG is the suspect; the round was not traced). ⇒ no dismount to judge: CE-13447's way out over a halted carrier's ramp is shown by `hv-squad-rear-ramp`. ✅ **DONE WHEN (`2027-01-01`):** `uc-convoy-hit` green — the carrier drives on to the charge (it does not stop and unload 62 m short), the strike happens where the scenario says; if CE-2351 has the same cause, it closes with it; the smoke. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first. ⭐ Rows: [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md).

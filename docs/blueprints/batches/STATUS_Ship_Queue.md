<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: §1
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Ship_Fighting_Aboard.md — the queue this tracks
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — the design (§10 overrides, §11 as built)
-->
# STATUS — ship, fighting aboard

## 1. Now
Started at `eb00ae44` (`coordinator`). @NOW@

## 2. The queue
| # | row | state | scenario |
|---|---|---|---|
| 1 | CE-13146 scenarios + cues | ✅ built | the twelve below |
| 2 | CE-13147 the Swift's deck · CE-16000 a walk to a place on a moving vehicle | ✅ | `gb-deck-walk` ✅ |
| 3 | CE-3756, 3757, 3758, 3754, 3759 the bus | ✅ | `bus-ride` @RIDE@ · `bus-window-shot` ✅ · `bus-stand-and-sit` ✅ |
| 4 | CE-13148 fire aboard · CE-16001 over the rail · CE-16002 the lead · CE-16003 the paused climb | ✅ | `gb-deck-rifles` ✅ · `gb-two-guns-two-targets` ✅ · `gb-man-overboard` ✅ |
| 5 | CE-13149 `BoatDuel` | @DUEL@ | `gb-duel` @D1@ · `gb-duel-vs-rhib` @D2@ |
| 6 | CE-3761 the passengers react | @PASS@ | `bus-under-fire` @P1@ · `bus-firefight-moving` @P2@ |

## 3. Notes sent / received
- received: `NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md` — the bus is refitted to it
- sent: `NOTE_Ship_To_UnrealIg_Bus_Refitted.md`
- open for the user: `DECISIONS_Ship.md` — the box truck

## 4. Ids allocated
`CE-16000` a walk to a place on a moving vehicle · `CE-16001` over the rail · `CE-16002` the lead on a man standing aboard · `CE-16003` a paused vehicle climbs its own floor

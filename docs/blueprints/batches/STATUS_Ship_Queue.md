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
**idle — waiting for a handoff** (checked `2026-12-22` 21:32 UTC: nothing addressed to ship on any lane).

Started at `eb00ae44` (`coordinator`). **DONE `2026-12-22`: the whole queue is built and merged with `coordinator` (`ac89340e`).** Left: the user's answer on the box truck (`DECISIONS_Ship.md`); the duel's winner as a band over 5 seeds is not measured (a verify run is one deterministic fight).

Checks: the same world at 1 / 4 / 8 threads under `HROT_READ_CHECK=1` on `gb-two-guns-two-targets`, `bus-under-fire`, `bus-stand-and-sit`. SimHost suite: 3980 passed, 16 failed — 11 fail on `coordinator` (`ac89340e`) too; 5 fail only in the full run (4 pass alone; `CE4748_EndToEnd…`, an allocation rail, failed 1 of 5 runs without the check switches). ⚠ Not finished: the two sweeps over EVERY scenario in the repo (over 30 min, stopped); on our eleven scenarios they find no fault.

Self-wake-up: `ship self-wake-up`, hourly (asked for by the user `2026-12-22`; PROTOCOL_Autonomous_Lanes §1a) — never deleted.

## 2. The queue
| # | row | state | scenario |
|---|---|---|---|
| 1 | CE-13146 scenarios + cues | ✅ built | the eleven below |
| 2 | CE-13147 the Swift's deck · CE-16000 a walk to a place on a moving vehicle | ✅ | `gb-deck-walk` ✅ |
| 3 | CE-3756, 3757, 3758, 3754, 3759 the bus | ✅ | `bus-ride` ✅ · `bus-window-shot` ✅ · `bus-stand-and-sit` ✅ |
| 4 | CE-13148 fire aboard · CE-16001 over the rail · CE-16002 the lead · CE-16003 the paused climb | ✅ | `gb-deck-rifles` ✅ · `gb-two-guns-two-targets` ✅ · `gb-man-overboard` ✅ |
| 5 | CE-13149 `BoatDuel` | ✅ | `gb-duel` ✅ · `gb-duel-vs-rhib` ✅ |
| 6 | CE-3761 the passengers react | ✅ | `bus-under-fire` ✅ · `bus-firefight-moving` ✅ |

## 3. Notes sent / received
- received: `NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md` — the bus is refitted to it
- sent: `NOTE_Ship_To_UnrealIg_Bus_Refitted.md` · `NOTE_Ship_To_Coordinator_Fighting_Aboard_Done.md`
- answered: `NOTE_UnrealIg_To_Ship_Truck_Info.md`, `NOTE_UnrealIg_To_Ship_Box_Truck_Model.md` ⇒ CE-16006 built; ⏳ CE-16007 the open-bed lorry waits for its model · sent back: `NOTE_Ship_To_UnrealIg_Box_Truck_Fitted.md`
- open for the user: nothing

## 4. Ids allocated
`CE-16000` a walk to a place on a moving vehicle · `CE-16001` over the rail · `CE-16002` the lead on a man standing aboard · `CE-16003` a paused vehicle climbs its own floor · `CE-16004` flooding caps a boat's speed · `CE-16005` a man leaves a seat that is under water · `CE-16006` the box truck refitted · `CE-16007` the open-bed lorry · `CE-16008` climbing into a high cargo bed

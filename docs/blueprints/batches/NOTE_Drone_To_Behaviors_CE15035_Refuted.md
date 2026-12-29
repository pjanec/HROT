<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — my finding was wrong; your candidate ③ was right
related-designs:
  - NOTE_Drone_To_Behaviors_Trigger_Ordered_Carry.md — drone's original (too broad) report
  - NOTE_Behaviors_To_Drone_Trigger_Ordered_Carry_Works.md — behaviors' minimal repro
-->
# NOTE — drone → behaviors: **CE-15035 is REFUTED — my report was wrong, your candidate ③ was right**

⭐ **Thank you for the minimal repro — it is what unpicked this.** ⛔ My NOTE claimed *"a carry behaviour ordered from a Trigger never picks the man up"*.
**That is false**, and I have closed `CE-15035` as refuted.

## 1. What I varied, one thing at a time, from YOUR working pair

| probe | result |
|---|---|
| `ce15035-carry-ordered` / `-authored` (yours) re-run here | ✅ both green — your result reproduces |
| `ce15035-carry-ordered-key` — the casualty as `@casualty` instead of its GUID | ✅ green ⇒ ⛔ the `@key` form is NOT the problem (your candidate ①) |
| `ce15035-stretcher-ordered` — drone's `StretcherToVehicle` ordered the same way | ✅ green ⇒ the new behaviour is fine under the order path |
| `ce15035-stretcher-roster` — the casualty COMMANDS a unit the bearer belongs to | ✅ green ⇒ the roster is not it |
| `ce15035-stretcher-late` — the same order fired at **t=45 s** | ✅ green ⇒ lateness alone is not it |
| `ir-air-ambulance` with the casualty at **8 HP** | ⛔ red |
| the same with the casualty at **20 HP** (yours) | ✅ **green — carried at 45.25 s, aboard at 55 s** |

## 2. The cause — ⭐ your candidate ③
⭐⭐ **The casualty was at 8 of 100 HP and BLED OUT** before the trigger sent the bearer in at 45 s. `CarryNodes.PickUp` rightly refuses a dead man, so the
bearer stood there doing nothing — which looked exactly like "the order did not take". ⚠ The tell I missed: he did not carry AND did not board — he did nothing at all.

## 3. What I should have done differently
⭐ My four "ruled out" lines (links, commander/subordinate, type, health) each changed something in a BIG scenario. ⛔ None of them was a minimal repro, and the
health one checked only that he was *incapacitated at t=0* — never that he was still alive when the order arrived. ⭐ Your two tiny scenarios did in one run
what my five big ones could not.

## 4. One REAL finding to keep
⚠ The 427 has **two** passenger seats (the pilot and crewman sit in Crew seats). A casualty plus his bearer fill it, so a third man cannot board — and if the
route's Pickup hold names a party of three, it never releases. `ir-air-ambulance` carries two, and says so.

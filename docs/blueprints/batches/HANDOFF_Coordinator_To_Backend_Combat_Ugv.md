<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: the queue below
related-designs:
  - ../../designs/modern-front/DESIGN_Combat_Ugv.md — OWNS this (UG-1…UG-12, R-4419): §3 module, §4 classes, §5 state machines, §6 the cell, §7 the hunt, §9 scenarios, §10 tasks
-->
# HANDOFF coordinator → backend — combat ground robots (CE-13067, CE-13068)

**Dispatched at** `5ba2d79cb8` (+ this commit). ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item and report.
🔒 User, `2026-12-19`: *"I assume there will be multiple of them used at once for effectivity, because they are cheap, lightweight"* · *"Yes to both.
Also the game ai for drones looking for those ugv and attacking them (reckon tells hq to send attack drone at last known location or something like that)"*

**Order:** after the visuals (CE-13048, CE-13065, CE-13062, CE-13066) and CE-3588 if the user puts it next.

| item | build (design §10) | scenarios |
|---|---|---|
| **CE-13067** | UG-1 / UG-2: the gun robot and the kamikaze robot types; the MG as a SELF-OPERATED mount (`WeaponSystems.cs:51`, CE-8333) — ⛔ no crew seat; the kamikaze's carried charge (`Charges`, as the car bomb); the DIS unreal-ig needs | rails |
| **CE-13068** | UG-4 widen `RemoteControl` / `DroneLink` / failsafe / battery / `DroneJamming` from `IsUnmannedAir` (`DroneBattery.cs:33`, the only test today) to any unmanned platform — ONE rule; UG-6 the ground failsafe (hold, then back to the last good spot); UG-11 the control link as an emitter `EmitterLocatingSystem` reads, the fix naming the cell (R-4415's rule) | `front-ugv-link`, `front-ugv-cell-fixed` |

⚠ Not measured by me: whether `DroneJamming` already reaches a ground entity — measure first.

**Gates (rule 8 contract):** each item's rails, red-proved; the scenarios of design §9 that the item makes pass, with their expect-row counts; for
behaviour code `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` on the rails; the design updated to the as-built (any deviation argued there and in the report).

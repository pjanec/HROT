<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the queue table
-->
# STATUS — ship lane queue (`2026-12-31`)

## ⭐ S6 — ship's two rows (`HANDOFF_Coordinator_To_Ship_S6_Noticing`)

| row | state |
|---|---|
| ✅ **CE-13372 — NOTICING, the civilians' side** | **DONE** `7d38518b0e`. `WitnessCall.Crash` → a `Cue` byte; the SEEN arm on `EmergencyDispatch.WoundedHeNoticed`; ⭐⭐ **and a door from ROUTINE** — `RememberBlast` had FOUR call sites, all ALARMED, so a calm civilian never entered the pipeline (red-proved). Rails + `pl-witness-sees` **5/5**; **60/60** civilian+dispatch; parallel **60/60**; `pl-witness` (the HEARD cue) still passes |
| ⏳ **CE-13373 — NOTICING, the HQ's side** | **BLOCKED**: the handoff says it waits for **tutorial's CE-13371**, which is still `🟡 BUILDING (tutorial)` (`who-has.sh`). ⛔ Ship has NOT claimed it and will not start it |

## ⭐ The incident finish (`PLAN_Coordinator_Incident_Finish`)
| | |
|---|---|
| ✅ **CE-18117** — brake for a vehicle standing ahead | **DONE**, red-proved, and repaired after tutorial found it braked for standing MEN and measured the gap to the other's centre. **255/255** |
| 🔴 **`WreckAhead` out of the run** | **premise measured FALSE, reverted** — that branch does `Stop` **AND `Advance(ref s, Next(leg))`**: it ENDS THE LEG, which a speed cap cannot. Ship's lean: **A, leave it in**. ⏳ waiting on the coordinator's A/B |

## ✅ SMOKE after `CE-13372` (R-4443) — `artifacts/smoke-ce13372`, `2026-12-31 03:31`
**76 / 78 PASS**, wall ~50 min. ⭐ The two reds are **the SAME two as before the change, unchanged**: `bc-room-clear` 4/5 (no vehicles in it ⇒ not
ship's brake; reported) · `gw-fire-out` 2/4 (backend's window duel; they are measuring it). ⛔ **Nothing new went red** — every living-city scenario
passed, which is what ship's `CivilianBehavior` change put at risk.

## ⏸ Ship is **IDLE** — both queues are done or blocked
⭐ Waiting on: tutorial's `CE-13371` (for `CE-13373`) · the coordinator's A/B on `WreckAhead`.
⭐ Reported and not ship's: `bc-room-clear` 5/5→4/5 (not the brake — no vehicles in it) · `gw-fire-out` 4/4→2/4 (backend's window duel).
⛔ Not ship's: `CE-18116` / `CE-13369` / the showcase (tutorial) · `CE-18118` / `CE-13370` (aero) · closing `CE-13364` (drone) · ⛔⛔ submarines (no lane).

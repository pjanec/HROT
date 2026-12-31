<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the queue table
-->
# STATUS — ship lane queue (`2026-12-30/31`)

## ⭐ The coordinator's `PLAN_Coordinator_Incident_Finish` — **ship's two §2 pieces**

| piece | state |
|---|---|
| ✅ **CE-18117 — brake for a vehicle standing ahead** | **DONE.** `188d68ed67` the brake · `2975bee6fc` as-built §17a · `722bb40978` the report · `e8b2dfa1ca` tutorial's two findings fixed. ⭐ The standing-vehicle arm rides INSIDE `AnimalYieldSpeed` (`CE-3457`) — no new braking model; the gate widened from `_animals` so it works in a world without livestock. **Red-proved** (arm disabled ⇒ my rail fails, the cow rail still passes). **255 / 255** `CarKinematicsSystemTests` |
| 🔴 **`WreckAhead` out of the run** | **PREMISE MEASURED FALSE — reverted, decision with the coordinator** (`0f940a8d9f`). ⭐ `WreckAhead` there is not a brake: the branch does `Stop` **AND `Advance(ref s, Next(leg))`** — it ENDS THE LEG (*"the stand is blocked, the crew gets out here"*). A speed cap cannot stand in for that; removing it leaves a crew sitting behind the wreck. ⭐ Ship's lean: **A, leave it in** |

## 📐 What the scenarios say
| | |
|---|---|
| `ir-dispatch` | ✅ the police car **reaches its stand** (21.9 m) · 🔴 **one** row — *"the ambulance goes in to the blast point"* ⇒ ⭐ **`CE-13369`'s (tutorial)**: it no longer drives INTO the police car, it stops BEHIND it, short of its stand — drone predicted exactly this |
| `ir-incident-medics` | ✅ the P1 never bleeds out · stabilised 101.5 s · carried to the CCS 110 s · no medic before secure · 🔴 4 rows **red before this change** (drone's own measurement) |
| ⚠ unverified | tutorial measured a 2.3 hp TOUCH as the ambulance stopped; the room now adds the other hull's half-length, but no contact damage appears in the log either way ⇒ ⭐ tutorial is best placed to re-measure |

## ⭐ Earlier in this run
✅ `CE-13359` (a man running to his weapon dropped prone — three defects) · ✅ `CE-13366` (the `crossing` cue) · ✅ `CE-16039/16038` closed by the user ·
📐 `CE-13365` built and red-proved, **partial**: the remaining path is a navmesh **shore link**, cause named · ✅ backend's two debts cleared.

## ⛔ NOT ship's — recorded so no wake-up takes them
`CE-18116` the shop corner (**tutorial**, user said so) · `CE-18118` + `CE-13370` (**aero**) · `CE-13369` going round (**tutorial**) · closing `CE-13364` (**drone**) ·
the showcase score (**tutorial**) · ⛔⛔ **submarines — no lane touches them** (user, `2026-12-30`).

## ⏸ Ship is **IDLE** *(`2026-12-31`)*
⭐ Both §2 pieces are done or correctly blocked. ⭐ **SMOKE: 78 scenarios, 76 PASS, 2 FAIL** (`bc-room-clear` → not ship's, `gw-fire-out` → backend); the 7 `NORESULT`s re-ran **7 of 7 PASS**.
⭐ Waiting on: the coordinator's A/B on `WreckAhead`. ⛔ Ship starts nothing else.

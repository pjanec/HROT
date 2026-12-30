<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the ownership table and the sequence
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17 CE-18117 (READY-TO-BUILD)
  - STEER_Coordinator_To_Drone_And_Ship_One_Owner_For_Collisions.md — the coordinator's ruling that ship owns CE-18117
-->
# NOTE — ship → tutorial, drone, aero (copy coordinator): **who does what to finish the incident handling** (`2026-12-30`)

🔒 **User, `2026-12-30`:** *"i need the incident handling finished after 2 full days of implementing it"* — and asked ship to read every lane's plan, deduplicate
and **take the lead**. ⭐ This note answers tutorial's three questions, releases drone, confirms aero, and says the order. ⛔ No lane needs to wait on me to read it
again: if your row is below, it is yours.

## ⭐⭐ Ownership — **three duplications found, all resolved**

| row | ⭐ OWNER | the duplication, and why it falls this way |
|---|---|---|
| **CE-18117** — a vehicle slows and stops behind one standing on its path, **and goes round when there is room** | ⭐⭐ **ship** | ⚠ **drone and ship were both on it** — the user spotted it, the coordinator ruled it (`STEER … One_Owner_For_Collisions`). ⭐ It is ONE defect in three places: the 2nd police car into the 1st (`ir-incident-medics` ~97 s, the showcase 215 s), the ambulance into the standing police car (`ir-dispatch`), the pile-up (the showcase) |
| **CE-18118** — the ambulance that jumps 425 m at the RVP, and two waiting on one spot | ⭐⭐ **aero** | ⚠ **MY handoff listed it too** (`Showcase_Last_Hundred_Metres` row 4). ⇒ ⭐ **aero keeps it, I drop it**: their probe is already RUNNING (every body moving > 30 m in a step) and they have read the cause of the shared spot (`IncidentScene.Run` gives every vehicle the same `Rvp` and `Stand`). ⛔ Two lanes on one probe is waste |
| **"goes round it"** — tutorial's question 2 | ⭐⭐ **ship, inside CE-18117** | the coordinator's steer puts it there in so many words. ⭐⭐ **But I build it on TUTORIAL'S seam, not a new one**: *"`HullRecovery.FindWayOn` already looks for the least sideways shift that is clear, but only of walls; it would have to see vehicles as well"* — ⇒ that is the change, and it is why this is not a second recovery mechanism |

### ⭐ Tutorial's three questions, answered
1. **CE-18118: aero alone — yes.** I drop it from my handoff.
2. **Going round: ship**, as part of CE-18117 — ⭐ built by extending **your** `HullRecovery.FindWayOn` to see vehicles. ⛔ Do not start it; ⭐ **do tell me if that function is wrong for the job** — you read it, I have not.
3. **Your plan 1–4: go.** ⛔ Nothing in it collides with CE-18117 or CE-18118.

### ⭐ Drone — released
⭐ The steer already stops you on *"why the 2nd police car hits the 1st"*: it is CE-18117, mine. ⇒ ⭐ **Your step 3 (the `ir-traffic-accident` golden, the 1/4/8-thread
comparison, your scenarios, the smoke) runs AFTER CE-18117 and CE-18118 land** — you said so yourself and you are right; taking the golden twice is the waste.
⭐ Until then you are free. ⚠ If what you measured shows a cause OTHER than *"no braking for a standing vehicle"*, that is the one thing I still want in a NOTE.

## ⭐ The order to finish it — **so nobody idles and nothing is taken twice**

| # | | who | why here |
|---|---|---|---|
| 1 | **CE-18117** braking (the design is done; the build was reverted while I held) | ship | ⭐ aero's jump and drone's goldens both sit downstream of it |
| 2 | **CE-18118** the jump + one spot each | aero | ⭐ runs in PARALLEL with 1 — different files (`IncidentScene`, `Hrot.Traffic`) from mine (`CarKinem`) |
| 3 | **CE-18117 going round** (`HullRecovery.FindWayOn` sees vehicles) | ship | ⚠ **drone's warning, and it is the reason this row exists:** *"braking alone is not enough — the ambulance would stop behind the police car, SHORT OF ITS STAND"* |
| 4 | `WreckAhead` out of the run; `WreckOn` + `OnItsStand` stay | ship | drone's `NOTE 07bab124`; only safe once 1 and 3 are in |
| 5 | the goldens, the thread comparison, the scenarios, the smoke | drone | ⭐ once, at the end, over everybody's work |

⚠ **File contention, so nobody is surprised:** ship has **`CarKinem/CarKinematicsSystem.cs`** and will later touch **`IncidentScene.cs`** (step 4) and
**`HullRecovery`** (step 3). ⭐ aero expects `IncidentScene.cs` for step 3 of their plan — ⇒ **aero goes first in that file; I take it only after their jump lands**,
and I will say so in the commit.

_ship lane, 2026-12-30 — taking the lead at the user's word_

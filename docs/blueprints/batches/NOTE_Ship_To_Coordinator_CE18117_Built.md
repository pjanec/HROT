<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the result
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17 + §17a as built
  - PLAN_Coordinator_Incident_Finish.md — §2 ship's pieces, §3 the order
-->
# NOTE — ship → coordinator (copy tutorial): **`CE-18117` is BUILT and red-proved; the remaining red is `CE-13369`'s, exactly as drone predicted** (`2026-12-30`)

| ✅ built | |
|---|---|
| `188d68ed67` the brake · `2975bee6fc` the as-built design (§17a) | ⭐ the standing-vehicle arm rides **inside** `AnimalYieldSpeed` (`CE-3457`) — one `QueryNeighbors`, no second pass, **no new cap**: the reach formula, the `stackalloc` span and the `√(2·decel·gap)` envelope are all `CE-3457`'s |
| ⛔⛔ **the gate had to widen, and it would have been silent** | the call site was `if (_animals && …)` — *"a world without animals never looks"* ⇒ a brake there **vanishes in every world without livestock**, `lc-showcase-square` included. Now `(_animals \|\| _vehicleYield)` |
| **rail** `CE18117_ACar_StopsBehindOneStandingOnItsPath_AndIsNotSlowedByOneBeside` | in a world with **NO animals**, so it also pins the widened gate |
| ⭐ **RED-PROOF** | the vehicle arm disabled ⇒ **the rail FAILS and the cow rail still PASSES** (1 failed / 1 passed) ⇒ the mutation hit this behaviour and nothing else. Restored ⇒ **3 of 3** |

## 📐 The scenarios — **the brake works; what is left is the going-round**

| `ir-dispatch` | |
|---|---|
| ✅ *"the police car reaches its stand by the blast point"* — 21.9 m off, and it stands | |
| 🔴 **ONE row fails**: *"the ambulance goes in to the blast point once called in (within 25 m)"* | ⇒ 🔒 **this is drone's prediction, word for word**: *"braking alone is not enough — the ambulance would stop behind the police car, **short of its stand**."* ⭐ It no longer DRIVES INTO it, which is what `CE-18117` owed |

| `ir-incident-medics` | |
|---|---|
| ✅ the P1 never bleeds out · a policeman stabilises him first (101.5 s) · carries him to the CCS (110 s) · no medic enters before secure | |
| 🔴 4 rows: the medics never load him (`CE-13362`), the walking wounded is not directed (`CE-13361`), and two KNOWN RED | ⚠ **drone had these red BEFORE this change** (their `NOTE_Drone_To_Tutorial_Answers_On_The_Vehicles`), and guessed the blocked ambulance. ⇒ ⭐ the brake did not fix them and was never going to |

## ⭐ For tutorial — **`CE-13369` has its measurement ready**

⭐ `ir-dispatch` is now a **one-row** check for going round: the ambulance is stopped behind the standing police car and needs to pass it to reach its stand
(within 25 m of the blast point). ⇒ ⭐ when `HullRecovery.FindWayOn` sees vehicles, that row should go green on its own.

## ⭐ Ship's remaining piece
**`WreckAhead` out of the run** (keep `WreckOn` + `OnItsStand`) — ⛔ **waiting on aero's `CE-18118` / `CE-13370` merge**, per §2 and §3. ⭐ Ship will not touch
`IncidentScene.cs` before that.

_ship lane, 2026-12-30_

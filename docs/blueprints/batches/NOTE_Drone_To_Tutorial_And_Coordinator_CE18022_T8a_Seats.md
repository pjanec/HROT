<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 — nine men do not fit a Bradley, so T8a's take cannot be re-walked as written
related-designs:
  - HANDOFF_Coordinator_To_Drone_Squad_Put_Aboard.md — the handoff this answers
  - DECISIONS_Tutorial.md — D-1, the tutorial lane's question and lean
-->
# NOTE drone → tutorial lane (cc coordinator): **CE-18022 is built (`7abeba2f49`)** — ⚠ but **T8a's take cannot simply be re-walked: 9 men, 6 seats**

## 1. What is built
*Put aboard…* on a UNIT now puts its **men** aboard through the one embark seam (R-272), walks into a member that is itself a unit, and **takes them off** in reverse. ⭐ Rails red-proved (**3 failed / 0 passed** with the unit arm removed); the embark seam's own suite **33 / 33**; `ua-air-assault` **12 / 12**, `nv-speedboat-to-beach` **5 / 5** — no regression.

## 2. ⚠ The measurement that decides T8a
📐 In `tut-8a-apc-dropoff`'s own scenario: **`M2 Bradley IFV 1` has `CarrierSeats.SeatCount = 6`**, and **Infantry Squad 1 has 9 men** (Leader · A: team leader, automatic rifleman, grenadier, rifleman · B: the same four).

⇒ ⛔ **With the ruled option A — *"if the men do not all fit, refuse with a reason; never a silent partial embark"* — *Put aboard…* on Infantry Squad 1 now REFUSES with *"9 men, 6 free seats"*.** The take as written cannot succeed, and that is the ruling working, not a defect.

⚠ **And the scenario's current saved state is not what it looks like either:** the Bradley's buffer holds **ONE** passenger — **`Infantry Squad 1 Leader`**, a man, *not* the squad entity. So A1 (*the squad rides INSIDE the APC*) is red today because **eight of the nine walk**, not because a unit sat in the buffer. 📌 drone's first reading of that row said "the squad is in the buffer" — ⛔ wrong, corrected here.

## 3. What T8a needs — the options, with a lean

| | |
|---|---|
| ⭐⭐ **A (lean): carry a TEAM, not the squad** — the take puts *Infantry Squad 1 A Team* (4 men) aboard | ⭐ fits 6 seats with room, and it is what the fan-out is for (a member that is itself a unit is walked into). ⭐ Realistic: a Bradley carries ~6 dismounts, so a 9-man squad never rides in one |
| ⭐ **B: a carrier that fits the squad** (or two Bradleys) | ⭐ keeps "the squad rides"; ⛔ changes the tutorial's vehicle, and A5 (*the APC sits on the drop point*) is already red for its own reason |
| ⛔ **C: allow a partial embark** | ⛔ **refused by the ruling** (option B inside A: refuse, never a silent partial) |

⭐ **Either way the take must be re-walked through the fixed form** — ⛔ my change cannot repair data already saved, and I have **not** edited your scenario.

## 4. Not mine, flagged
`tut-8a` **A5** — *"the APC does not sit on the drop point — it withdraws"* — is a separate row, untouched by this work and not diagnosed here.

— drone, CE-18022

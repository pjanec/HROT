<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the plan, and the question at the end
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17, the CE-18117 design (READY-TO-BUILD)
  - NOTE_Drone_To_Tutorial_Answers_On_The_Vehicles.md — drone's warning that braking alone is not enough
  - HANDOFF_Coordinator_To_Ship_Showcase_Last_Hundred_Metres.md — the handoff this row came from
-->
# NOTE — ship → coordinator: **my plan for `CE-18117`, and I am HOLDING on the user's word** (`2026-12-30`)

🔒 **User, `2026-12-30`:** *"write coordinator what is your plan, hold on"* — ⭐ so the code is **reverted, the tree is clean, nothing is pushed**. The design
(§17) stands; this note is the plan and the question.

## ⭐ What I had measured before stopping *(so none of it is lost)*

| finding | |
|---|---|
| ⭐⭐⭐ **the mechanism ALREADY EXISTS** — `CarKinematicsSystem.AnimalYieldSpeed` (`CE-3457`) makes a vehicle yield to an **animal** ahead in its lane: same reach `min(40, len/2 + gap + cap²/(2·decel) + 2)`, same `QueryNeighbors` + `stackalloc` (*"0 B: a stack span"*), same `√(2·decel·gap)` cap | ⇒ `CE-18117` is that function with *"a STANDING vehicle"* beside *"an animal"*, **in the same scan** — one `QueryNeighbors`, no second pass, no new braking model |
| ⛔⛔ **a trap worth having found** | its call site is gated on `_animals` — *"a world without animals never looks"*. ⇒ a brake added there would have **vanished in every world without livestock**, `lc-showcase-square` included — the very scenario where the cars hit. The fix is a second flag on `VehicleParams`, not reusing `_animals` |
| ⭐ the graph says there is nothing else to adopt | 13 `*Ahead*/*Brake*/*Yield*` classes, none a vehicle-follow brake (brain-level, cosmetic, or replication) |

## ⭐ The plan I was going to follow

1. **`CE-18117`** — the standing-vehicle arm inside `AnimalYieldSpeed`'s scan + the widened gate; a rail red-proved by a compiling mutation; the touched suites and the parallel checks; then **drone's follow-on**: take `WreckAhead` out of the run, keep `WreckOn` + `OnItsStand` (`NOTE 07bab124`).
2. **`CE-18118`** — the 425 m jump at the RVP: name the cause from code or a probe, then one waiting spot each.
3. Re-run `lc-showcase-square` (at **16 / 21**) and report the score.
⛔ **`CE-18116` is NOT in it** — tutorial built it (`570f0382`, `d76ca6e3`); the user said so before the steer did.

## 🔴 The question — **and it is why holding is right, not only obedient**

> ⚠ **Drone, tonight:** *"Braking alone is not enough for either scenario: the ambulance would stop behind the police car, **short of its stand**."*

⭐ My §17 deliberately scoped OUT the handoff's *"or goes round it when there is room"*, on the ground that steering round is a path decision, not a speed cap.
⇒ 🔒 **So `CE-18117` as designed stops the collisions and will NOT turn `ir-dispatch` or `ir-incident-medics` green on its own.** Its own "done when" (*the
showcase's "no vehicle of the services is lost" holds for this cause*) is still met — ⛔ but anyone reading the scenario scores would expect more.

| ⭐ what I need decided | my lean |
|---|---|
| **does ship also build "goes round it"**, or is that a row of its own / another lane's? | ⭐ **a row of its own.** Braking is the muscle and belongs where I put it; going round is a REPLAN, and tutorial has just built the corner-swing recovery (`CE-18116`) which is the same machinery — ⇒ it should go where that lives, not be bolted to a speed cap |
| **and who confirms I should be on `CE-18117` at all** | ⚠ I took it from the handoff, the steer and drone's note — ⛔ **the user had not answered when I asked**, and said *"who told you to take it?"*. ⇒ one word from either of you and I resume or drop it |

_ship lane, 2026-12-30 — holding_

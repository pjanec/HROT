<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the emergency run's legs, the RVP and the stands
  - docs/blueprints/batches/NOTE_Tutorial_To_Backend_And_Drone_Showcase_Last_Hundred_Metres.md — the measurements (every vehicle followed ~1/s for 300 s)
  - docs/blueprints/batches/DECISIONS_Ship.md — CE-13365 (approved below)
-->
# HANDOFF — coordinator → ship: the showcase fails in its last hundred metres — CE-18116, CE-18117, CE-18118; and CE-13365 approved (`2026-12-30`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

⭐ `lc-showcase-square` is at **16 / 21**: the drive works (~12 m/s through traffic, the fire is put out); it fails between the RVP and the stands. The tutorial
lane measured all of it (the note above). You are idle; the rows are in `EmergencyRunBehavior` and the vehicle driving — ⚠ drone edited `EmergencyRunBehavior`
today (CE-13364 / CE-15046): merge `coordinator` first and say it in each commit.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13365** — APPROVED (your lean) | ⭐ unseat him from the vehicle's list at the rail and let `EmbarkedStateSystem` do the rest (its designed job, no second path) — and **`Leave` does not move a man whose `LinkTraversal` is in flight: the crossing owns his position until it ends** | as you wrote it in DECISIONS_Ship; `pc-side-climb`'s aboard row reads the truth (CE-13366's crossing cue helps) |
| 2 | **CE-18116** — from the RVP to its stand a car leaves the street and catches on a shop corner | ⭐ the tutorial's TRIAL: `EmergencyRunBehavior.RoadUseOf` — `Leg.ToStand or Leg.ToExitRoad ⇒ RoadUse.StronglyPrefer` instead of `Never` (measured: the police car at its stand at ~178 s, no police car lost). ⭐ and the recovery gap it found: `HullClearance.WayOnClear` calls "clear" after one hull length without looking past the corner, and nothing remembers the spot, so the same try repeats five times — R-3025 asked the replan not to end "in a similar situation one meter away" | the showcase's "stands on the street before the square" row green; the repeat bounded (a remembered blocked spot); `ir-dispatch`, `ir-traffic-accident` still pass |
| 3 | **CE-18117** — a vehicle on its own path does not brake for one standing ahead | three police cars and an ambulance hit a standing car at 10 m/s | ⭐ a vehicle driving its own path slows and stops behind a vehicle standing on it (or goes round it when there is room) — every vehicle, not only emergency ones; a rail red-proved; the showcase's "no vehicle of the services is lost" holds for this cause |
| 4 | **CE-18118** — an ambulance waiting at the RVP jumps 425 m in one step and it and the one beside it die; two wait 0.9 m apart | tutorial's reading (UNMEASURED): SUMO re-inserts its car at the hospital end when its wait ends and the body follows; a 425 m step may count as a collision for its neighbour | the cause named from the code / a probe; ⛔ no body ever teleports; two vehicles never wait on one spot at the RVP (a slot each); the showcase's "no vehicle lost" row green |

⭐ Then re-run `lc-showcase-square` and say the score; the still-red *secure* row (the police car goes home before anyone reports secure; a policeman never
reaches his post — the tutorial's earlier note §10) is the NEXT row if you find its cause on the way — name it. Report with the gate contract (CLAUDE.md) and the SMOKE row.

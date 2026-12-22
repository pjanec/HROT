<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/underground/PLAN_Buried_And_Moving_Buildings.md — §2 OWNS each task's success conditions (stage D CE-3613…CE-3618, C6 CE-3610), §3 the scenarios and their rows
  - docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.6 the shaft, the lift links and the AI; §7.10 moving walls and men; §7.7 a destroyed frame; §7.4b the per-template navmesh
  - docs/designs/naval/DESIGN_Fighting_Aboard.md — §11 the ship lane's as-built of walking to a place on a moving vehicle (CE-16000) — reuse it
-->
# HANDOFF coordinator → terrain — the LIFTS (stage D of the moving buildings) and a destroyed frame

**Dispatched at `b0700b1e81` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"aero lane and terrain lane seems to be idle, what can we give them?"* · *"Dispatch both"*. Backend is busy; these rows were backend's — the cross-lane move is the user's.

⭐ Scenarios FIRST where an item has one (R-4277): written before the code, red until it lands; DONE = `scripts/scenario-regression.sh <name>` passes;
realism rows strict, outcome rows bands (R-3130). Cross-lane code you change: say it in the commit. **Report**: the gate contract (CLAUDE.md rule 8),
the scenarios' results, the ids you allocated (your own block), the as-built folded into the owning design.

| # | item | done when |
|---|---|---|
| **1** | **CE-3618 (D6) — the scenarios FIRST**: `mb-lift-ride`, `mb-lift-safety`, `mb-train` (PLAN §3 rows) | committed, red for the right reason |
| **2** | **CE-3613 (D1) — `TrackMotionSystem`**: vertical and path tracks, stops at floor heights, calls served in order; the track moves its own entity (a framed car) | PLAN §2's conditions |
| **3** | **CE-3614 (D2)** — doors close only when the doorway is clear; the car leaves only with both doors shut; the swept path clear | PLAN §2; `mb-lift-safety` |
| **4** | **CE-3615 (D3)** — lift links in the bake between every pair of stops (flag `Lift`), for men and for vehicles that fit | PLAN §2 |
| **5** | **CE-3616 (D4) — the ride step** on a `Lift` link: call, wait for the doors, walk in, wait for the stop, walk out — ⚠ behaviour code: build it and ask **behaviors to review** the step (a NOTE) | `mb-lift-ride` |
| **6** | **CE-3617 (D5)** — the tunnel train: coupled cars, walking from car to car | `mb-train` |
| **7** | **CE-3610 (C6)** — depenetration after the carry; a destroyed frame (its `Aboard` riders fall, seated ones as today); items, bodies and grenades aboard | PLAN §2's conditions |

⭐ The ship lane built walking to a place on a moving vehicle (Fighting_Aboard §11, CE-16000) and the frame check cues — reuse them, do not rebuild.

<!--STATUS
state: WITHDRAWN
superseded-by: backend builds it (user, `2026-12-12`: "goo build it") — see the design's AS BUILT
updated: 2026-12-12
current-answer: the whole file — a dispatch pointer to designs/behaviours/DESIGN_Prone_Clearance.md
stale-below: nothing
related-designs:
  - ../../designs/behaviours/DESIGN_Prone_Clearance.md — OWNS the design (PC-1…PC-12, the rails and the four feature scenarios)
-->

> ⛔ **WITHDRAWN `2026-12-12` before it was started — the user asked backend to build it ("goo build it"). Nothing for behaviors to do; the cross-lane files are named in the commits.**

> ⛔ **WITHDRAWN `2026-12-12` before it was started — the user asked backend to build it ("goo build it"). Nothing for behaviors to do; the cross-lane files are named in the commits.**

# HANDOFF backend → behaviors — PRONE CLEARANCE on the muscle (CE-3568, R-3126)

**Dispatched at `8f4710498b`** (backend, plus this file's commit). Your scope is FROZEN at that sha; later documents are FYI — one that invalidates an item ⇒ stop that item and report it.

🔒 User, `2026-12-12`: *"when they go prone, they are so close to the wall, that when they lie down, their belly is where they had their legs before, and the body
is peeking out of the wall on the other side"* · *"measure whatever the pushback and the turn, they look like a good solution. The muscle is maintaining the movement
model, so this might be the right place where it can happen."*

**Build:** [`docs/designs/behaviours/DESIGN_Prone_Clearance.md`](../../designs/behaviours/DESIGN_Prone_Clearance.md) — READY-TO-BUILD, with its INVENTORY (every
file:line measured), the class / sequence / module diagrams, PC-1…PC-12 and §5's rails and scenarios. ⭐ Check the diagrams before building and report the match
or each deviation (folded into the design as AS BUILT).

**Items:**
1. `ProneClearance` (pure) over the Prone box table + the rifle; `SetBack`'s floor tests made shared (PC-2…PC-5).
2. `StanceTransitionSystem` runs it on every prone request; `ProneLie` (unmanaged, recorded); `StanceStatus.ProneBlocked` in the `DdsStanceStatus` pad (PC-1, PC-8, PC-10).
3. `ProneClearanceSystem`: the slide over the transition, the re-resolve on an aim turn (PC-7, PC-9).
4. The facing rung in `CarKinematicsSystem` and `BulletCharacterMotor`: aim > ProneLie.Yaw > look (PC-6) — ⚠ cross-lane files (FDP toolkit, Stride): say so in the commit.
5. The four feature scenarios of §5 (extend the expect grammar if "hits on unit X" / `ProneBlocked` cannot be read — never judge from a log).

**Gates:** the new rails red-proved; the touched test classes; the parallel checks (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, world guard); the four scenarios
through `scripts/scenario-regression.sh`; ⭐ the stance rows of the integration suite (a wire field changed — gate contract row 8); the Stride motor rail.
**Report:** the gate rows, the as-built fold, the ids you allocated (behaviors block).

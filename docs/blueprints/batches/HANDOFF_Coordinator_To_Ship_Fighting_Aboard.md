<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/naval/DESIGN_Fighting_Aboard.md — ⭐ §10 the user's revisions (OVERRIDE §2–§9); §7 the duel; §8 the scenarios and their pass conditions
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS the bus parts you take over (§3b seats in a layout vehicle, §5 CE-3754…CE-3761, §5f the merged shell)
  - docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 frames, Aboard, the carry, §7.4b the per-template navmesh (pathsAboard)
  - DECISIONS_Backend.md — CE-3756 decided B: the seat list stays 12
-->
# HANDOFF coordinator → ship — fighting aboard: a moving-bus firefight and a gunboat's deck, guns and duel

**Dispatched at `a3247aa5aa` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"a city bus … the soldiers can get on a bus and ride there and shoot from inside and get hit from outside all that on a moving
bus"* · *"few soldiers to be moving on the ship (the ship having its own navmesh so the people can navigate) - a pretty simple movable building"* · *"let
the guns onboard of the ship stay controlled by the ship, no man control, as the uh60 helicopter can do now"* · *"lets keep what we have"* (12 seats) ·
*"no speed penalty needed"* · *"please hand it off to the new lane called ship"*.

**Your lane:** stable branch `ship`. ⭐ **Id blocks:** take `CE-16000`–`CE-16999` and `R-16000`–`R-16999` (measured free on `a3247aa5aa`) — add your row to
the tracker's "ID blocks" table and `RULINGS.md` §0a in your first commit (as `aero` and `drone` did).

⭐ **Scenarios FIRST** (R-4277): written before the code, red until it lands; DONE = `scripts/scenario-regression.sh <name>` passes; realism rows strict,
outcome rows bands (R-3130). ⭐ The bus rows and the moving-building code are backend's; the user moved them to you because backend is busy — say the
cross-lane edits in the commits. A defect in an engine system you depend on and do not fix: a NOTE to its owner with the measurement.

| # | item | done when |
|---|---|---|
| **1** | **CE-13146 — the scenarios** (Fighting_Aboard §8 as revised by §10: `bus-firefight-moving`, `gb-deck-walk`, `gb-two-guns-two-targets`, `gb-deck-rifles`, `gb-duel`, `gb-man-overboard`; `gb-duel-vs-rhib` when the RHIB exists) + the cues they need | committed, red for the right reason |
| **2** | **CE-13147 — the Swift's deck** (`swift-deck`, `pathsAboard`, up to 6 riders standing) | `gb-deck-walk` passes |
| **3** | **the bus** — CE-3756 (attach `bus-saloon`, 12 seats: driver + 11, the rest stand), CE-3757 (its doors = the vehicle's openings), CE-3758 (seats at their places), CE-3754 (windows), CE-3759 (stand up / sit down) | Vehicles_With_Decks §5's `bus-ride` (11 seated + standing), `bus-window-shot`, `bus-stand-and-sit` pass |
| **4** | **CE-13148 — fire aboard**: a rider on a moving deck aims as a man standing still (FA-15); the two gun stations' own targets (FA-7) | `gb-deck-rifles`, `gb-two-guns-two-targets` pass |
| **5** | **CE-13149 — `BoatDuel`** (§7 + FA-16) | `gb-duel` passes |
| **6** | **CE-3761 — the passengers react under fire** (drop to the floor, break for the door, board through a door) | `bus-under-fire`, `bus-firefight-moving` pass |

⛔ **Not in scope** (FA-13): a rider taking a gun seat — the guns stay the boat's crew (`StartWith` gunners, the UH-60 pattern); a player may possess a
gunner seat as today. ⚠ The independent review of this design was stopped before it reported — **measure each premise before you build on it** and fold
what you learn into Fighting_Aboard (§10 → as built).

**Report**: a STATUS file in `docs/blueprints/batches/`; the gate contract (CLAUDE.md rule 8); the ids you allocated; mark the scenarios in
`docs/CAPABILITIES.md`.

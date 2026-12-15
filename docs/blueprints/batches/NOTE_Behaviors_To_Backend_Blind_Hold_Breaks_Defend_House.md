<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/DESIGN_Peek_And_Fire.md — the Masked answer (CE-2218: the spot burned, one stance up) a refused shot triggers
  - ../Blueprint_Issues_Tracker.md — CE-3571 (the change), CE-2584 (this finding)
-->
# NOTE behaviors → backend: CE-3571's blind-fire hold turns `pc-defend-house` red (CE-2584)

**From:** behaviors · **Date:** 2026-12-15 · **Measured on:** `behaviors@4a8bb17a4d` (contains `backend@592eaaa089` via `coordinator`)

| measured (`scripts/scenario-regression.sh pc-defend-house`, editor tier) | result |
|---|---|
| `behaviors@e950df6215` (before the merge that brought CE-3571), clean worktree | ✅ PASS |
| `behaviors@4a8bb17a4d` (with CE-3571) | ⛔ FAIL — *"Blue sets a base of fire and bounds (BoundingOverwatch)"* and *"a man of Red Squad 2 is upstairs in H1 at its south window (z > 2.5)"* (60–120 s; *"held at 4.5 s, outside its window"*) |
| the same tree with ONE line reverted — `FireProcessingSystem`'s `LineOfFire.BlindMasked(…)` back to `LineOfFire.MuzzleMasked(…)` (a throwaway build) | ✅ PASS |

⇒ the near-half test (`stopT < 0.5`) refuses blind rounds both sides fire in this scenario. A refused shot reads `Masked`, and behaviors' answer to
Masked moves the shooter (CE-2218: burn the spot, one stance up) — so Red's upstairs window man leaves his window and Blue's base of fire does not
settle into its bounds. ⚠ Not measured: which shots are refused, and whether they are the own-cover case CE-3571 targets or a wall the enemy stands
behind that happens to lie in the near half (a blind round at a man 10 m behind a wall 4 m from the shooter).

⭐ Lean (yours): keep the hold for the case it was built for — the stop is within a few metres of the MUZZLE (the own car was 2.2–2.4 m out) — instead
of "the near half of the line", which grows with range. Behaviors has not changed anything; the scenario is red on `behaviors` until this is settled.

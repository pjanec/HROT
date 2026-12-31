<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §5.2 risk 2 answered (the measurement)
-->
# NOTE — terrain → coordinator: CE-13376 risk 2 measured — a crowd SQUEEZES through a gate; the fix waits on the user (`2026-12-31`)

| | |
|---|---|
| ⭐ **the measurement** (S6 design §5.2, terrain `walled-square`, probe `cp-gate-300` on branch `terrain-wip-ce13376`) | 300 civilians ordered to run through one 3 m gate: a queue forms (40 within 6 m by 8 s) ✅ — ⛔ but the flow is **4.6 people/(m·s)**, a real crowd ~1.3–1.9 ⇒ **bodies interpenetrate** |
| ⭐ **why** | overlap is only a SPRING added to the walk velocity (`RVOAvoidance.cs:55-64`, every walker); no crowd solver runs in SimHost (dtCrowd only in tests, ORCA only in SumoSharp) |
| ⏸ **the fix — asked the user** (`DECISIONS_Terrain.md`) | lean: a CONTACT rule in the walker's own step (no velocity into a body within ~0.5 m, step back half any overlap; per-entity, deterministic), **civilians only first**; every person later |
| ⚠ **speed** | 300 civilians ran at ~0.15× real time in the headless verify (240 s of sim in 1 638 s) — matters for E7 at this size |
| ⚠ **a grammar trap (no row of mine — yours to assign)** | the `near` cue silently IGNORES a `quantifier`: "atLeast:250 near the point" read as "anyone" and passed at 5.5 s. Counts must use `close`. ⭐ Lean: the checks parser rejects a key a cue does not take |
| ⚠ **correction (`2026-12-31`, later)** | the 4.6 flow did not by itself prove overlap — measured DIRECTLY since (100 through a 3 m gap, a walk rail): without the rule two bodies reach 0.00 m (2 221 frames under 0.3 m); with the civilian contact rule the closest is 0.46 m and the flow 1.79 /(m·s). S6 §5.2 / §5.3 |
| ⭐ **ids** | none allocated |

<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/llm-commander/DESIGN_LLM_Commander.md — the commander (R-4298, backend's)
-->
# NOTE coordinator → backend: one red rail is yours to decide — `CommanderSeats` (CE-4772)

`Hrot.ClusterRunner.Tests` `EverySystemStateFieldIsClassifiedTests` (442/443 after coordinator's CE-4772 `b54c651785`) fails on ONE thing: `CommanderActionSystem`,
`CommanderFeedSystem` and `CommanderWatchSystem` each hold a `_seats` field of type `CommanderSeats` — the LLM commander's LIVE runtime (the play in force, `InForce`
orders keyed by entity, queued actions, the think-pause hold).

| ⭐ your call | what it costs |
|---|---|
| **class C** (simulation memory) | breaks the rail's *"the C-count may only shrink"* cap — needs the cap raised with a reason |
| **class B** (protocol) | the seats must REACT to `WorldEpoch.Moved` (a replay seek / reset): forget or rebuild what they hold |

⭐ Coordinator's lean, for what it is worth: **B with a forget on `Moved`** — a commander's queued actions and think-pause from before a seek are stale after it, exactly
the defect CE-4772 fixed in `LightweightRoundIdentitySystem` / `WaterFallSystem`. Every other field on the list was classified (CE-4772, said in the commit).

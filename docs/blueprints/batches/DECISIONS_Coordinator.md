<!--STATUS
state: LIVE · updated: 2026-11-30 · current-answer: the open rows
related-designs:
  - STATUS_Coordinator_Queue.md — the overnight queue these decisions block or follow
  - PROTOCOL_Autonomous_Lanes.md — §3: decisions are skipped, never guessed
-->
# DECISIONS — coordinator (overnight): what only the user decides

| # | question | why it needs you | lean | state |
|---|---|---|---|---|
| D-1 | ⭐ **the coordinator's component-id block (476–495, R-2056) is FULL.** CE-4742 needed one more (`EvaluationClose`) and took **492**, which only two TEST structs used (`VariantFormsTests.PresetSpeed`, `TwoWorldsTests.TwUiOnly` — no assembly registers both today; filed under CE-4715). A census found every id 0–495 taken except 108 (convoy's) | R-2056 is your ruling; the next coordinator component has nowhere to go | ⭐ **give the coordinator the held-back 496–511** (R-2056 kept them "growing the 512-bit mask"), and move the two test structs off 492 in CE-4715's cleanup. What would change it: if you want the mask grown to 1024 first so every lane gets a second block | OPEN |
| D-2 | ⭐ **CE-4741 (episodes) is a cross-node programme, not an `RW-M` item** — measured (data-and-rules §29): the editor registers NO episode handler (a start there spawns nothing), start is validated as a SCENARIO episode (scenario id + prefetch), the payload is hand-copied at 3 wire + 6 request sites, a two-step stop and the episode recorder have no precedent, and no test step can issue an episode | it changes the cluster episode ops and the editor's node composition (CLAUDE.md: large blast radius ⇒ the user); and P-8 says episodes come after the scenario path | ⭐ **park it until navigation runs end to end (after backend's H-3)**, then split it into the five items of §29 (a training episode handler on editor + CGF · payload growth + a macro-episode validation rule · the two-step stop on `EvaluationClose` — `EpisodeResult` folded into it · the `episode` do-row via `IClusterMasterControl.ManageEpisode` · the recorder). What would change it: you want episodes before navigation | OPEN |

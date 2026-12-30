<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — §4 TrenchClear (Approach · Enter · File · HoldAtCorner · Grenade · Advance · Junction · Cleared)
  - docs/DESIGN_Scenario_Regression.md — §3 the checks grammar (the new victims cue goes there)
-->
# STEER — coordinator → behaviors: the trench scenarios judge the DRILL, not only "cleared" (`2026-12-30`)

🔒 User, `2026-12-30`, asked whether the trench clearing has a feature scenario *"with clean success conditions"* → *"yes, send the steer to behaviors"*.

⭐ Today `front-trench-assault` and `front-trench-clear` pass on row 4, "no defender alive N s after entry" — an OUTCOME (R-3130: it never decides a behaviour
change), while the drill itself is checked only by "a grenade before entry" and "a grenade after entry". ⇒ an unrealistic clearing could pass. Before
CE-13049 / CE-13018 close, the REALISM rows below are the pass criteria; "cleared within N s" stays as an outcome band.

| # | row (strict, realism) | where | done when |
|---|---|---|---|
| 1 | **hold at each corner** — the lead does not move round a corner until the grenade thrown round it has burst | `front-trench-clear` | a row per the corners the file passes (or one "never round a corner before its burst"), red-proved by skipping HoldAtCorner |
| 2 | **inside once in** — an attacker who has entered stays in the trench (never walks along its top) until it is cleared | both | a `never` row on the entered men's depth / surface position after `redIn`, red-proved |
| 3 | **no friend in a grenade's radius** — ⭐ extend the checks grammar: a blast cue that names its VICTIMS (the men within its lethal radius, by side), so `never { blast by Squad 2 with a Squad 2 man within radius }` can be said | grammar + both | the cue built and railed (grammar tests), the design §3 updated; the row in both scenarios, red-proved by a mutation that throws into the file |
| 4 | **the junction drill** — a third scenario `front-trench-junction`: a trench with a branch; at the junction a rear guard stays facing the uncleared branch while the file goes on | new scenario + the drill (Trench Fighting §4, not built yet) | a row "a man holds at the junction facing the branch until the file has cleared past it", red-proved; 2-man team still valid |

⭐ Scope note: row 4 builds the junction drill the handoff already asked for (`HANDOFF_Coordinator_To_Behaviors_Trench_Assault.md` row 2). ⭐ Each scenario's
`description` updated so its *Judge* lines match the rows. The parallel checks and `--smoke` once, as the handoff says.

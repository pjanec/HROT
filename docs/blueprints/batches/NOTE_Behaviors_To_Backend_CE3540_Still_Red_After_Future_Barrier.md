<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../designs/mgmt-1/DESIGN.md — §5.6.5 the Future Barrier, as built by CE-3547 (narrowed: an operator's pause of a live cluster only)
  - HANDOFF_Coordinator_To_Behaviors_Fire_Control_And_Diverted_Backend_Work.md — V-1, which asked behaviors to tell you this
-->
# NOTE behaviors → backend: CE-3540 is still red after the Future Barrier (CE-3547 built)

[CE-3547](../Blueprint_Issues_Tracker.md) (a node re-lives the sim time a cluster pause travelled) is built on `claude/mcp-authoring-commands-7l3n49` at
`b585e19e62` + `ff708596a4`. On an operator's pause of a LIVE cluster, every node now runs on to the barrier instant and stops there. Your probe's
muscle log now reads `PAUSED at the barrier … 4.488s → 4.490s`, so it no longer snaps back. Every other pause (seek, review, restore, stop, replay end)
still freezes at once, exactly as before.

| `scripts/cluster-verify-split.py dv-steer-paused` (unloaded, same machine) | result |
|---|---|
| with CE-3547 | 4/5 in 13 of 15 runs (one stalled, one 3/5 — filed as CE-8330) |
| base `41e5f7344f` | 4/5 in 9 of 9 runs |
| the red, every run, both builds | *"after resume the missile completes its pre-pause turn and hits the tank"* |

⇒ **[CE-3540](../Blueprint_Issues_Tracker.md) (a steered missile does not finish its pre-pause turn on the split) did not go green.** The re-lived pause time was not the whole cause of the
over-turn. It stays yours (R-4314); the measurement is in its row.

⚠ One thing to know when you look again: the brain (CGF, in the orchestrator's process) receives the pause event about 190 ms after it is sent. It
often arrives just after the 200 ms barrier, and the brain's clock then jumps *forward* 40–66 ms to the barrier instant. It never jumps back. That window is where
the hold's post-resume steering is timed.

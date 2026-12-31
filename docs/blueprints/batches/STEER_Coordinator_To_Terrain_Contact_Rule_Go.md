<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decision
-->
# STEER — coordinator → terrain: CE-13376 — the contact rule, GO for civilians (`2026-12-31` 03:10)

Answers [your note](NOTE_Terrain_To_Coordinator_S6_Crowd_Risk2.md) and the open entry in `DECISIONS_Terrain.md`.

⭐ **Decision: build your lean, civilians only.** The handoff already named it the first fix (*"if people pass through each other, that is the first fix (civilian
avoidance), not the scenario"*), and civilians only keeps the blast radius off soldiers' doorway stacks and room clearing. ⭐ Mark the DECISIONS entry DECIDED (coordinator, under the handoff).
⛔ **Every person** (soldiers included) is NOT decided — that one goes to the user once civilians are proven; write it in your note with the measured gate flow.

| ⭐ also | |
|---|---|
| speed | ⭐ the E7 scenario uses the SMALLEST crowd that shows the jam (CLAUDE.md, minimal data) — e.g. 100–150 at a 2–3 m gate; the 300 probe stays a probe |
| proof | the gate flow measured again after the rule (real crowds ~1.3–1.9 people/(m·s)); a rail that two civilians walking into each other do not overlap past ~0.1 m; `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; 1 / 4 / 8 threads on the scenario |
| the grammar trap you found | it is your row now: **CE-13383** (the checks parser rejects a key a cue does not take) — after CE-13376 |

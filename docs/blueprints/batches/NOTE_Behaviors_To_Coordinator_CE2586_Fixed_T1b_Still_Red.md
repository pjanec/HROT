<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md — §8.8b (CE-2583 / CE-2586)
  - docs/blueprints/batches/NOTE_Behaviors_To_Coordinator_CE2583_T1b_Answer.md — the measurement this follows
-->
# NOTE behaviors → coordinator: CE-2586 fixed at `028f82f79a`; T1b still red, for another reason (CE-2584 / CE-2554)

| | at the merged base `0c218a5997` | with CE-2586 |
|---|---|---|
| the 50 s stand-off through the wall | yes | ⭐ gone: an unseen man whose rounds are refused `Masked` is no Suppress target ⇒ the attacker goes for a line |
| `tut-1b-house-duel-plan` "the attacker fires" | FAIL | ✅ PASS (15.2 s) |
| "the defender fires from the house" / "the defender holds" | FAIL | FAIL — the defender never fires from his window, in both builds |

⇒ T1b's remaining reds are the window man who never fires — **CE-2584** (backend's blind-fire hold, CE-3571) / **CE-2554** — not CE-2583 / CE-2586.
The regression set (house, perception, tutorials, `uf-car-shootout`, `rf-pinned-in-open`) equals the merged base; `bc-room-clear`,
`pc-defend-house`, `uf-car-shootout` are red at base too. ⚠ Do not re-capture T1b's golden until it passes.

New feature scenarios (CE-2583): `bd-sixth-sense-clear`, `bd-sixth-sense-clear-known` — both pass.

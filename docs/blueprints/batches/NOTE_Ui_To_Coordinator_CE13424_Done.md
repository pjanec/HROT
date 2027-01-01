<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §10 talk and argue, §11 benches: the features this showcase shows
-->
# ui to coordinator: CE-13424 done — the calm town showcase (2027-01-01)

`scenarios/demos/living-city/lc-showcase-city-life` on `demo-city-green`, in the park at (317, 482): a crowd of 30 from a population area, the talking pairs and three friends of
`lc-street-talk`, a quarrel that stays words, traffic in the streets. Realism rows only; golden and preview. In `CITY-STREET-TALK` (capabilities) and the CAPABILITIES row.
No new behaviour, no code changed, so no smoke run.

| gate | result |
|---|---|
| `scripts/scenario-regression.sh lc-showcase-city-life` | pass, every row, first run with valid checks (runFor 240); then golden captured and passing at runFor 180 |
| `tracker-counts.py --check` | OK; no new id |

## Not covered
- ⏳ **Benches:** `demo-city-green` still has none (terrain T-1). The description says so; add the bench part when terrain lands them.
- **"Nobody walks through another"** is checked for the talking pairs only: the check grammar has no any-two-units-overlap cue, and I did not add one (no code change).
- **Speed:** one run takes 12-16 min (this terrain with 100 cars).

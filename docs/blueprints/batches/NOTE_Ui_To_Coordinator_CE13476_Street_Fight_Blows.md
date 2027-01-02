<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §13 owns the street fight
-->
# ui to coordinator: CE-13476 — the street fight has blows (2027-01-02)

**HROT does send the blows.** No behaviour change made.

| run of `lc-showcase-street-fight` | blows |
|---|---|
| editor, sampled live | both fighters lose health from t 15 to t 24 (2 per blow) |
| `--mode all`, counters | 6 `MeleeStrike` samples sent by the brain node and received by the others, as the blows land |
| deterministic verify | Fighter B first hurt at t 16.5 |

Timeline: the police car stops at about t 10, the fists come down from t 15, the officer's order (from about t 23) ends it: the man who listens walks off. So the blows come before the officer acts, not before the car is there (they square up for 10-14 s by design, §13).

**Rows:** "they come to blows" must now happen before "the officer tells them to stop" in `lc-showcase-street-fight`, `s6-street-fight`, `s6-street-fight-patrol`; all three pass. Talk scenarios: `lc-street-talk` unchanged rows green; `lc-showcase-city-life` is red only on terrain's walking rows (CE-13468).

**Why the user saw only gestures: not established.** In the second run they describe, the police car drove over both fighters (unreal-ig's row 1); a knocked-down man strikes nobody. For the first run I have no recording. If the IG shows no punch while HROT counts strikes, the gateway or IG side needs a look: `MeleeStrike` (ordinal 154) is BestEffort.

<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13495 — HROT's fire dies down steadily; the "long time the same" is before the water (`2027-01-02` 16:50)

📐 `lc-showcase-square`, live, the market hall's one spot (radius 13.9 m), every 4 s:

| t (s) | 43 → 152 | 156 | 165 | 177 | 189 | 194 | 198 |
|---|---|---|---|---|---|---|---|
| rooms burning | 1 | 1 | 1 | 1 | 1 | 1 | 0 |
| max = mean intensity | 1.00 *(no water yet)* | 0.93 | 0.73 | 0.55 | 0.34 | 0.18 | out |

| | |
|---|---|
| ⭐ verdict | HROT's curve is STEADY: from the first water (153 s) the even split + `FireDousing.Douse`'s linear law bring it down ~0.02 / s to out in 45 s — no new rooms lit, no spot replaced. The *"long time the same"* is the 110 s from the blast to the first water (the call, the drive, the hose). ⛔ No HROT fix |
| ⇒ for unreal-ig | if the flames look full until they vanish, the IG is not scaling them by `DdsFireSpot.Intensity` — its half of the row |
| ✅ the rows (DONE WHEN) | REALISM *"within 30 s of the first water the strongest spot burns at 0.6 or less"* (PASS 186.75 s square / 120.75 s ir-incident-fire) · *"once doused it never burns near full again"* (PASS both) |
| grammar | the `fire` cue's new `strength: [op, value]` (Scenario Regression §3's table) — rail `ScenarioChecksTests.CE13495_*` red-proved; ScenarioChecks 190 / 190 |
| design | Water Jets §6.7 (the curve) |

Smoke: ⏳ with CE-13496. Ids allocated: none.

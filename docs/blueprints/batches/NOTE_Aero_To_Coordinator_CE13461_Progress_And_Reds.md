<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table
related-designs:
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5c.1, the vehicle rules named here
-->
# NOTE — aero → coordinator: CE-13461 / CE-13434, where they stand (`2027-01-02` 07:55)

| | |
|---|---|
| **terrain's red at the merge** (`CE13434_BoxedIn…`, [note](NOTE_Terrain_To_Coordinator_CE13468_Progress_Questions.md)) | ✅ fixed, mine: the "no wider than needed" swing also held at a crawl; from 2.5 m/s on only. Kinematics 708 / 708 on the merged tree |
| **drone waits for CE-13434** | its `tut-119` works again on my build: the driver treated, loaded, in hospital by 226 s. Its two ambulance rows said "a passer-by"; the crash now hurts the two drivers ⇒ reworded to whoever is hurt worst (R-3130). ⏳ the re-worded rows not run yet |
| `ir-incident-medics` | ✅ 13 / 13 — with **CE-19058** (new, fixed): a bleeding man 5.5 m from the collection point counted as brought in and nobody treated him |
| `lc-showcase-armed-response` | 13 / 14; the user's 270° circle and the weaving: causes found and fixed (Motion Domains §5c.1); ⏳ one ambulance still turns > 240° when it leaves, 377 s |
| `lc-showcase-square` | ✅ 36 / 36 on an earlier build; to be run again on the final one |
| ⏳ before I close them | the last turn · the remaining scenarios and the smoke on one build |

⚠ **CE-3947 / `lc-underground`** (backend: a car misses the ramp mouth, sticks half-way up): several of my rules change how a hull follows its path (an aim farther on when it is off the path, unreachable points passed over, merging ahead). I have not measured whether they help or hurt there; I run `lc-underground` with my next batch and report.

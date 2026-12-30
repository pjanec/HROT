<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — the movement and under-fire machinery (start here for the inventory)
-->
# HANDOFF — coordinator → ship: a man running to his weapon keeps dropping prone when nobody fires at him (`2026-12-30`, R-4465)

Dispatched at `e9f0bfa350`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ An investigation first.

🔒 User, `2026-12-30`: *"In the harbor attack scenario, when the mooring ship is attacked by a missile, this alarms the soldiers on the ground, and they are rushing
towards the weapons. One of them is rushing to the board of the moored ship. And I noticed that he runs and then goes prone for a while, then stands up and runs
again, like if he felt under fire or something. He should be rushing to his weapon, not laying down, because no one is firing at him at that time. And I noticed
that behavior also for another scenario, when the guy was running on the board of a ship from the land using the gangway. So it's probably some kind of generic
behavior, but it is triggered even in such a case where it is not desired."* → *"assign it as a tracked item to another lane."*

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13359** — find what drops him | ⭐ reproduce on `usv-harbour-attack` (the man running aboard the moored ship after the missile) and the gangway scenario (`gw-gunner-runs-aboard` or its sibling — confirm which the user means); read his BRAIN JOURNAL (`GET /entities/{id}/brain`) across a drop: which behaviour / step lays him prone and what fed it. ⛔ No fix before the cause is named from the journal. ⚠ Candidates only, UNMEASURED by the coordinator: an under-fire / rush-and-drop bound fed by a nearby blast or by "seen while in the open" (R-2179), a posture rule, the alarm's own move | the cause stated with the journal lines; the owning design named |
| 2 | **the fix** — a man running to his weapon or station with NO fire on him runs; a blast nearby may at most make him flinch once, never a run-drop-run pattern | ⭐ fix it where the rule lives so every caller gets it (the gangway case is the same rule); ⛔ never by special-casing the two scenarios; ⭐ cross-lane edits into behaviors' movement code allowed — say them | a REALISM row in both scenarios: "the man running to his weapon is never prone while no shot is fired at him" (red-proved against the old behaviour); a man genuinely fired on still bounds and drops (an existing under-fire scenario still passes — name it); the parallel checks; the design updated |

⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row.

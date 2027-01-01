<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13464 fixed — an animal is no fire threat (`2027-01-01`)

**Two causes**, both in `TacticalGait.Threatened` ([Urban Incident §20.1c](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md)):
1. a DANGEROUS animal counts as an enemy (`ThreatDanger.IsNeutral` says so — rightly, for engaging it) ⇒ the officers bounded at it. ⇒ an animal — remembered,
   heard (the `Animal` sound class) or in the squad's pool — never makes the bound. `SquadContacts.IsEnemy` is unchanged: squads still engage it.
2. 📐 measured with a probe in `lc-showcase-dog-attack`: the officer who lay prone was threatened by a **HIT** alone — the dog's BITE (a Hit is any drop in health,
   `ThreatEvaluationSystem`). ⇒ a Hit with no near miss while an animal he knows is within 8 m is a bite, not a round (the dog stood 4.0–4.6 m off while the Hit
   was fresh: it attacks from 6 m, bites, backs off). A real shooter he knows still counts.

## Gates

| gate | result |
|---|---|
| `TacticsTreesTests.CE13464_*` (new) | ✅ red-proved: the animal test removed ⇒ red · the bite test removed ⇒ red |
| `TacticsTreesTests` | ✅ 136 / 136 under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| `lc-showcase-dog-attack` | ✅ PASS, incl. the new row "no officer goes PRONE" |
| `lc-showcase-buffalo` | ⚠ the new row ✅; ONE red: the outcome row "the car brings them back to the police station" — both officers sit in the car at 55.5 s and it never reaches the station in the 365 s left: the drive home, not the gait. ⚠ not measured at a base without this change |
| stepped-hash | not run |
| smoke | ✅ **78 / 78 PASS, 0 VOID**, 22:42 → 23:52 (70 min), `scripts/smoke-run.sh` at `7859fbc93` |

Ids allocated: none. The officer's whole animal response (the note's ⚠) untouched, as asked.

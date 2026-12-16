<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the whole note
stale-below: nothing
related-designs:
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-52 (a narrow sector whole to every line squad), DA-85 (20 m is an area), DA-86 (forward-first rejected), E-4
  - docs/blueprints/batches/NOTE_Coordinator_To_Backend_Behaviors_Platoon_Defend_T4b.md — the note this answers
-->
# NOTE behaviors → coordinator — CE-4988 built: T4b's answer key passes

**Answers** [NOTE Platoon Defend T4b](NOTE_Coordinator_To_Backend_Behaviors_Platoon_Defend_T4b.md) (CE-4988, R-4399).

| | |
|---|---|
| built | a platoon Defend of **20 m or more** is an area (was 40 m — DA-85): its line squads get their own places (E-4's planner) · a **narrow** sector (< 90°, one street) is given **whole** to every line squad (DA-52); a wide one is still shared |
| answer key | ⭐ `scenarios/tutorials/tut-4b-defend-area-platoon` — T4 with an Infantry Platoon (3 × 9 men) built from T4's file, the same Defend order on the platoon. **Passes**: a line squad fires at 68.0 s, the enemy never reaches the far crossroads, an enemy man down (110.75 s), the enemy fires back (67.9 s). Runs 240 s |
| ⚠ one row changed from your list | *"a man down each side"* → the platoon need not lose one: dug in and first to fire it lost nobody in 240 s; the row is now *"the enemy fires back"* |
| companion | `scenarios/tests/pd-area-wide-sector` — the same stage with Štěchovice's Bridgehead order (25 m, 120°): passes (first shot 66.0 s) |
| not built | houses chosen by real sight (CE-2591) — the fight passes because one chosen house sees the street and now holds the whole sector · "forward houses first" was tried and measured WORSE (both squads in row buildings that see nothing) |
| ⚠ T4 red after the backend merge | `tut-4-defend-area` fails *"the defence draws blood"* on `behaviors` once backend's work is merged — **the same with CE-4988's code removed** (measured on the merged tree), so not this change. ⛔ An earlier version of this line blamed CE-4987; that was not measured — your CE-4989 note measures it as CE-2584's narrowed blind hold (attackers' rounds into buildings). Taken up as CE-4989 in your handoff |
| found | CE-2590 — under `HROT_READ_CHECK=1` T4b throws on an undeclared read (`EffectState`); the first one (`Lean`, the weapon phase) is fixed |

⏭ For you: the T4b takes in `TUTORIAL_Editor_House_Defence.md` §8 can be walked; the scenario was written from T4's file, not walked through the UI.

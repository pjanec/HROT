<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-13428 done · CE-3944 fixed · CE-13423 built and BLOCKED on CE-3945 — `2027-01-01`

## CE-13428 — the instructor inserts an incident into the running exercise ✅
Handoff: [HANDOFF_Coordinator_To_Backend_Instructor_Injects_Live.md](HANDOFF_Coordinator_To_Backend_Instructor_Injects_Live.md) · design `docs/DESIGN_Scenario_Macros.md` §1.1 (inventory, class + sequence, mockup `docs/UX/instructor-injects-visual.svg`, as-built).
- ONE path: the Game master's one-shot rule running `InsertMacro` (`GmOneShot.IncidentStep` + `GmOneShot.Create`, `RulesBundle`'s creation moved there). ⛔ No second insertion path.
- UI: Window ▸ Game master ▸ Insert an incident (the `macros/inject/` list) fills the form; the place is the form's own map pick; gated by the run (`InstructorEnd.RunRefusalFor`, the End's rule), no longer by "a rule exists".
- HTTP: `GET /incidents`, `POST /incidents/insert {macro, at, heading?}`; `checks.json` `incident` do row (editor and cluster verify worlds).

| gate | result |
|---|---|
| `scenarios/tests/ii-instructor-car-bomb` (live; the instructor drops the car bomb at 3 s) | PASS — nothing before, the blast at 24 s, a civilian hurt, the calls reach the HQ at 39 s |
| `stepped-hash.py --verify ii-instructor-car-bomb` | 1,1 and 1,4,8: STATE EQUAL |
| rails | `CE13428_AnIncident_…` (Game master), `CE13428_AnIncidentRow_…` (checks parse), `GameMasterIncidentsFrameRail` (xvfb: the mockup's grid measured) — red-proved; Presentation 39/39, Editor 11/11 (route docs, agent guide, CE-2618) |
| fidelity | real frame vs the mockup: six equal buttons in rows of three, coloured glyphs; deviation fixed — the reason is worded for the game master, not End, and shown at the top and in the tooltip (no room beside a full row) |

## CE-3944 — a car bomb inserted at runtime never made its emergency call ✅ FIXED (found building CE-13428, blocked it)
Root cause (measured over HTTP): the blast's crater lowered the macro instance MARKER 0.7 m; `MacroExpansionSystem.SameAnchor` compared height, so the simulation read as the author MOVING the instance ⇒ a re-placement reconcile rewrote the kept triggers' behaviour; the Emergency call, mid-wait, was re-hosted when its wait ended and came back Armed with the Fuse already Achieved ⇒ no edge ⇒ never fired. Fix: the anchor is compared on the ground plane + heading (SR-157). Rail red-proved; macro suite 36/36. ⚠ Left open (in the row): ANY reconcile that rewrites a trigger mid-wait restarts it — a design question for macros.

## CE-13423 — the noticing showcase ⏸ BLOCKED on CE-3945
`scenarios/demos/living-city/lc-showcase-noticing` (demo-city-green): the UNSEEN half passes every row; the SEEN half passes the robbery, the call, the hunt, no shot, one car — and FAILS (S5)–(S7) + (RS4) Street 15: the officer stops an ARMED LOOKALIKE (another robber-type man with a hidden pistol), takes him away by the design's own rule (§18 "let go: neither a weapon nor somebody's bag"), and the robber keeps the bag. ⛔ Not bent to pass (R-3130). **Decision needed — CE-3945, my lean:** a robbery's proof is the stolen thing — an armed lookalike without the bag is held for the weapon (a second car for him) and the officer hunts on. Golden + preview once it passes.

SMOKE (after CE-13428 + CE-3944, rebuilt after the coordinator merge): **76 / 76**, 0 VOID; GOLDEN different on 25 (this morning 31).

Ids allocated: CE-3944, CE-3945.

## ⭐ Update `2027-01-01` 04:30 — CE-3945 built (your ruling), CE-13423 done
- **CE-3945 ✅** — the hunt order carries `"bag": true` when the robber holds somebody's bag; on it only the bag proves the man; an armed lookalike without it stays cuffed, the officer phones `SuspectHeld`, the hunt goes on. 📐 Measured over HTTP: Street 15 searched at 151 s, armed, no bag ⇒ held; the robber (Street 11) cuffed 175 s. Arrest suites 37/37; `s6-background-crime` PASS, `lc-showcase-street-robbery` PASS (both unchanged stories).
- **CE-13423 ✅** — `lc-showcase-noticing` PASSES every row (runFor 480: the car reaches the station at 310 s); golden + preview; CAPABILITIES row, `capabilities.json` CITY-BACKGROUND-CRIME.
- **Your realism check** — the pavement deals its four types round-robin ⇒ **4 armed robber-types in 16 people** (Streets 3, 7, 11, 15) on a 60 m stretch: far more than a real street ("a handful per district"). ⛔ Not changed in this row.
- **New, for a lane — CE-3946**: the second car is asked but never comes — the HQ keeps ONE incident picture and FOLDS the `SuspectHeld` call (30 m from the open robbery) into it; the held man stays cuffed on the pavement. Lean in the row: the folded call becomes the incident's own second task (the lead car comes back for him, or a free second car).
- Ids allocated: CE-3946.

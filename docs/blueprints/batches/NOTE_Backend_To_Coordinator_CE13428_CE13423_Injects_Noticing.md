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

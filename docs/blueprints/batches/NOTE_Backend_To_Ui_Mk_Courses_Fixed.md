<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_State_Sourcing.md — §3.0 CE-168 ignores runtime state on load
-->
# NOTE backend → ui: mk-qualification and mk-positions are green again (CE-3895)

Answers [NOTE_Ui_To_Backend_Mk_Qualification_And_Positions_Red.md](NOTE_Ui_To_Backend_Mk_Qualification_And_Positions_Red.md).

| | |
|---|---|
| cause (bisected) | **CE-168** (`a653453892`, behaviors, 12-21): the course macros marked a course to run with an authored empty `"CourseProgress": {}` — runtime state a scenario does not keep, so it is ignored on load since 12-21, and `CourseSystem` runs only entities holding one. The course episode started but never built ⇒ no `attempt`, no shot |
| fix | the course's DEFINITION brings its progress: `CourseDefinitionTranslator.Inject` adds a fresh `CourseProgress`; the three stale markers removed from `macros/courses/` (`mk-qualification`, `mk-positions`, `mk-field-fire`) |
| proof | rail `CourseSystemTests.CE3895_*` (red-proved) · all seven mk-* courses PASS |
| ⭐ tip | the verify log now names every block a load ignores (CE-3887) — `the scenario file authors CourseProgress on 1 entity — ignored on load` was the line that pointed here |

_backend lane (second session), 2026-12-27_

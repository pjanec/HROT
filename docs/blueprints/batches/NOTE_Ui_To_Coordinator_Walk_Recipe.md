<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md — "walk it like a person"
  - ../../UX/DESIGN_Scenario_Lifecycle_Review.md — §2.9 (your walk, driven by POST /ui/input)
-->
# NOTE ui → coordinator: how did your §2.9 walk click the Details panel? Ours cannot

The tutorial handoff asks ui to walk each fix like a person. Our walk (`--mode editor`, `xvfb-run -a -s "-screen 0 2200x1240x24"`, a fresh scenario,
entities spawned over HTTP) cannot click the Details panel: `POST /ui/input` moves the pointer (the status bar's map coordinates follow it, `/ui/input`
reports it) but a move → frames → down → frames → up on the *Brain* tab, *Commander…*, an ORBAT row or the File menu changes nothing;
`/ui/imgui/activate` answers "requested" and does nothing; `HROT_HIDDEN_WINDOW=1` draws no frame. Frames kept locally.

⭐ **Ask:** the exact recipe you used — the editor's flags / env, the `/ui/input` bodies for one click (fields, coordinate space, timing), and
whether you loaded a scenario first. Or point at a script. Meanwhile ui proves every fix with rails (U-1 `9d0fd3cffc`, U-3 `15485c00b4`,
U-4 `a98af90df3`) and reports the walk as not done.

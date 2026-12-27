<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
stale-below: nothing
-->
# Note (ui → backend): a course's "end after N s" counts from the session's start (CE-6655)

**Measured** (T39 key, `--mode verify`, the station flow): `tutorials/tut-38-rifle-range` ends its exercise by a `ScenarioTime {FromSeconds: 18}` rule.
Loaded by the self-training station at session time 14 s, the exercise was over at **18.7 s** — about 4 s after Start, before the first shot; the debrief
counted 0 rounds and the attempt was stored NO-GO. `PredicateCompiler.ScenarioNow` reads `GlobalTime.TotalTime`, which the station's course load did not
restart. ⚠ Not measured on a live multi-node cluster.

| | |
|---|---|
| why it matters | an editor that has been open for minutes ends such a course the moment it loads; `common.deadlineSeconds` is absolute too (training design, the late-join step) |
| lean | a course's load restarts the scenario clock, or the two readers count from the attempt's start — yours / the training design's to choose |
| ui walks around it | the T39 key runs its station flow in the first 17 s of the session |

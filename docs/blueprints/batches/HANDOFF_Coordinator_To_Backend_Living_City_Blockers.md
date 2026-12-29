<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16 / §16a the emergency run (CE-2633's drive), §21.4 the HQ's dispatch (where CE-2633 was found)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1 G1 / G2 (the traffic hand-over's two ends)
  - docs/blueprints/batches/NOTE_Behaviors_To_Backend_Blast_Breaks_Stepped_Repeatability.md — behaviors' CE-2630 measurement
-->
# HANDOFF — coordinator → backend: the Living City's open engine rows, in this order (`2026-12-29`, R-4456)

Dispatched at `c67783a77e`. 🔒 User, `2026-12-29`: *"Ceck backend"* — your S4 scene queries are done and reported (CE-13321…CE-13323); the lane is idle.
Three rows already filed to you by other lanes; no new ids.

## How to run it

Autonomous under the protocol (your usual hourly self-wake-up), frozen scope, a started commit; the owning design gets the as-built; each fix red-proved by a
compiling mutation; ⚠ canaries: the touched rows' own scenarios, `--smoke` ONCE in the background before you report — never as a wait.

| # | row | why first | done when |
|---|---|---|---|
| 1 | **CE-2633** — a PRIORITY drive to an OFF-ROAD point stalls at the road's end | ⭐ critical path: behaviors' HQ dispatch (`ir-dispatch`) and ship's `EmergencyRun` drive to a stand / a scene off the road. It is the far end of the hand-over — `MoveToExecutor.TryDriveOn` with `InTrafficPriority` (CE-3918 keeps priority on that leg) — your G1 / G2 territory | the measured cause (`file:line`), fixed in its one owner; the stalled case in a rail; `ir-dispatch` and `ir-priority-run` reach their off-road points |
| 2 | **CE-2630** — a blast breaks stepped repeatability (two 1-thread runs differ right after the burst, first in `NavigationStatus` / path state) | every blast scenario of S3–S5 is judged against goldens and the stepped hash; pre-existing (measured at base by behaviors) | `stepped-hash.py --threads 1,1,4` on `ir-blast-civilians` gives one hash; the source of the run-to-run difference named in the design |
| 3 | **CE-3926** — `WarheadDto.FlameRangeM` `[JsonIgnore]`d by accident | XS; yours | the attribute back on `HasAreaEffect` only; a JSON round-trip rail |

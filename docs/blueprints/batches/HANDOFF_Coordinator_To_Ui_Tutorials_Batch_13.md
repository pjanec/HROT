<!--STATUS
state: WITHDRAWN
known-conflict: WITHDRAWN AND REPLACED `2026-12-29` (user: the Living City is not finished) — see STEER_Coordinator_To_Ui_Batch_13_Deferred.md
updated: 2026-12-29
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R107–R108 (this batch)
  - docs/designs/city-life/PLAN_Living_City.md — S0 + S1 (R-4453): what these scenarios prove
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the stations, the ambulance and the dispatch these tutorials stop short of
-->
# HANDOFF coordinator → ui: tutorial batch 13 — the Living City's first two tutorials, IN ORDER

Dispatched at `1894a31a4e` on `coordinator` by the hourly check: your batch 12 is walked (T106 8/8, T107 22/22) and its smoke is running.
🔒 User, `2026-12-29`: *"Chexk lanes some are idle"* — and the standing `2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick it
using their hourly wakeups"*. ⭐ Merge `coordinator` first; start each row yourself, setting its PLAN §2e cell to 🔨 / ✅. Scope frozen at the
dispatch sha. ⛔ R-4445: no FPV / bomber / swarm content.

⚠ The Living City is still being built (S3–S5, R-4456): these two cover only what S0 + S1 built. The incident, the dispatch and the medics are NOT
in them — they get their tutorials when S3–S5 close.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R107 **T117 Doors, garages and ramps** (CE-13346) | a single, double and garage door opened and closed on an operator's order; a car up a car park's ramp to the upper deck; a car out of an underground garage up its ramp | `lc-door-kinds · lc-carpark-ramp · lc-underground` | `tut-117-doors-garages-and-ramps` |
| 2 | R108 **T118 The town's services** (CE-13347) | stations, the ambulance, the news van and the civil helicopters placed; a beacon switched on and a priority drive with siren; a station launches its ambulance and takes it back into its bay; a helicopter off a roof pad and back; a population area filled with civilians | `lc-new-types · lc-beacon · lc-station-launch · lc-station-heli-launch · lc-roof-landing · lc-population` | `tut-118-the-towns-services` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh`, the key placed beside its models in `docs/capabilities.json` (ONE-space indent).
A red MODEL is a NOTE to its owning lane (backend owns the Living City's S1), never a wait. Realism rows where a cue exists (R-3130). Smoke once at the
end (R-4443).

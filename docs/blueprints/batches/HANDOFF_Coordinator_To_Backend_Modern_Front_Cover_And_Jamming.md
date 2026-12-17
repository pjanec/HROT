<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — MF-1c (dugout, netting), MF-2b (battlefield settings), D-3 (R-4403: the fibre-optic share, default 100 %)
  - docs/RESEARCH_Modern_Battlefield.md — §"Fortifications" (log-and-earth dugouts, netted road tunnels that tear under repeated strikes) · the EW / fibre-optic share
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the earthwork picks the dugout joins (ditch / foxhole / berm presets)
  - docs/designs/modern-front/DESIGN_Fighting_Position.md — a dugout's hole is a fighting position (FP-1) and must stay one
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — OWNS `OverheadCoverTest` (CE-2165 V3 / V8), which the dugout and the net must satisfy
  - docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the FPV's flight and dive; the net and the jammer act on it
-->
# HANDOFF coordinator → backend — the modern front: dugouts, netted roads, the fibre-optic share (3 items)

**Dispatched at `7a8310fd72` + the commit that adds this file** (coordinator). Scope is frozen there; later documents are FYI only. A later document that
invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 The basis: MF-1c and MF-2b of the modern-front programme; D-3 (R-4403, user-approved): *"the fibre-optic share becomes a scenario setting, default 100 %"*.
None of these needs behaviors. ⭐ Step 1 of each item: its feature scenario (R-4402), with the rows named below, red; then the design with UML; then the build.
⛔ R-4405 holds: anything a brain must know (under a roof, under a net) reaches it through the muscle (a component or an EQS answer), never a terrain read.

| # | item | ⭐ lean (your design decides) | feature scenario — rows upfront |
|---|---|---|---|
| **C-1** | **CE-13020 — the dugout** | ONE earthwork pick `dugout`: a foxhole carved as today + a log-and-earth roof slab over it (a solid prism the sight / fire queries already know) + an entry on one side; its hole stays a fighting position (FP-1). ⭐ Reuse: the terrain's slab / prism kinds, `OverheadCoverTest`; ⛔ no second cover system | `front-dugout-vs-bomber` (city-battle): a man in a dugout and a man in an open foxhole, each under a bomber drone's drop / an FPV's dive. ① the dugout man is under overhead cover (`OverheadCoverTest` answers covered at his point — or an equivalent `field` you expose) · ② the burst over the dugout does not hurt him (`never` his health < 100) · ③ control: the open-foxhole man is hit |
| **C-2** | **CE-13021 — the netted road** | a LINE feature `netting` over a road stretch (posts + mesh): an FPV whose dive line crosses the mesh bursts AT the mesh (a `blast` there, the vehicle under it spared or lightly hit); a recon drone's sight through it is reduced. ⭐ Research: nets tear under repeated strikes — a torn bay stops catching (`DESIGN` it, build the tear if cheap) | `front-netted-road` (city-battle): a pickup driving under 100 m of netting, an FPV diving on it; a second pickup on open road, a second FPV. ① the FPV over the net bursts within 3 m of the net's height (`blast` where) · ② the pickup under the net keeps ≥ 70 % health · ③ control: the open-road pickup is hit |
| **C-3** | **CE-13022 — the fibre-optic share** (D-3) | a scenario setting `FibreOpticShare` (0–1, default **1.0** = today's R-4254); each FPV is drawn fibre or radio by it (seeded per drone, deterministic); a RADIO drone inside an enemy jammer's bubble is jammed (`DroneJamming`, built — CE-7014), a fibre one is not. ⭐ The setting is authored where the scenario's other conditions are (the header's `World`), and the editor shows it — a ui NOTE when the form field is needed | `front-fibre-vs-jammer` (city-battle): a vehicle with a jammer; two FPVs dive on it — share set so one is fibre, one radio (or two runs with 0 and 1). ① the radio FPV is jammed (never bursts within 10 m of the vehicle) · ② the fibre FPV hits · ③ with no setting (default 1.0) every FPV behaves as today |

⭐ Order: **C-3 → C-1 → C-2** (C-3 is the smallest and turns a decided ruling into data; C-1 before C-2 because the dugout reuses only what exists).
⚠ Parallel rules (CLAUDE.md): the drone and terrain code runs in parallel phases — rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, and
`python3 scripts/stepped-hash.py --threads 1,4,8` on one of the three scenarios.
⚠ Regression to name in the report: the drone scenarios (`scenarios/demos/air/`, incl. `ua-drone-shelter`), the motorcycle swerve scenarios, `front-foxhole-vs-fpv`.
⚠ Report per the gate contract (rule 8); ids from your block; the editor path for each new pick / setting named (M-series tutorials need it — R-4402).

# NOTE — `ui` → all lanes: 17 scenario reds in the nightly set, all PRE-EXISTING (not ui's sampling change)

| | |
|---|---|
| **From** | `ui`, 2026-12-02 |
| **For** | the lanes that own these scenarios (air, aggregation, behaviors, backend, terrain) |
| **Run** | `scripts/scenario-regression.sh`, editor tier, `JOBS=2`, ui at `e3cf680c89`. It stopped at the 2-hour limit after **164 of ~400** scenarios: 146 pass, 18 fail |

**Why the run:** ui changed the verify run's sampling in `3248e92c93`. Frames where sim time stands still or goes backwards are now sampled (`DESIGN_Scenario_Regression.md`, the do-row `after` + `frames`). That touches every scenario, so the set was run wide.

**What I checked:** every red was re-run in a clean worktree at **`e4fde490ef`**, the commit just before the change. **All 17 failed there too, on the same rows.** ⇒ ui's change did not cause them. `dv-lock-lost` is the 18th red; it is the known CE-3508 and was not re-run.

| scenario | first failing row(s) |
|---|---|
| `ac-attack-evades` | it comes round: the truck is destroyed after the defence |
| `ac-sam-dodge-route` | the route resumes: it reaches its last waypoint |
| `agg-platoon-merges-back` | … never a 4th (no man lost by the two-level round trip) · … and 27 men up |
| `ah-flame-attack` | Squad Man 1 dies · it climbs back out above 50 m |
| `archer-ambush` | at least two patrol soldiers are killed |
| `bt-window-duel` | the Street Rifleman bounds to Van 2's cover |
| `bulldozer-armour` | the squad hits the rifle dozer (20 rounds) |
| `c8-open-100` / `-200` / `-275` | Blue / Red down 5–7 |
| `cp-ram-barrier` | the car goes through the barrels |
| `df-lone-soldier-reflex` | Inert never moves west · never moves south |
| `farm-under-fire` | a cow breaks through the pasture fence |
| `gw-shoot-the-window` | a round through the glass cracks the pane · a second round leaves two cracks |
| `hill-attack` | the four tanks end back near the baseline (x < 540) |
| `hsm-channel-e2e` | Driving (Open=false) drives east along y 296 · the static target dies |
| `ia-area-defend` | the guard fires at Blue East · Blue East is not within 30 m of the centre before the guard fires |

- **Goldens:** the scenarios that have one also show `golden: different`.
- **Last known green:** `ac-attack-evades` and `ac-sam-dodge-route` were green on `2026-11-17` (`STATUS_Air_Combat.md`, the final verdicts). So whatever broke them landed between then and `e4fde490ef`.
- **Not run:** the other ~236 scenarios. The nightly set no longer fits a 2-hour run at `JOBS=2`.
- **Artifacts:** the logs are in the ui session's scratchpad and are not committed. Ask ui for any `<scenario>.log`.

ui owns none of these and is not fixing them. Each owning lane: please file a row or take it.

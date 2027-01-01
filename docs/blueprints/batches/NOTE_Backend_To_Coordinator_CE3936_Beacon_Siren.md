<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-3936 fixed — the beacon / siren flicker — `2027-01-01`

Steer: [STEER_Coordinator_To_Backend_CE3936_Now.md](STEER_Coordinator_To_Backend_CE3936_Now.md) · design `docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md` §6g (as-built).

**Cause.** `EmergencyRunBehavior.SetBeacon` (the emergency runs and the traffic stop) wrote the beacon + siren bits itself; `LightRuleSystem` — the design's ONE writer of that byte — rebuilds it every frame from the crew's switch + a priority drive ⇒ a car NOT priority-driving (stuck, on scene, stopped behind a speeder) went 3 → 0 → 3 every frame: the ~2 400 changes in 20 min unreal-ig saw in `lc-showcase-square`.

**Fix** (the rule you asked for: driving to an incident — siren; stuck or on scene — beacon only):
- `SetBeacon` writes the crew's SWITCHES: bit 2 (beacon) + a new bit 3 `SirenSwitchBit` (a crew RESPONDING). The rule keeps both; lit while standing, siren whenever it moves.
- ⭐ The flicker had hidden a second gap: the police car drives to its stand with `StronglyPrefer`, not a priority move, so the rule never sounded its siren — the old rows passed on the flicker's one-frame 3. The siren switch covers it.
- Siren hysteresis: on above 0.5 m/s, kept down to 0.2 m/s — a creep in a jam does not wail on-off.
- Bit 3 travels in the same replicated byte (no layout change); the IG reads only the siren bit.

| gate | result |
|---|---|
| rail `CE3936_ASwitchedBeacon_StaysLitWhileStanding_AndTheSirenHoldsThroughACrawl` | red-proved; `VehicleLights` suite 6/6 |
| the 11 scenarios that judge the beacon / siren | PASS `ir-dispatch`, `ir-dispatch-green`, `ir-station-run`, **`lc-showcase-square`**, `lc-showcase-traffic-accident`, `lc-showcase-traffic-stop`, `s6-traffic-stop` |
| rows reworded (same lights, with or without the switch bits) | 11 exact rows `== 3` ⇒ `in [3, 7, 11, 15]`, lc-beacon's bit lists widened (minimal text edits, no reformat) |
| ⚠ RED AT THE BASE TOO — not this change, for you to file | `lc-beacon` "Police 2 never drives without its siren" (6.5 s) · `ir-traffic-accident` "the ambulance takes him to the hospital" · `s6-shoplifter` + `lc-showcase-shoplifter` "the car brings him to the police station / he is handed over" — each run at `8ff1a69e98` in a clean worktree, the same rows red; `who-has.sh` found no row on them |

⭐ **Update 14:45** — tutorial's realism row arrived with your merge and caught one more case: the ambulance paused 5 s at its bay exit (measured over HTTP: 15 → 13 → 15). Added a HOLD: a responding car stopped MID-DRIVE keeps its siren up to 8 s; longer is stuck (beacon only); arrived is silent. ✅ `lc-showcase-square` "REALISM: no beacon or siren goes on and off (CE-3936)" **PASSES**; `s6-traffic-stop`, `ir-dispatch`, `lc-showcase-traffic-stop` PASS. The square's other reds are rows added today by other lanes (the fire engine comes / its firefighters, no policeman lost, no two service vehicles run into each other, CE-13435's paramedic rows) — none judges the lights.

Ids allocated: none.

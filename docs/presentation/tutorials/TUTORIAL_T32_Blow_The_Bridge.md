<!--STATUS
state: LIVE
updated: 2026-12-26 (32.7 back to the chain: Charge Man waits for Layer A's task 1 — CE-6644 fixed) · 2026-12-25 (first walk — ui; PLAN_Tutorials R22, CE-13200)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 4, R22) and its outline; this file is T32's takes
  - ../../designs/engineering/DESIGN_Bridge_Laying.md — OWNS the assault bridge layer, LayBridge and the laid span; §5 BL-S2 the span a charge destroys
  - ../../blueprints/DESIGN_Time_Architecture.md — §20.1: why the chain did not fire in a Preview run-to at 1/60 (CE-6644)
  - ../../DESIGN_Terrain_Editor_UX.md — OWNS the Terrain toolbar (Water) and its sticky tools (CE-6643 here)
-->
# Tutorial T32 — Blow the bridge

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: engineers lay two spans over a river; a sapper carries a charge onto one and blows it; a tank sent across afterwards finds the gap and
goes round by the other span. ⭐ And the orders that time it: a task that waits (*after N min*), a carried charge (*Unit ▸ Carries*), *Detonate charge*.

✅ **Models at the start** (PLAN §1, one run, `JOBS=2`): `bl-blow-the-bridge` · `bl-too-wide` · `bl-recover` — 3 of 3 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 32.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **basic-desert** ▸ OK ▸ `tutorials` ▸ `tut-32-blow-the-bridge` ▸ Create | Open desert. | ✅ |
| 32.2 | 🖥 | wheel out until the whole map shows; *Toolbars ▾ ▸ Terrain* ▸ *Water ▾ ▸ Water* ▸ the water button (*Draw Area*) ▸ click (0, 60) (400, 60) (400, 72) (0, 72) ▸ Enter ▸ the strip's **Select** arrow | A river twelve metres wide. | ✅ (⚠ a world click outside the shown map lands nowhere — zoom out first; ⚠ the tool stayed armed after the strip closed — **CE-6643**, fixed) |
| 32.2b | 🖥 | the river must cross the whole map (600 m) or a column drives round its end: *Water* again ▸ (395, 60) (600, 60) (600, 72) (395, 72) ▸ Enter | — the river reaches both edges. | ✅ (the first 400 m river let the tank round its east end — §2) |
| 32.3 | 🖥 | right-click south of the river ▸ *Add Entity ▸ Friendly… ▸ **Assault Bridge Layer*** ▸ *Place on map* ▸ drag north from (80, 20) and from (140, 20) ▸ Esc; names `Layer A`, `Layer B` | Two bridge layers on the south bank. | ✅ |
| 32.4 | 🖥 | each layer ▸ *Orders ▸ Add task ▸ **Lay bridge*** ▸ *Near bank ▸ Pick Map* (x, 50) ▸ *Far bank ▸ Pick Map* (x, 82) ▸ Apply (x = 80, 140) | Each lays its span across. | ✅ |
| 32.5 | 🖥 | right-click the north bank ▸ *Add Entity ▸ Friendly… ▸ **Rifleman*** ▸ (84, 100) ▸ name `Charge Man`; *Add Entity ▸ Friendly… ▸* search *charge* ▸ **Explosive charge** ▸ (92, 101) | A sapper and an 8 kg charge. | ✅ |
| 32.6 | 🖥 | Charge Man ▸ *Unit ▸ Carries ▸ Add…* ▸ click **Explosive charge 1** in the ORBAT tree | He carries it in his hands. | ✅ (⚠ a click on the charge on the MAP picked nothing — **CE-6642**, fixed; the tree row works — CE-1346) |
| 32.7 | 🖥 | Charge Man ▸ *Orders ▸* **Hold stance** ▸ *then* **when a unit finishes a task** ▸ **Layer A** ▸ task `1` (⚠ the row's amber mark: if Layer A is lost first it never fires) ▸ **Move to location** (80, 76), speed `1.5`, arrival `0.4` ▸ **Detonate charge** `1` s ▸ Apply | When span A is down he walks onto it and fires it. | ✅ `2026-12-26` (the chain; first walked with *after 5.5 min*, §2) |
| 32.8 | 🖥 | right-click ▸ *Add Entity ▸ Friendly… ▸ **M1 Abrams*** ▸ drag north from (60, 20) ▸ name `Tank`; *Orders ▸* **Wait** ▸ *after* `6.5` min ▸ **Move to location** (80, 110), speed `5`, arrival `5` ▸ Apply | A tank, sent across after the blast. | ✅ (*Hold stance* does not fit a tank — *Wait* does) |
| 32.9 | 🖥 | *File ▸ Save*; Play | The spans go out; the sapper walks on and the span drops; the tank finds the gap and turns for the other span. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| 🔴 **CE-6642** a map click never picked a unit | every *pick on the map…* (Carries, Board) waited forever — the click did nothing and said nothing; the picker's crosshair sat at the origin | ✅ fixed: the release decides from its own point |
| 🟠 **CE-6643** a closed tool strip kept its tool armed | the Water tool stayed armed after the Terrain strip closed and swallowed a picker placement | ✅ fixed: closing a strip disarms |
| ⚠ the chain *when a unit finishes a task* | first walked as *Charge Man waits for Layer A's task 1* and *Tank waits for Charge Man's task 3*: the tank never moved (the sapper dies on his own span — his Detonate never "finishes"), and a 1/60-step Preview left the sapper waiting on Layer A though the span was laid | ✅ **CE-6644 fixed `2026-12-26`**: the chain was right — the BRIDGE was never open in a Preview run-to at 1/60 (the obstacle bake's quiet period restarted on every in-flight turbo frame, [Time Architecture §20.1](../../blueprints/DESIGN_Time_Architecture.md)). 32.7 is the chain again (fires at 318 s at 1/60 and 1/6); the TANK keeps *after 6.5 min* — a chain on the sapper's Detonate never fires (he dies on the span), and the editor now marks such a row ⚠ (Mission Plan Editor §5.2 D6) |
| 🟠 a tank stops on a LAID span's ramp | the tank turns for span B, climbs its near ramp (z 1.0) and its move ends there — a tank crosses a PLACED span (`bl-placed-bridge`), squads cross a laid one (`bl-assault-crossing`), no model drives a vehicle over a laid one | [NOTE to backend](../../blueprints/batches/NOTE_Ui_To_Backend_A_Tank_Stops_On_A_Laid_Span.md); the key's two crossing rows wait on it (§3) |
| ⚠ first river too short | drawn 0–400 m on a 600 m map: the tank drove round its east end | a second Water area to the edge (32.2b) |
| P3 | the laid span (TKB 8825) is not in the picker — only a layer lays it · *Carries* sits below *Kit ▸ Equip…* · *when a unit finishes a task* offers the carried charge as its default unit · the Playable *slot* keeps the old name after a rename · the *after* minutes field is 80 px with its label beside it | on CE-6592 |

## 3. The answer key — `scenarios/tutorials/tut-32-blow-the-bridge`

From `bl-blow-the-bridge` and the layer models: both layers lay their spans · the charge bursts after span A is down · the tank never goes onto span A
after the blast · the tank crosses by span B · it reaches the far bank · realism: the tank never drives into the river.

⚠ Left out, waiting on the NOTE: *the tank crosses by span B* and *the tank reaches the far bank* (written and measured). In their place: *the tank turns for
span B — it reaches the span's near ramp after the blast*.

**Result: PASS 6/6** (`2026-12-26`, the chain) — both spans laid 309.75 s; the charge 337 s (the sapper is lost with the span); the tank never near span A after it;
at span B's ramp 416.25 s; never in the river. *(`2026-12-25`, the timers: the charge 348.75 s, span B's ramp 411 s.)*

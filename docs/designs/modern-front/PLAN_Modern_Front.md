<!--STATUS
state: LIVE
updated: 2026-12-16
build-state: DESIGN — a programme frame; each feature gets its own design (with UML) when it is dispatched. D-1…D-6 DECIDED (R-4403, 2026-12-16); MF-1 DISPATCHED (§8).
current-answer: §2 the picture · §3 what the probes measured · §4 the features, each with its feature scenario and its tutorial · §5 the order · §6 decisions (DECIDED) · §7 tracker · §8 MF-1 dispatch
stale-below: nothing
known-rot: none
known-conflict: none — R-4254 ("drones are unjammable") stays the DEFAULT; D-3 (R-4403) makes the fibre-optic share a scenario setting
related-designs:
  - DESIGN_Combat_Ugv.md — combat ground robots (R-4419): the gun and kamikaze robots, the robot cell, drones hunting robots
  - DESIGN_Trench_Fighting.md — trench fighting: TrenchClear / TrenchDefend, the hand-held jammer and direction finding
  - DESIGN_Earthworks_V_Trench.md — the V trench, the board floor and climb links for people (supersedes the 45° banks for people and the ramp-and-shelter dugout)
  - DESIGN_Drone_War_Behaviours.md — the drone war's named behaviours (DroneRecon / DroneFpvHunt / DroneBomberRaid, ShelterFromAir revised, SkyWatch, the kill chain); MF-2a + MF-3a + MF-3b
  - DESIGN_Fighting_Position.md — OWNS MF-1b / D-4's build (B-3): the position, the occupant state, the EQS source
  - ../../RESEARCH_Modern_Battlefield.md — OWNS the researched battlefield (2023–2026) this programme models; its last section lists the rules and parameters
  - PROBES_Trench_Slope.md — the measurements of 2026-12-16 behind §3 (trenches, slopes, foxholes, vehicles)
  - ../group-maneuvers/DESIGN_Assault_Under_Fire.md — OWNS the modern assault (R-4254): find · suppress · obscure · small-group rush · shift; MF-6 extends it with infiltration
  - ../vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — OWNS one vehicle's shoot and scoot / reverse; MF-5's hidden gun builds on it
  - ../vehicle-tactics/DESIGN_Motorcycle.md — OWNS the motorcycle plays (GreyZoneDash, SwarmRaid); MF-4 adds buggy / quad types to them
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the FPV drone's flight and dive; MF-2's kill chain tasks it
  - ../group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-8 planned the FightingPosition (foxhole, trench section) as phase 2; MF-1 builds it
  - ../../DESIGN_Terrain_Height.md — OWNS the height grid and the navmesh slope limits (CE-13003…13006 change them)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS how earthworks carve the ground (CE-13001, CE-13002)
  - ../../presentation/TUTORIAL_Modern_Front.md — OWNS the M-series tutorials (D-6): Build / Watch / Weak spots per layer
  - ../../presentation/TUTORIAL_Editor_House_Defence.md — OWNS the house-defence series T1–T4b (not the M-series)
  - docs/designs/modern-front/DESIGN_Front_Line_Terrain.md — OWNS the terrain `front-line` of §10 (the place, its earthworks, its feature scenario; unreal-ig, CE-13019)
-->
# PLAN — the modern front (CE-13000)

## 1. The request

🔒 User, `2026-12-16`: *"I do not want to use infantry tactics for vehicles"* (R-4400) · *"Yes, we should definitely rescope … the modern
battlefield … with the no man's zones, drones. Ditches"* (R-4401) · *"maybe we are completely missing any kind of trench tactics … the
navigation doesn't take into account the steepness of the hill"* · *"first create a feature scenario for every feature … the tutorial in
parallel … so we do not forget to update the editor"* (R-4402). And backend's R-3130 (user): *"the measure of success is … whether the
soldiers are behaving realistically"* — so every feature scenario below has **strict realism rows** and **outcome rows as bands**.

## 2. The picture — six layers, each standing on the one below

```mermaid
graph TD
  L1["MF-1 Ground: slopes, trenches, dugouts, netted roads"] --> L2
  L2["MF-2 The drone kill chain: seen → reported → struck; weather / night / EW settings"] --> L3
  L2 --> L4
  L2 --> L5
  L3["MF-3 Soldiers vs drones: get down in the trench, sky-watcher, drone gunner, thermal cloak"] --> L6
  L4["MF-4 Light vehicles vs drones: bikes, buggies, quads — dash, swerve, bail out, hide"] --> L6
  L5["MF-5 Armour: taxi, hidden gun, held-back reserve (CE-4993)"] --> L6
  L6["MF-6 Infantry attack and defence: infiltration, gathering, dispersed holes, report-don't-shoot"]
```

*What the picture shows: every tactic above MF-2 only makes sense once "seen" means "struck within minutes" — and MF-1 is first because
the probes (§3) show the ground itself does not yet slow, stop or protect anyone.*

## 3. What the probes measured (`2026-12-16`, city-battle's 1 m grid — [PROBES_Trench_Slope](PROBES_Trench_Slope.md))

| question | measured | verdict |
|---|---|---|
| do earthworks form? | 1 m grid: every preset at full depth · 10 m grid: nothing between posts, or a 20 m 6–11° trough | ✅ / ⛔ CE-13001 |
| a man vs ditch and bank | crosses the 1 m ditch and the 45° berm straight; walks round the at-ditch (banks 63° > his 60°) | ⚠ CE-13002 |
| speed on a slope | 2.0 m/s on the flat, on 25° and on 45° — the same | ⛔ CE-13003 |
| vehicles vs ditch and slope | never cross a ditch or berm, never above 19.6° on a move order — but full 8 m/s on 19°, one 20° limit for all, and standing silently at an unreachable point | ⛔ CE-13004, 13005, 13007 |
| off-navmesh movement | no slope limit in code (manual drive, formation, avoidance, evade) — **the likely source of "every vehicle climbs anything"** | ⛔ CE-13006 (from code) |
| does a foxhole save a man? | the lip stops 64 % of aimed rounds (25 % in the open), but he **stands**, **never fires back**, and **an FPV drives him out** — he dies like the man in the open | ⛔ CE-13008, 13009, 13010 |

## 4. The features — each with its feature scenario (first) and its tutorial (alongside)

Status: ✅ exists · ⚠ partly · ⛔ missing. Scenarios go to `scenarios/demos/modern-front/front-*` (⚠ not `mf-*`: that prefix is the minefield scenarios'), tutorials to `scenarios/tutorials/tut-m*`.

| id | feature | state | feature scenario(s) — the strict realism rows | tutorial + editor path | lane |
|---|---|---|---|---|---|
| **MF-1a** | slope-aware movement: speed falls with grade; people walk ≤ ~35°, scramble ≤ ~45° slowly; vehicle grade per type; the same limits OFF the navmesh | ⛔ (CE-13003–13006) | `front-slope-walk` (a man up 25° / 45° is slower than on the flat; never climbs > 45°) · `front-slope-vehicles` (a tank climbs what a pickup cannot; slower uphill; a possessed / formation drive stops at its grade) | M1 · *Terrain ▸ Earthworks ▸ Raise*, a vehicle's grade in its type | backend |
| **MF-1b** | trench and foxhole as a **FightingPosition** (DA-8 phase 2): the occupant is lowered, crouches / ducks, gets in and out at set points or slowly | ⚠ earthworks form + cover points; ⛔ the position object | `front-foxhole-vs-rifle` (in the hole he crouches, fires back, is hit less than in the open — band over seeds) | M1 · place *Foxhole* / *Ditch*, a squad *Defend* in them | backend + behaviors |
| **MF-1c** | dugout = overhead cover for people; netted road segment | ⛔ | `front-dugout-vs-bomber` (under the dugout a drop does not hit him) | M1 · a new *Dugout* / *Netting* pick | backend + ui |
| **MF-1d** | earthworks on a coarse grid: refuse or refine | ⛔ CE-13001 | `front-earthworks-forms` (each preset's depth at its centre, on 1 m and on 10 m) | the G-37 warning becomes a real choice | backend |
| **MF-2a** | the kill chain: a recon drone's sighting becomes a report; the drone team strikes it after a set delay | ⚠ recon orbit, FPV dive, operator exist; ⛔ the chain | `front-seen-then-struck` (a man seen in the open is struck within the delay band; one in cover is not) | M2 · a *Drone team*, its recon orbit, strike delay | behaviors + backend |
| **MF-2b** | battlefield settings: drone density, strike delay, night / fog / rain grounding drones, EW strength, fibre-optic share (D-3) | ⛔ | `front-weather-grounds-drones` (in fog no strike; at night thermal only) | the *Scenario ▸ Conditions* form | backend + ui |
| **MF-3a** | soldiers vs drones in a trench: get DOWN (not out), sky-watcher calls it, drone gunner engages, the rest freeze under cover | ⚠ AU-7 (shotgun, drone gunners); ⛔ in-trench drill (CE-13009) | `front-trench-vs-fpv` (nobody leaves the trench; the drone gunner fires; survival band beats the open) | M3 | behaviors |
| **MF-3b** | thermal cloak / stillness lowers detection | ⛔ | `front-cloak-vs-recon` (a cloaked still man is not reported; a moving one is) | M3 · a *Thermal cloak* kit item | backend + behaviors |
| **MF-4** | light vehicles vs drones: buggy / quad types on the motorcycle plays; at a dive: swerve, bail out, hide | ⚠ GreyZoneDash, SwarmRaid, MC-4 swerve; ⛔ buggy / quad, bail-and-hide | `front-dash-under-drones` (spacing kept; at a dive he swerves or bails; nobody rides on with a drone on him) | M4 · *GreyZoneDash* order, waypoints, spacing | behaviors + backend |
| **MF-5a** | armoured **taxi**: dash, drop the group in seconds at cover, withdraw | ⛔ (CE-4993) | `front-taxi-drop` (the carrier stops ≤ N s; it never waits in the open; the group is in cover before it leaves) | M5 · route, *Hold: Unload*, return leg | behaviors |
| **MF-5b** | tank as a **hidden gun**: fires on a drone-reported target from a hide, short exposure, relocates | ⚠ shoot and scoot; ⛔ fire on a report | `front-hidden-gun` (never exposed > budget; relocates after firing) | M5 | behaviors |
| **MF-5c** | vehicles held back: a reserve in hides, out only on an order | ⛔ (CE-4993) | `front-reserve-held` (no vehicle in the kill band until ordered) | M5 | behaviors |
| **MF-6a** | infiltration: 1–5-man groups walk, hide, gather near the objective, strike in bad weather | ⛔ | `front-infiltrate` (groups ≤ 5; they hide when a drone is up; they gather before striking) | M6 | behaviors |
| **MF-6b** | dispersed defence: 2–3-man holes ~50 m apart, report to the drone team, rotate at night | ⛔ | `front-hold-sector` (posts dispersed; posts report; drones do the killing) | M6 | behaviors |

⭐ **Every tutorial M1–M6 has three parts** (R-4402): *Build* (the editor steps), *Watch* (its answer key, green), *Weak spots* — each
weakness is its feature scenario above, red until the feature lands. ⛔ A feature with no editor path is itself a finding (ui).

## 5. The order — lean

**MF-1 → MF-2 → MF-3 → MF-4 → MF-5 → MF-6.** MF-1 first: the probes show the ground neither slows, stops nor protects — every later
scenario would measure nothing. Within MF-1: CE-13008 first (a man who never fires back makes every fight scenario meaningless), then
MF-1a (slopes), then MF-1b (the fighting position).

## 6. Decisions — ✅ DECIDED `2026-12-16`: every lean approved (R-4403; user: *"Decisions approved."*)

| # | question | ✅ decided (the lean) | rejected — one line each |
|---|---|---|---|
| **D-1** | slope limits for people | walk ≤ 35° at falling speed, scramble 35–45° at ~0.3 m/s, never > 45° | keep 60°: no one walks up 60° · one limit with no speed fall: the probes' defect |
| **D-2** | vehicle grade | per type in its TKB (tank ~30°, IFV ~30°, wheeled ~25°, pickup ~20°), speed falling with grade, enforced in the movement model too | one 20° layer: a tank and a pickup equal (CE-13005) |
| **D-3** | jamming | the fibre-optic share becomes a scenario setting, default 100 % (today's R-4254 unchanged) | keep a fixed rule: the research shows radio drones are still the majority on some sectors |
| **D-4** | trench | a **FightingPosition** object (DA-8) placed with the earthworks: it lowers its occupant and tells the brain "I am in a hole" | carved ground only: the brain cannot tell a hole from a dip |
| **D-5** | the kill chain's delay | ⭐ AS BUILT (CE-13023, `2026-12-21`): the HQ's `DroneStrikeDelaySeconds`, **default 45 s** (🔒 user: *"shorten the delay to under one minute max"*; RESEARCH: ≤ 1 min on a networked 2026 front) — ⛔ was: a scenario setting, default 3–5 min from report to strike ("design value" — no open measurement, research §3) | instant strikes: the war's tempo is minutes, not seconds |
| **D-6** | where the M-series lives | a second tutorial plan, `TUTORIAL_Modern_Front.md`, beside the house-defence one | append to the house-defence plan: two subjects in one file |

## 7. Tracker

| id | what | lane |
|---|---|---|
| CE-13000 | this programme | coordinator |
| CE-13001 · 13002 | earthworks on a coarse grid; the at-ditch's 63° banks | backend |
| CE-13003 · 13004 · 13005 · 13006 · 13007 | slope ignored by people / vehicles; one vehicle grade; no slope limit off the navmesh; a silent unreachable move | backend |
| CE-13011 | vehicles never tilt with the ground (R-4404: four corner samples, in the simulation, with D-2) | backend |
| CE-13008 | riflemen never open or return fire (cause not traced) | behaviors |
| CE-13009 · 13010 | the drone reaction drives a man out of his foxhole; he stands in it | behaviors |
| CE-4993 | vehicle-unit tactics, re-scoped (R-4401) — becomes MF-5 | behaviors |

⭐ Each MF gets a handoff to its lane that names its feature scenario(s) and expect rows UPFRONT (R-4277) and
its tutorial step; the lane writes the feature's own design with UML (CLAUDE.md) as step 1.

## 8. MF-1 — dispatched `2026-12-16`

⭐ The feature scenarios were written FIRST (R-4402), from the probes, and are red now for the reason each row names — verified `2026-12-16` (one verify run, every control row green): open-fire 0/4 · foxhole-vs-rifle 2/6 · foxhole-vs-fpv 0/1 · slope-walk 4/6 · vehicle-unreachable 1/5 · slope-vehicles 7/7 (green until B-2 adds its grade rows):

| scenario | rows | red now because | owner |
|---|---|---|---|
| `front-open-fire` | 4 — each of two un-ordered pairs at 60 m opens fire within 20 s | CE-13008 (ROE unset ⇒ AtEase) | behaviors |
| `front-foxhole-vs-rifle` | 6 — Reds fire; each Blue returns fire within 10 s; the foxhole man never upright in sight 3 s; the open man never upright in sight 5 s | CE-13008, CE-13010 | behaviors (+ backend's FightingPosition, D-4) |
| `front-foxhole-vs-fpv` | 1 — the foxhole man never more than 3 m from its centre | CE-13009 | behaviors |
| `front-slope-walk` | 6 — control flat; the hill slows him; he still tops it; the 45° berm costs time; the ditch is crossed; the anti-tank ditch is passed | CE-13003 (CE-13002) | backend |
| `front-slope-vehicles` | 7 — control flat; ditches / berms driven round; both hill drives end · ⏳ grade rows wait for a ground-grade cue | CE-13004…13006 | backend |
| `front-vehicle-unreachable` | 5 — the 30° tank drives up 24.7°; sent where it cannot go it drives to the nearest reachable point; the 20° pickup never tops 24.7° | CE-13005, CE-13007 | backend |

⭐ `2026-12-17` (R-4405, user): **in cluster mode the brain (CGF) never reads the terrain or the holes** — the muscle writes "in a fighting position, lip faces X" on the occupant (replicated) and serves "the nearest hole" as an EQS query; every MF feature scenario must also pass in the cluster tier. Behaviors' handoff re-dispatched unstarted with it; backend got [a steer for B-3](../../blueprints/batches/STEER_Coordinator_To_Backend_MF1_B3_Brain_Reads_No_Terrain.md).

⭐ `2026-12-17` (R-4404, user): the hull follows the ground — four corner samples write pitch and roll in the simulation, folded into B-2 as **B-2a** (CE-13011); the backend handoff was re-dispatched unstarted.

Handoffs: [backend](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Modern_Front_MF1.md) ·
[behaviors](../../blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md). Tutorial: [M1](../../presentation/TUTORIAL_Modern_Front.md).
⏳ Not yet dispatched in MF-1: MF-1c (dugout, netting) — the next MF-1 batch. ✅ MF-1d / CE-13001 (earthworks on a coarse grid) is settled by R-11027 (user, `2026-12-17`, unreal-ig lane: every terrain stored at 1 m — CE-11123) — no MF item; re-verified when its terrains land.

✅ `2026-12-17`: **backend's MF-1 DONE** ([report](../../blueprints/batches/REPORT_Backend_To_Coordinator_MF1.md)) — `front-slope-walk` 6/6, `front-slope-vehicles` 13/13, `front-vehicle-unreachable` 5/5; B-3's fighting position built (DESIGN_Fighting_Position). Behaviors' H-1…H-3 not started.

## 9. Trenches for soldiers — filed `2026-12-17` (R-4406)

🔒 User: *"shouldn't we consider the ditches the same? How can a soldier enter the ditch during the attack? How can it get out of it later?"*

⭐ What exists (backend B-3, [DESIGN_Fighting_Position](DESIGN_Fighting_Position.md) §5): a ditch 0.9–1.8 m deep IS a fighting position — a bay
every 2.5 m, a pair facing each bank; a man in one carries `FightingPositionOccupant`; `FindFightingPosition` finds a free one (EQS, R-4405); banks
≤ 45° so a man climbs in and out anywhere (B-1); every vehicle keeps out. ⛔ What did not: anything that USES it on purpose.

| id | the gap | feature scenario (written first, one trench: 590,100 → 650,100, zig-zag via (605,110), (635,110); T4's two squads) | lane |
|---|---|---|---|
| CE-13015 | the defend play takes up the trench's bays | `front-trench-occupy` — ≥ 6 men in bays by 60 s; fires from it; nobody upright in sight 5 s | behaviors |
| CE-13016 | a route prefers the trench floor near an enemy | `front-trench-move` — never in the open between the bays | backend |
| CE-13017 | crouched along it; out together on the move order | `front-trench-move` row 3 · `front-trench-exit` | behaviors |
| CE-13018 | the trench assault drill (cover, grenade, enter, clear, hold) | `front-trench-assault` — red until MF-6 | behaviors (MF-6) |

Handoffs: [behaviors](../../blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Modern_Front_Trenches.md) ·
[backend](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Modern_Front_Trench_Route.md).

📐 **Measured `2026-12-17`** (coordinator verify, `coordinator@b6878b5dd5`, backend's CE-13016 in): `front-trench-occupy` 1/3 (fires ✅; nobody in the bays
⛔ CE-13015; upright in sight ⛔) · `front-trench-move` 3/4 — ✅ **CE-13016 works: he moves and never crosses the open between the bays**; upright in sight ⛔
CE-13017 · `front-trench-exit` 2/4 (in the trench first ⛔ CE-13015; leaves together ⛔ CE-13017) · `front-trench-assault` 2/4 → row (4) now judged only after
an entry (it passed with none): no grenade, nobody enters ⛔ CE-13018. Tutorials 5/5. ⚠ `front-trench-move`'s Red only WATCHES: an attack order put the mover
under fire at once and his contact reaction replaced the move (0 m moved).

## 10. The terrain — `front-line`, 4 × 4 km (R-4407, CE-13019, → unreal-ig)

🔒 User, `2026-12-17`: *"yes, 4x4 km, unreal-ig builds it"*. ⭐ Why a terrain of its own: the front is a 1–5 km grey zone of farmland cut by tree lines, with
villages, trench lines and anti-tank ditches (research §1–§2), and what is seen within 10–25 km is struck in minutes — city-battle is a 1.5 km town, and no other
terrain fits (air-range: empty hills; the rest ≤ 600 m). ⇒ MF-1's feature scenarios stay on city-battle; MF-2 onward and the M-series tutorials use `front-line`. 🔒 *"best of some real place can be mimicked. AI is not good at designing real terrains"* ⇒ imported from a real place (OSM + the Copernicus GLO-30 DEM, the existing OSM pipeline); only the fortifications are authored, along its real tree lines.
[Handoff](../../blueprints/batches/HANDOFF_Coordinator_To_UnrealIg_Front_Line_Terrain.md).

## 11. Backend batch 2 — dugouts, netted roads, the fibre-optic share (`2026-12-17`)

Backend idle after MF-1 ⇒ the backend-only items next: **CE-13020** the dugout (MF-1c) · **CE-13021** the netted road (MF-1c) · **CE-13022** the fibre-optic share
(MF-2b, D-3). Feature scenarios named upfront (`front-dugout-vs-bomber`, `front-netted-road`, `front-fibre-vs-jammer`), written by backend as step 1.
[Handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Modern_Front_Cover_And_Jamming.md). ⏭ The kill chain (MF-2a: report → strike after D-5's delay)
needs behaviors and waits for their MF-1 / trench batches.

### 11.1 The dugout's geometry (CE-13020)

⛔⛔ **SUPERSEDED `2026-12-18` by [DESIGN_Earthworks_V_Trench](DESIGN_Earthworks_V_Trench.md) (R-4410)** — the dugout is now a V-rule foxhole with a 1 m board floor and a THIN roof of branches / a net (it hides, stops nothing); no ramp, no 2 m shelter, no log-earth roof. The drawing below is the new one ([`EARTHWORKS_Layout.py`](EARTHWORKS_Layout.py)); everything after it in this section is HISTORY (the ramp-and-shelter version, built as CE-13020 and reshaped by CE-13036).

#### ⛔ HISTORY — the ramp-and-shelter dugout (`2026-12-17`)

📄 **As built `2026-12-18`:** [DESIGN_Ground_Patches_And_Road_Blockage §4c-2](../../DESIGN_Ground_Patches_And_Road_Blockage.md) — the per-side skirt (`GroundShape.SideSkirts`), the union of the two holes, the 0.7 m `log-earth` roof and its blast resistance (CE-3583).

🔒 User: *"What the shape of the hole with roofed shelter will be? How can we give it to the Unreal if we don't know the shape? We need to design it.
We can have some simplified design. … The hole shelter must be usable by AI game players and must provide cover from drones."*

⭐ **The shape (the drawing is generated by the rule itself — [`EARTHWORKS_Layout.py`](EARTHWORKS_Layout.py) prints the 1 m-grid checks):** a
**fighting hole** in front (today's foxhole: 1 m deep, he fires over the lip — a fighting position), a **2 m shelter** behind it under a solid
timber **roof prism** (0.7 m, 1 m past the rim at the back and sides), joined by a **ramp** (the shelter's front skirt, 3 m); the shelter's back
and sides steep (1 m skirt ≈ 63°). Ground = the deeper of the two holes, each `d · smoothstep(1 − n)`, `n = max over sides (excess ÷ that side's
skirt)`. 📐 Checked on the 1 m grid at the worst alignment: every step on the walk from the shelter to the open ground ≤ 45° (the navmesh's limit),
the shelter walls ≤ 63.4°, headroom 2.0 m (agent 1.8 m), the fighting hole 1.0 m deep. **Unreal** gets the ground as the existing `HeightPatch`
(U-21) and the roof as a scenario `TerrainPart` prism — ⛔ not drawn by the IG yet (NOTE to unreal-ig).

⛔ **SUPERSEDED (same day):** one 2 m hole with an open side and a `slab` roof — a slab stops no fragment (backend's measurement, [§4c-2](../../DESIGN_Ground_Patches_And_Road_Blockage.md)).

![Earthworks for people](EARTHWORKS_Layout.svg)

*What the picture shows that prose hid:* how a man USES it — he fires from the front hole, goes DOWN THE RAMP under the roof when a drone comes,
and leaves through the front hole; the roof covers only what must be covered, and the only NEW terrain code is the per-side skirt (the shelter's
steep back and sides).

| decision | why |
|---|---|
| ⭐ one pick → **three parts**: ① the fighting hole (the foxhole as built) · ② the shelter (Ditch mode, 2 m) · ③ a timber `prism` roof (backend's DG-1) | a `slab` stops no fragment (`QueryFireCore` traces ground + prisms only, backend §4c-2); the front hole keeps the fighting position (FP-1) |
| ⭐ the shelter's back and sides steep (skirt 1 m), its front a 3 m ramp; the fighting hole as today (1.5 m skirts) | user: steep walls under the roof, a climbable way in; 📐 walk ≤ 45°, walls ≤ 63.4° |
| ⭐ ground = the deeper of the two; each `n = max over sides (excess ÷ skirt)` — rectangular contours | ⛔ the max of per-edge Euclidean weights fans a gentle slope into a steep wall (1.72 m where 1.0 m was meant, computed) |
| ⭐ roof u −2…2.5, v ±3 (4.5 × 6 m), z 0…+0.7, **its base set to the natural ground** (a prism's default base is the LOWEST ground under it — the shelter floor, which would fill the shelter) | headroom 2.0 m ≥ the 1.8 m agent; 1 m past the rim so it rests on untouched ground |
| ⭐ the heading points at the enemy (the fighting hole's side); the shelter is behind | a 30° drone through the ramp sees 1.15 m of the shelter floor, not its back |

⛔ Not measured, the scenario proves it: the floor under the roof stays navmesh-walkable (agent 1.8 m high, 0.3 m radius — `RecastNavmeshBaker.cs:70-75`).
⏭ Later, its own item: the same per-side banks for ordinary foxholes and trenches (changes every earthwork scenario).

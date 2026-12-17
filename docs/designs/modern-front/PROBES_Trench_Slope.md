<!--STATUS
state: HISTORICAL
updated: 2026-12-16
current-answer: the whole file — a MEASUREMENT record (probes run 2026-12-16 on coordinator); the programme that uses it is PLAN_Modern_Front.md
stale-below: nothing
related-designs:
  - PLAN_Modern_Front.md — OWNS the programme these probes feed (§3)
  - ../../DESIGN_Terrain_Height.md — OWNS the height grid and the navmesh slope limits measured here
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS how earthworks carve the ground (GroundPatches)
-->
# Probes: trenches, steep slopes, foxholes (CE-4969 research, measured 2026-12-16)

These are measurements only. Nothing was fixed or committed. Build: `coordinator@a8fc61a5e9`, Debug ClusterRunner (built 20:07). Every number below comes from a deterministic
`--mode editor --headless --verify <probe> --verify-capture` run. The golden records position and health every 1 s. Ground profiles come from a live editor
(`GET /terrain/levels`, port 8133, scenario loaded for edit).

- **Probes:** `scenarios/tmp-ce4969/probe-{q1-city,q1-desert,q23-city,q3b-city,q4-duel,q4-duel60,q4-attack,q4-drone}/` (scenario.json, checks.json, golden.json). They are untracked and excluded by git. Copies are staged in `data/shared/scenarios/tmp-ce4969/`.
- **Generators and analysers:** `/tmp/claude-0/-home-user-HROT/397f8868-1602-5897-b0b9-1916096d8b2c/scratchpad/probes/` (`gen.py q1.py q23.py q3b.py q4.py gold.py track.py prof.py hts.py`).
- **Verify logs and reports:** the same folder, `out-q123/`, `out-q3b/`, `out-q4/`, `out-q4a/`.
- **Graph queries run (codebase-memory CLI):**
  - `search_graph name_pattern=".*(GroundPatch|GroundShap|Earthwork|TerrainFeatureTemplate|GroundEffect|HeightPatch).*" label=Class` returned 6.
  - `.*(LineOfSight|GroundOccl|TerrainOccl|SightNow|GroundBlock|HeightOcc).*` returned 40 (LOS tests).
  - `.*(NavmeshPath|PathRequest|PathPlanner|NavLayer|AgentLayer|StraightLine|Fallback).*` label=Class returned 11.
  - `.*ShelterFromAir.*` returned 20.
  - `.*(Stance|Prone).*` label=Class returned 30.
  - Index coverage could not be checked through the CLI.
  - Grep was also used for slope, grade and climb in `CarKinem/` and `Tkb/`.

## Height grids of the terrains (the coordinator asked for this list)

| terrain | height source | cell |
|---|---|---|
| **city-battle** | `city-battle-ground.heights` (HRTH v1, 1501 × 1501, origin 0,0) | **1 m** |
| basic-desert | `.height.asc` 61 × 61 | **10 m** |
| highway-rest | `.height.asc` 41 × 31 | 10 m |
| air-range | `.height.asc` 21 × 21 | 100 m |
| berlin, bt-range, cqb-village, cqb-village-green, demo-city, demo-city-green, farm, indirect-fire-range, roadblock-street, solid-yard, test-town, wide-corridor | none (flat `groundZ`) | a scenario with ground shapes gets a flat grid of max(1, ⌈extent/2048⌉) m, so 1 m (`TerrainWorldMerge.cs:141-156`) |

city-battle is flat at z 2.0 except for one dome hill: peak (1404, 736) at z 40. The slope is above 20° over x 1328–1479, y 658–817, with a maximum of **24.7°** (computed from the store).
basic-desert's steepest slope is 17.2° (the ridge, y 180–190), so it has **no ground steeper than the vehicle layer's 20°**. highway-rest's steepest is 1.3°.

---

## Q1: Do earthworks form?

**Setup.**
- Each earthwork is a 40 m E-W line (TkbType 8818, `TerrainFeature {Kind 13, Template, Pad}`): at-ditch, ditch, berm, and berm with Pad 3 (3 m high). The foxhole is a point with heading 90.
- **city-battle:** at (560–600, 60/90/150/180) and a foxhole at (580, 120).
- **basic-desert:** the same layout at x 20–60 with the lines ON post rows (y 20, 50, 80, 110, 140), and at x 80–120 with them 5 m BETWEEN post rows (y 25…145).
- A probe man walks onto each centre line. His surface z is what the movement model stands him on.

| earthwork (preset) | city-battle, 1 m: profile across | desert, line on a post row | desert, line between post rows |
|---|---|---|---|
| at-ditch 4 × 2 m | ✅ **2.0 m deep**, flat 4 m floor (58–62), banks 2 m wide; steepest 1 m cell **56°** | ⚠ 2.0 m deep but a **20 m-wide V** (0 → −2 → 0 over y 10–30), banks 11° | ⛔ **0.00 m**, did not form |
| ditch 2 × 1 m | ✅ 1.0 m deep, floor 89–91, banks 45° | ⚠ 1.0 m, 20 m-wide V, 5.7° | ⛔ 0.00 m |
| foxhole 2 × 1.5 × 1 m | ✅ 1.0 m deep (man at z 1.03 in it) | ⚠ 1.0 m, a 20 × 20 m bowl, 5.7° | ⛔ 0.00 m |
| berm 3 × 1.5 m | ✅ +1.5 m, 29° flanks | ⚠ +1.5 m, 8.5° | ⛔ +0.04 m |
| berm with Pad 3 | ✅ +3.0 m, 45° flanks | ⚠ +3.0 m, 16.7° | ⛔ +0.27 m |

**Verdicts.**
- ✅ On city-battle (1 m), and on every terrain without a grid (they get a 1 m flat grid), every preset forms at its full depth.
- ⛔ On a 10 m grid the result depends on where the line falls relative to the grid posts. A line on a post row becomes a wide, gentle trough (no cover, a 6–11° slope). A line between post rows does not form at all.

**Why.** `GroundShapes.Apply` patches POSTS only (`GroundPatches.cs:535`, `grid.Patched(c0, r0, c1, r1, …)`). The ditch skirt is 0.6 × depth + 0.3 m (`:494-498`), which is shorter than the 10 m post spacing. The editor warns only when the cell is over 1.5 m (`GroundEffect.cs:37`, G-37).
- Note: the desert man's z at load was −0.40. The loader grounds entities onto the shaped ground (R-249).

**At-ditch banks at the infantry limit.** The bank formula gives 1.5·d/(0.6·d + 0.3): **63°** for an at-ditch, against infantry's **60°** (`RecastNavmeshBaker.cs:71`). On the 1 m grid the steepest sampled cell was 56°.
- Measured: the City AT-ditch probe man did NOT go straight in. He walked 42.5 m, entered near the ditch's east end (597.9, 56.5) and walked along the floor to the centre.
- G-38 assumes ditch walls of "~45°, walkable for infantry". That holds for the 1 m ditch (45°, entered straight) and not for the at-ditch.

---

## Q2: Man vs ditch / steep bank (city-battle, ordered speed 2 m/s, `MoveToLocation`)

| man | order | path vs straight line | z range | horizontal speed | arrival |
|---|---|---|---|---|---|
| Man Ditch | across 1 m ditch | 20.4 / 20 m, **straight across** | 2.0 → 1.0 → 2.0 (1-s grades −16°, +27°) | 2.0 m/s throughout | t ≈ 13 s |
| Man AT | across 2 m at-ditch (40 m long) | **48.9 / 20 m**: to (733.9, 295), crossed near the east end, back | min 0.96 (crossed the shallower end, ±16°) | 2.0 m/s | t ≈ 27 s |
| Man Berm | over 3 m berm (45° flanks) | 20.4 m, **straight over** | 2.0 → 5.0 → 2.0 (1-s climbs **+37°/+33°**, −41°) | **2.0 m/s up and down** | t ≈ 13 s |
| Man Flat | 105 m on the flat | 105.3 m | 2.0 | 2.00 m/s (median) | t ≈ 55 s |
| Man Hill | 105 m up the hill's west flank, (1290, 736) → (1395, 736), z 5.0 → 39.6 | 105.2 m, straight | grade rising 8° → **25°** (t 32–35) | **2.00 m/s every second, the same as on the flat** | t ≈ 55 s (the same as flat) |

**Verdicts.**
- ✅ Path choice: men cross 1 m ditches and berms directly and avoid the 2 m at-ditch's long bank. Both are plausible.
- ⛔ **Speed ignores slope.** Horizontal speed is identical on 0° and 25° ground, and on a 45° berm flank. Along the slope that is 2/cos 25° ≈ 2.2 m/s, so the man is *faster* uphill.
- ⛔ **Infantry walks any slope up to 60°** with no cost: the navmesh limit is 60° (`RecastNavmeshBaker.cs:71`).

**Why.**
- `HumanGait.Integrate` moves `pos += fwd * state.Speed * dt` in 2-D (`HumanGait.cs:61-78`, `:74`). Z is the surface under the new point (`CarKinematicsSystem.cs:978-980`).
- A grep for slope, grade or climb in `CarKinem/` finds no speed term.
- The only vertical rule for a person is `MaxStepDown` = 1 m per step (`CarKinematicsSystem.cs:985`, `HumanGait.cs:38`). A slope never triggers it: per-tick drops are centimetres. This closes the Terrain Height §6 "NOT VERIFIED" row: the rule does not fire on slopes (Man Berm descended 41°, Man AT 2 m).

---

## Q3: Vehicles vs ditch / slope (city-battle, ordered 8 m/s; M1 Abrams TKB 100, Technical TKB 104)

| vehicle | order | path vs straight line | z | 1-s grade along track | speed |
|---|---|---|---|---|---|
| Tank AT | across a 60 m at-ditch | **101 / 60 m**, round the west end (702, 192) | 2.0 constant | 0° | 8 m/s |
| Technical AT | across another at-ditch | 92.7 / 60 m, round the east end | 2.0 | 0° | 8 m/s |
| Tank Berm3 | over a 3 m berm (45°) | 91.3 / 50 m, round the east end | 2.0 | 0° | 8 m/s |
| Technical Berm | over a 1.5 m berm (29°) | 101 / 50 m, round the west end | 2.0 | 0° | 8 m/s |
| Tank Flat | 110 m flat | 110.4 m | 2.0 | 0° | 8.0 m/s, t ≈ 18 s |
| Tank Hill | (1290, 700) → (1400, 700), the straight line crosses 23° | **144 / 110 m**, curved south to y 656 | 4.8 → 37.4 | **max 19.4°** (ground under track max 19.6°) | **7.9–8.0 m/s on 15–19° ground**, t ≈ 23 s |
| Technical Hill | (1290, 770) → (1400, 770) | 153.6 / 110 m, curved north to y 816 | 4.9 → 38.1 | max 19.1° | 7.6–8.0 m/s |
| Tank Into Ditch / Tank Onto Berm / Technical Onto Berm / Tank & Technical Steep Flank (q3b) | a destination OFF the vehicle mesh: the at-ditch floor, a 3 m berm top, a point on the 24.7° flank | **0 m; never moved** in 60 s | — | — | 0 |

**Verdicts.**
- ✅ With `MoveToLocation`, vehicles never cross a ditch or berm and never climb above 20°. They route around: the navmesh Vehicle layer is 20° and 0.3 m step (`RecastNavmeshBaker.cs:82-87`), and ditches carry the crater area (`NavDoorways.cs:107`).
- ⚠ An off-mesh destination leaves the vehicle **standing silently**. It is not "nearest reachable point", and the journal was not read.
- ⛔ **No slope speed.** An M1 climbs 19° at the full 8 m/s ordered (29 km/h). A technical keeps 8 m/s too.
- ⚠ **One limit for every vehicle.** The tank and the technical share the 20° layer. No TKB grade parameter exists (grep for MaxGrade, climb or gradient in Tkb and CarKinem returned nothing).

**Where the user's "every vehicle can go up" can come from (not measured).** In the movement model itself the only vehicle rule is the "wall" test: a rise of more than `VehicleMaxStepM` 0.5 m **in one tick** and steeper than `VehicleMaxClimbSlope` 1.0, i.e. 45° (`CarKinematicsSystem.cs:1027`, `:1303`; `HullClearance.cs:176`). At 8 m/s a tick moves 0.13 m, so no terrain slope trips it. Any vehicle movement NOT planned on the navmesh therefore has no slope limit at all. That includes manual or possessed driving, formation slots, avoidance swerves and the ShelterFromAir evade legs.

---

## Q4: Does a foxhole save a man? (city-battle; Rifleman TKB 200, default `BasicInfantrySop`)

### Duel, nobody ordered (probe-q4-duel 150 m, q4-duel60 60 m)
- Two stationary pairs.
- **0 rounds** were fired in 150 s, and also at 60 m (live check).
- Everyone perceives (2 contacts each) and enters `FightFromCover (Reaction, Contact)`, but `WeaponPosture` stays `AtEase`.
- ROE reads `FireUnset … (set by Unmarked)`.
- ⚠ An un-ordered man never opens fire. Tutorial 1 works only because the attacker has `Order.Attack`.

### Duel, each Red given `Order.Attack` on his Blue (probe-q4-attack, 150 m, the tut-1 plan pattern)
- Blue Foxhole: foxhole at (620, 60), z 1.0. Blue Open: at (960, 60), z 2.0. The Reds are 150 m north.

| | Blue Foxhole | Blue Open |
|---|---|---|
| rounds aimed at him | 22 (9.9–31.8 s) | 24 (1.1–27.6 s) |
| `StoppedByTerrain` | **14 / 22** (7 `Expired`) | 6 / 24 (16 `Expired`) |
| hits | 1, at **30.9 s** (25 → 0, one hit killed) | 2, at **18.1 s** (25 → 12.5) and 26.6 s (→ 0) |
| dead at | **32 s** | **28 s** |
| fired back | **never** (posture AtEase, 210 rounds left) | **never** (`FightFromCover` ended Failure at 5.8 s, then idle) |
| stance / position | stood still at the foxhole floor | stood still |

**Verdict.**
- ✅ The foxhole lip does stop rounds: 64% stopped by terrain against 25% in the open, through the fire query's ground trace (`TerrainWorld.cs:1284`, also sight at `:931`).
- ⚠ Survival improved only from 28 s to 32 s, from one duel each. The defended man stands upright, never fires and never goes lower.
- ⛔ A man under aimed fire with a known contact does not return fire.

### FPV drone (probe-q4-drone; TKB 403 `AirPlatformAttack`, the ua-drone-shelter pattern, from 460 m at 60 m)

| | Blue Foxhole | Blue Open |
|---|---|---|
| reaction | 1.99 s `ShelterFromAir (Reaction, UnderFire)` after AirThreat. 4.99 s "move … to (643, 27) (**Flee**)". **Climbs out of the foxhole** (t 10: z 1.0 → 2.0) and runs 64 m into the open | identical (mirror track) |
| blast | 19.5 s, 3.4 m from him | 19.5 s |
| dead at | **20 s** (25 → 0) | **20 s** |

**Verdict.**
- ⛔ The foxhole is worth nothing against a drone: the man leaves it.
- `ShelterFromAir` is the vehicle exposure-cycle behaviour (CE-2165 V8). It looks for OVERHEAD cover and otherwise EVADES in legs (`ShelterFromAirNodes.cs:60-66`, `:117`, `:130`). Nothing makes a man stay low in a hole.

---

## Defects found (each one line, ready as a tracker row)

1. **10 m grid:** ditches, at-ditches, foxholes and berms do not form when drawn between grid posts (0.00 m on basic-desert). On a post row they become a 20 m-wide 6–11° trough. `GroundShapes.Apply` patches posts only (`GroundPatches.cs:535`). The G-37 warning is the only guard.
2. **At-ditch banks are 63° by formula** (0.6·d + 0.3 skirt, `GroundPatches.cs:494-498`), above infantry's 60°. Men walk to the ditch's end instead of crossing; this contradicts G-38's "~45° walkable".
3. **Infantry speed ignores slope.** 2.0 m/s horizontal on flat ground, on a 25° hill and on a 45° berm flank. The integrator is 2-D (`HumanGait.cs:74`).
4. **Vehicle speed ignores slope.** An M1 and a technical climb 19° at the full ordered 8 m/s (`CarKinematicsSystem` has no grade term).
5. **One 20° climb limit for every vehicle**, with no per-type grade (`RecastNavmeshBaker.cs:82`, VehicleParams layer). A tank and a pickup are equal.
6. **The movement model has no slope limit.** The vehicle "wall" rule needs a rise above 0.5 m in one tick (`CarKinematicsSystem.cs:1027`, `:1303`), so any non-navmesh movement (manual drive, formation, avoidance, evade) climbs anything. Inferred from code, not measured.
7. **A vehicle ordered to an off-mesh point stands still silently.** Ditch floor, berm top and a 24.7° flank all gave 0 m moved in 60 s (probe-q3b).
8. **Riflemen with the default SOP never open fire on a seen enemy** (0 rounds at 150 m and 60 m), and a man under aimed fire never returns it (probe-q4-attack).
9. **`ShelterFromAir` drives infantry out of a foxhole** into the open (flee legs). The foxhole man dies at the same second as the man in the open (`ShelterFromAirNodes.cs:117`, `:130`).
10. **A man in a foxhole stands upright** (no lower stance observed) and is killed by one hit at 150 m, 4 s later than the man in the open.

## Not measured, and why
- **Manual or possessed driving, formations, convoys, avoidance pushes up slopes.** They need a possession or formation script; defect 6 is from code only.
- **The vehicle navmesh's ditch area on a 10 m grid where the ground did not form** (does the invisible ditch still block vehicles?). No vehicle probe was run on basic-desert.
- **Stance values over time.** The golden has no stance field and no Stance component exists on the entity. Only `WeaponPosture` (AtEase) and the brain journal were read live.
- **Statistics for Q4.** One duel per condition, deterministic. The 28 s vs 32 s difference is one sample, not a rate.
- **A slope steeper than 25° on real terrain.** None exists. The 45° berm (Pad 3) is the steepest the tools allow: `Raise` skirt ≥ 1.5 × height (`GroundPatches.cs:58`, V-16).
- **Why an off-mesh order stands still.** The journal of the q3b vehicles was not read.

---

## Q1 re-measured `2026-12-17` — basic-desert now at 1 m (CE-11123, R-11027)

| earthwork | desert, line on an old post row | desert, line between old post rows (was 0.00 m) |
|---|---|---|
| at-ditch | ✅ −2.0 m | ✅ −2.0 m |
| ditch | ✅ −1.0 m | ✅ −1.0 m |
| foxhole | ✅ −0.99 m | ✅ −0.99 m |
| berm | ✅ +1.5 m | ✅ +1.5 m |
| berm Pad 3 | ✅ +3.0 m | ✅ +3.0 m |

*(the probe man's z on each centre line, `probe-q1-desert` golden at t 40, `coordinator@7c97e067d6`.)* ⇒ CE-13001 closed: the coarse-grid failure is gone because no
terrain is coarse any more.

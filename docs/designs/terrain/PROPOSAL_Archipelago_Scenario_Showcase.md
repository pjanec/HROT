<!--STATUS
state: LIVE
updated: 2026-12-27
build-state: DESIGN
current-answer: §2 the catalogue (what each scenario shows, and whether it is AUTHOR-ONLY or a BUILD) · §3 the five new builds · §4 what to do first
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Archipelago_Showcase.md — OWNS the terrain itself (the three real islands, the cuts, the sea bed); its §5 owns the four TERRAIN scenarios. This proposes the SHOWCASE set that rides on it
  - ../naval/DESIGN_Fighting_Aboard.md — OWNS the gunboat duel this reuses
  - ../air-attack/DESIGN_Air_Operations.md — OWNS the air show, the drop and the airfield work
  - ../airborne/DESIGN_Airborne_Insertion.md — OWNS the canopies and the sticks
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the submarine
  - ../naval/DESIGN_Vehicles_With_Decks.md — OWNS the ferry's ramp and deck
-->
# PROPOSAL — what the ARCHIPELAGO can show *(aero, `2026-12-27`)*

🔒 **User, `2026-12-27`:** *"what scenarios we can run there from all the features we are having, including some new ones like speedboat chasing and shooting at
each other, helicopter chasing in between the towers, ferry transporting people and vehicles, aerobatic aircraft doing maneuvers with colored smokes, attacks from
sea to the land, aircraft landing, dropping from aircraft, parachuters, basically everything."*

## 0. ⭐ The headline: FOUR of the six things you named ALREADY EXIST

📐 **Measured against [`CAPABILITIES.md`](../../CAPABILITIES.md), not assumed** — ⚠ two of my own greps returned FALSE NEGATIVES first
(`Parachut|Canopy` → 0 files, because the code says `Descent`; `Aerobat|Airshow` → 0, because it is called *"Air show"*). ⛔ The grep was wrong; the capability list was right.

| what you asked for | ⭐ status | what already runs |
|---|---|---|
| **aerobatics with coloured smoke** | ✅ **BUILT** | loops, rolls, half Cubans, split-S, knife-edge, inverted passes, **coloured smoke switched at the waypoints**; a leader flies a whole programme in formation — V loop, head-on cross, heart, diamond roll, five-way burst, *"all on the second and never closer than 9 m"* ▶ `as-solo` · `as-trio` · `as-full-show` |
| **parachutists / dropping from aircraft** | ✅ **BUILT** | a stick of eight from a release point upwind ▶ `ua-airborne-drop`; steerable canopies flying a drawn route into wind ▶ `ab-canopy-route`; HAHO / HALO teams landing together ▶ `ab-haho-team` · `ab-halo-team`; a **C-130 dropping VEHICLES over its ramp**, men by the side doors, the squad freeing and mounting them ▶ `ab-c130-heavy-drop-raid` |
| **ferry carrying people and vehicles** | ✅ **BUILT** | a car drives into line, waits for the ramp, drives up through the wash and parks ▶ `nv-ferry-jeep-round-trip`; the Cinderella berths stern-first and takes a squad and a jeep ▶ `os-carrier-loads`; men walk aboard over a gangway ▶ `gw-gangway-boards` |
| **aircraft landing** | ✅ **BUILT** | the 3° approach, the go-around, the wind rule, the claim on the strip ▶ `af-landing` · `af-go-around`; coming home out of ammunition ▶ `af-sortie`; **and Peleliu's REAL 1 829 m runway is in the terrain** |
| **attacks from the sea onto the land** | ✅ **BUILT** | landing craft beaching and the well emptying ▶ `nv-landing-craft-beach-standing`; the wave plan, beach lanes and a covering gunboat ▶ `sr-ship-raid-quiet` · `sr-gun-run`; a submarine putting a team ashore ▶ `us-land-the-team` |
| **speedboats chasing and shooting** | ⚠ **HALF built** | the **shooting** is built — two gunboats duel, keep the enemy on the beam, change course and speed, turn away when hurt ▶ `gb-duel`, and the Swift works round to an RHIB's blind quarter ▶ `gb-duel-vs-rhib`. ⛔ The **CHASE** — a pursuit at speed through the channels — is §3 A |
| **helicopters between the towers** | 🆕 **NEW** | §3 B — ⛔ the one genuinely missing piece, and the one that needs a measurement before it can be costed |

⇒ 🔒 **Most of this showcase is AUTHORING, not engineering.** ⭐ That is the point worth making to anyone being shown it: the archipelago is a stage for a
catalogue that already works.

## 1. ⭐ Where each scenario goes — minimal data first *(R-4446)*

⛔ **Never on the 20 × 20 km `archipelago`** — that terrain is the PERFORMANCE check (`ar-loads`) and nothing else.

| cut | what it is | what it hosts |
|---|---|---|
| `arch-karst` | the James Bond / Ko Panyi tower cluster, a deep pool, a reef (~4 × 3 km) | the boat chase, the helicopter run, the submarine, the fast-rope onto the stilt village |
| `arch-peleliu` | the real runway + the WWII landing beaches (~4 × 3 km) | every air scenario, the beach assault, the drops |
| `arch-lipe` | Ko Lipe, 992 real buildings, piers (~2.5 × 2 km) | the ferry, the civilians, the resort raid |

## 2. ⭐⭐ THE CATALOGUE — 26 scenarios, by what they show

### 2a. On the water *(`arch-karst`)*

| scenario | what it shows | build |
|---|---|---|
| `ar-speedboat-duel` | two gunboats duel between the towers — each gunner picks his own target, they keep the enemy on the beam and turn away when hurt | ✅ author (`gb-duel`) |
| `ar-speedboat-chase` | ⭐ **the one you asked for**: a smuggler runs, a patrol boat pursues through the channels, closing and firing | 🆕 §3 A |
| `ar-rhib-blind-quarter` | the Swift works round to the quarter an RHIB cannot fire from | ✅ author (`gb-duel-vs-rhib`) |
| `ar-man-overboard` | a man knocked off the rail goes into the sea and the boat runs on without him | ✅ author (`gb-man-overboard`) |
| `ar-sub-refuses-the-reef` | a Type 209 ordered across the reef plans round by the deep pool | ✅ planned (§5 of the terrain design) |
| `ar-sub-lands-the-team` | she surfaces, rubber boats appear alongside, the team lands and goes inland | ✅ author (`us-land-the-team`) |
| `ar-usv-raid` | sea drones sail in, release FPVs through the hatch, fire and detonate | ✅ author (`usv-harbour-attack`) |
| `ar-swim-between-islands` | an ordered crossing between two close islands, hauling out on the far shore | ✅ author (`nv-archipelago`) |

### 2b. In the air *(`arch-peleliu`, and the bay for the display)*

| scenario | what it shows | build |
|---|---|---|
| `ar-airshow-over-the-bay` | ⭐ **the display**: loops, rolls, half Cubans, knife-edge, **coloured smoke on the waypoints**, over the karst | ✅ author (`as-solo`) |
| `ar-airshow-formation` | the full programme in formation — V loop, head-on cross, heart, diamond roll, five-way burst | ✅ author (`as-full-show`) |
| `ar-peleliu-recovery` | a flight lands on the real 1 829 m runway, claims spots, one goes round | ✅ author (`af-landing` + `af-go-around`) |
| `ar-peleliu-launch` | a pair taxis into wind off the real pads and departs | ✅ author (`af-takeoff`) |
| `ar-island-drop` | a stick of eight jumps onto the island and assembles | ✅ author (`ua-airborne-drop`) |
| `ar-canopy-onto-the-beach` | steerable canopies fly a route and turn into wind to land on Orange Beach | ✅ author (`ab-canopy-route`) |
| `ar-halo-onto-the-tower` | a four-man HALO stack lands together on a karst top | ✅ author (`ab-halo-team`) |
| `ar-heavy-drop` | a C-130 drops vehicles over its ramp, the squad frees them, mounts and drives off | ✅ author (`ab-c130-heavy-drop-raid`) |
| `ar-heli-between-the-towers` | ⭐ **the one you asked for**: a low run threading the karst | 🆕 §3 B |
| `ar-air-assault-island` | troops ride in, get out only once it lands, it lifts off after the last man | ✅ author (`ua-air-assault`) |
| `ar-fast-rope-stilt-village` | eight men rope onto Ko Panyi's roofs in under 8 s and form a ring | ✅ author (`ua-fast-rope-roof`) |
| `ar-downed-pilot-at-sea` | a pilot ejects, a medic carries him to the helicopter | ✅ author (`ua-eject` + `ua-air-rescue`) |
| `ar-island-sam` | a SAM on a ridge paints a strike; the jet beams it and drops flares | ✅ author (`sam-site` + `ac-sam-dodge`) |
| `ar-dogfight-over-the-sea` | an F-16 and a MiG merge over open water; skill decides | ✅ author (`ac-dogfight-1v1`) |

### 2c. Sea to land *(`arch-peleliu`'s beaches)*

| scenario | what it shows | build |
|---|---|---|
| `ar-beach-landing` | landing craft beach on the real Orange Beach, the well empties, the village is taken | ✅ planned (§5) |
| `ar-wave-assault` | ⭐ the full picture: a wave plan, beach lanes, a gunboat shifting fire as the boats close | ✅ author (`sr-ship-raid-quiet` + `sr-gun-run`) |
| `ar-ferry-jeep-and-passengers` | ⭐ **the ferry**: a car drives aboard over the ramp, men walk on over the gangway, she sails and unloads | ✅ author (`nv-ferry-jeep-round-trip` + `gw-gangway-boards`) |
| `ar-carrier-offshore` | a helicopter launches, comes home to wherever she sailed and lands on her moving deck | ✅ author (aero's own `nv-carrier-*`) |

## 3. 🆕 THE FIVE NEW BUILDS — **what is actually missing**

| # | what | why it is new | my lean on cost |
|---|---|---|---|
| **A** | ⭐ **a boat CHASE** — a pursuer that closes on a fleeing boat and shoots on the run | `gb-duel` makes two boats FIGHT (beam-on, turn away when hurt); ⛔ nothing makes one PURSUE a fleeing one through a channel. ⭐ `Hunt` / `HunterSop` exist for men — ⚠ **unmeasured** whether a boat can take them | **small-to-medium**, and the first step is one measurement, not code |
| **B** | ⭐ **a helicopter through the towers** | ⚠ Auto-GCAS pulls a JET off a ridge; ⛔ I found **nothing** that keeps a HELICOPTER off a near-vertical karst face at low level. ⚠ The towers are a HEIGHT FIELD (terrain), not buildings — so GCAS *may* already cover it | ⛔ **unknown until measured**: fly one down a channel on `arch-karst` and see. That measurement is cheap and settles the cost |
| **C** | a smoke trail that reads over WATER | the display's coloured smoke is built; ⚠ whether it reads against a bright sea is a LOOK question nobody has checked | cosmetic; a look at one frame |
| **D** | a civilian ferry crowd on `arch-lipe` | civilians and crowds exist; ⛔ no scenario puts them on a pier with vehicles | authoring + a small crowd script |
| **E** | the 20 km performance check with a real show on it | ⚠ §5 says `ar-loads` is plan-only, *"no long travel"* — ⛔ a FULL show on the big terrain is a different, unmeasured load | measure after the cuts are green |

## 4. ⭐⭐ WHAT I WOULD DO FIRST — in order, and why

| # | step | why first |
|---|---|---|
| **1** | ⭐⭐⭐ **generate `arch-karst` once (deliberately, not inside a run — §4a), then the ONE measurement**: fly a helicopter down a karst channel | 🔒 it is the only unknown in the whole list, and it decides whether **B** is an afternoon or a programme. ⛔ Everything else is authoring, so nothing else is blocked by it |
| **2** | ⭐ **author the three CROWD-PLEASERS that already work** — `ar-airshow-over-the-bay`, `ar-speedboat-duel`, `ar-ferry-jeep-and-passengers` | ⭐ they need **no engineering at all** and they are the three a visitor remembers. ⇒ a showcase exists within a day |
| **3** | the rest of §2 by theme, each with its `checks.json` rows (R-4277) | ⭐ every one reuses a green scenario's authoring |
| **4** | **A** (the chase), once its measurement says how | the only medium-sized build you named |
| **5** | `ar-loads` on the 20 km, last | ⛔ the performance check is meaningless until the cuts are green |

### 4a. ⛔ MY "THE TERRAINS ARE NOT BUILT" WAS WRONG — **they exist; I had simply never generated them here** *(user, `2026-12-27`: "Terrains with archipelago exist, see terrain lane")*

📌 **The false finding and its cause.** I measured `assets/terrain/arch-*/` at **1 file, ~14 KB** against `coast` at **91 MB, 9 files**, and concluded the cuts were
unbuilt. ⛔ **Wrong.** 📐 `git ls-tree` shows **NO terrain is committed** — every one tracks only its `preview.jpg` / `terrain.json` metadata (19 `terrain.json`,
16 `preview.jpg` across all terrains). 🔒 **`coast` is 91 MB on this VM because I GENERATED it by running scenarios; the archipelago dirs are thin because I never
have.** ⇒ **I compared a generated terrain with an ungenerated one and read it as built vs unbuilt.**

| ⭐ what is actually true, measured | |
|---|---|
| ⭐ **the cuts are DEFINED** | `arch-karst.synth.json`, `arch-peleliu.synth.json`, `arch-lipe.synth.json` |
| ⭐⭐ **the REAL-island v2 is real, and its sources are FETCHED** | `assets/terrain-input/archipelago-sources/` holds `kolipe.osm`, a Copernicus **DEM `.tif`** and a **WorldCover `.tif`** ⇒ §0's OSM + Copernicus + ESA pipeline is not a plan, it has data on disk |
| ⭐⭐ **terrain is actively building them now** | `b44e04cd` **CE-5509** *"Peleliu's runway fills its treeless band; woods held 20 m back"*, and the CE-5505…CE-5508 apron / export work before it |
| ⭐ **they generate on demand** | the input's own `$doc`: *"generated by the scenario suite when missing"* — like every terrain |

⇒ ⛔ **There is NO terrain blocker.** ⭐ **What is genuinely absent is the thing this proposal is**: 📐 **zero scenarios on either branch reference an `arch-*`
terrain** (`git grep` for the terrain field, `aero` and `terrain`) ⇒ the stage is built and nothing is staged on it.

⚠ **The one caution that survives**, and it is about COST, not existence: the first generation of a cut is a terrain build, and 📌 `CE-14034` measured a build
(~170–220 s) against the harness's **30 s** no-progress kill ⇒ ⭐ **generate each cut ONCE, deliberately, before authoring against it** — never first inside a
scenario run.

⇒ ⭐⭐ **§4 step 1 is therefore NOT a question for terrain.** It is: generate `arch-karst` once, then fly the helicopter down a channel (the single unknown, §3 B),
and author the three that need no engineering.

## 5. ⭐⭐⭐ IS IT PHYSICALLY REALISTIC AMONG THE TOWERS? — **measured, and the answer shapes the scenario** *(user, `2026-12-27`)*

🔒 **User:** *"If we want speed boat chasing and helicopter duel or speedboat vs helicopter is that realistic, i mean the speed of helicopter and speedboat is such
environment among the towers?"*

### 5.1 📐 The numbers, from the engine's own type data

| craft | top speed | turn rate | **turn radius** | width it needs to weave (2r) | source |
|---|---|---|---|---|---|
| **Speedboat** | 18 m/s (35 kn) | 30 °/s | **34 m** | **69 m** | `NedTkbCatalog.cs` `Boat_Speed` |
| **Assault RHIB** | 17 m/s | 35 °/s | **28 m** | **56 m** | `Boat_AssaultRhib` |
| **CB90** | 20 m/s (39 kn) | 25 °/s | **46 m** | 92 m | `Boat_Cb90` |
| **Swift** (patrol) | 13 m/s | 12 °/s | **62 m** | 124 m | `Boat_Swift` |
| ⭐ **UH-60** | **70 m/s (136 kn)** | 30 °/s | **60 m** *(authored `TurnRadiusM`)* | **120 m** | `NedTkbCatalog.cs:2119` |
| ⚠ UH-60 **at full speed by the formula** | 70 m/s | 30 °/s | **134 m** | **267 m** | `Flight.cs:72` — `MaxSpeedMps / TurnRateDeg` |

### 5.2 ⭐⭐ The three facts that decide every scenario here

| 🔒 | |
|---|---|
| ⭐⭐⭐ **the small boats are the AGILE ones** — a RHIB turns inside **28 m**, a speedboat **34 m** | ⇒ ⭐ **a channel of ~70 m lets a speedboat weave at full throttle.** Phang Nga's channels are comfortably that ⇒ 🔒 **the boat chase is not just realistic, the towers are exactly the terrain that flatters it** |
| ⛔⛔ **the helicopter is nearly FOUR times faster** (70 vs 18 m/s, **3.9 : 1**) | ⇒ ⛔ **a stern chase is not a contest** — it closes the gap in seconds and then **OVERSHOOTS**. ⭐ A pursuit between them can only ever be the helicopter making **passes**, never following |
| ⚠ **and at cruise it does not FIT** — 267 m of width at full speed | ⇒ ⭐ **to manoeuvre among towers it must SLOW DOWN to roughly boat speed**, where its circle shrinks toward the authored 60 m. 📌 That is exactly what real low-level flying does, so the constraint is a feature, not a limitation |

### 5.3 ⭐⭐⭐ So: realistic — but it is an ASYMMETRIC hunt, not a duel

⛔ **"Speedboat vs helicopter" as an even match is NOT realistic** and the engine's numbers say so plainly. ⭐ **What IS realistic — and is the better scene —**
is the shape real maritime interdiction takes:

| ⭐ the helicopter | ⭐ the boat |
|---|---|
| makes **firing passes** and **orbits** — 📐 one full orbit at 60 m radius takes **5.4 s** | **weaves between the towers to break the gun's line** — 📐 it crosses the helicopter's whole turn circle in **6.7 s** |
| must slow to roughly the boat's speed to stay among the towers at all | uses the towers as **cover**: the engine already models line-of-fire and cover, so a tower between them genuinely stops the shot |
| ⚠ holds **30 m AGL** (`HoverHeightM = 30`) — about the height of the karst tops | ⭐ its advantage is the one thing the helicopter cannot do: **turn inside 34 m without slowing** |

⇒ 🔒 **The two timings above are what make it a contest**: the boat crosses the helicopter's turning circle (6.7 s) in about the time the helicopter needs to come
round for another pass (5.4 s). ⭐ **That is a genuine cat-and-mouse, and it falls out of the measured numbers rather than being tuned for.**

### 5.4 ⭐ What this changes in the catalogue

| scenario | ⭐ revised shape |
|---|---|
| `ar-speedboat-chase` (§3 A) | ⭐ **boat vs boat is the real chase** — two craft of similar speed (a speedboat fleeing a CB90: 18 vs 20 m/s, a slow overhaul) ⇒ ⛔ do NOT make the pursuer a helicopter |
| `ar-heli-hunts-the-boat` (NEW, replaces any "duel") | ⭐ the asymmetric hunt of §5.3: passes and orbits against a boat using the towers as cover. ⚠ **It needs §3 B first** — nothing yet keeps the helicopter off a tower |
| `ar-heli-between-the-towers` (§3 B) | ⭐ **and now it has a SPEED to fly**: ⛔ not 70 m/s (needs 267 m), but ~20–25 m/s, where its circle approaches the authored 60 m |

⚠ **What is NOT measured**: the actual gaps between the generated karst towers — ⛔ the synth caps an islet at **1 km²** and the design places *"1 island + 12 islets
in a 4 × 4 km box"*, but the real OSM outlines decide the channels. ⇒ ⭐ **the one generation of `arch-karst` (§4a) answers it**, and the numbers above say what to
measure: **is there a 70 m lane for the boat, and a 120 m one for the helicopter?**

## 6. ⛔⛔ MEASURED ON THE GENERATED TERRAIN — **the karst cut is NOT a tight maze** *(aero, `2026-12-27`)*

⭐ `arch-karst` generated with `hrot-terrain-synth --preset arch-karst` *(~3 min; the real pipeline — it reported `phangnga: 4 buildings, forest 235.1 ha OSM + 37.0
ha WorldCover, sand 1.3 ha`, so §0's OSM + WorldCover v2 IS built and running)*. 📐 Measured on its 1 m height field, 4670 × 3579 m, sea level 0.

### 6.1 What is there

| | |
|---|---|
| land / water | **14.3 % land**, 85.7 % water · heights **−54 m to +313 m** *(the designed deep bed, and genuinely tall karst)* |
| land masses | **9 of ≥ 0.2 ha**: ⛔ **ONE dominant island of 172 ha (1.6 × 1.6 km)**, then 41 ha, 14 ha, and six true tower-sized islets of **0.2–4 ha** |
| cluster water | 8.33 km² within 500 m of land; **median lane 480 m**, 5th percentile 57 m |

### 6.2 ⛔⛔ The gaps — **exact, shore to shore**

```
  63.1 m   #1 - #8     ⛔ TOO TIGHT for both (a speedboat needs 69 m to weave)
 314.0 m   #3 - #6     both fit
 364.2 m   #1 - #4     both fit
 371.7 m   #2 - #3     both fit
 505.4 m   #2 - #9     both fit
 ... every other pair is wider still
```

🔒 **There is exactly ONE narrow pass in the whole cut, and it is too tight even for the boat. Every other gap is 314 m or more.**

### 6.3 ⭐⭐⭐ So the answer to *"is it realistic among the towers?"* has TWO halves

| | |
|---|---|
| ⭐ **the SPEEDS are fine** — §5 stands | a speedboat turns in 34 m, the helicopter corners at 60 m ⇒ **both fit comfortably in a 314 m gap**, and the helicopter no longer needs to slow for clearance |
| ⛔⛔ **but the TERRAIN does not give the scene** | 🔒 **"weaving between towers" does not exist here.** The islets ARE tower-sized (0.2–4 ha) but they are **300 m–1 km apart** ⇒ what this cut actually offers is **a chase in open water with islands as scenery**, not a channel maze. ⚠ That is a fine scene — it is simply not the one the design promised (*"impressive speed boat runs and chasing"*) |

⇒ ⚠ **My §5.2 line — *"Phang Nga's channels are comfortably that"* — was ASSUMED from the real bay, not measured. The generated cut says otherwise.** ⭐ The
physics in §5 is unaffected; what changes is the stage.

### 6.4 ⭐ What to do — my lean, for terrain

| option | |
|---|---|
| ⭐⭐ **A — a denser source box** *(my lean)* | the inset is Phang Nga **8.24–8.34 N, 98.47–98.53 E**; ⚠ it yielded one 172 ha mass plus scattered islets. ⭐ The bay's famous dense cluster is tighter than this box caught ⇒ **re-cut the box around the Ko Hong / Ko Phanak group**, where islets sit tens of metres apart. ⛔ Cheap: a box change, not a pipeline change |
| **B — accept it** | author the chase as **open-water, islands as cover** — it works today and needs nothing |
| ⛔ **C — place synthetic islets** | ⛔ against §0's *"real shapes, not synthetic"* ruling |

⚠ **What I have NOT checked**: whether `#1` (172 ha) is a merge of several real islets by the DEM/coastline step, or genuinely one island in that box. ⭐ If it is a
merge, that is a pipeline finding for terrain and would change option A's answer.

## 7. ⭐⭐⭐ KO THALU MEASURED — **it IS a maze**, and what that means for the jet ski *(aero, `2026-12-27`)*

⭐ Regenerated after terrain's `827cf205` (**CE-5510**, *"arch-karst moved to the Ko Thalu cluster"*). 📐 Same method as §6: 1 m height field, 4009 × 3690 m.

### 7.1 ⛔ The difference is night and day

| | old karst box (§6) | ⭐ **Ko Thalu** |
|---|---|---|
| gaps **under 69 m** (a speedboat cannot weave) | **1** | ⭐⭐ **6** |
| the tightest | 63 m | ⭐ **6.7 m and 7.0 m** — two islets all but touching |
| then | 314 m | **51 · 57 · 62 · 62 m**, then 187 m |
| heights | −54 … +313 m | −51 … +252 m |

🔒 **Ko Thalu delivers what the old box did not: a cluster you must thread, with six genuine passes and two that nothing can take.** ⭐ My §6 lean (re-cut the box)
is CLOSED by terrain's own change — ⛔ and their choice is better than the group I suggested.

### 7.2 ⛔⛔ But the jet ski's advantage is NOT what I expected — **two guesses killed by measurement**

| my guess | 📐 measured | verdict |
|---|---|---|
| *"a jet ski turns tighter"* | ⛔ **the engine turns every hull at its own `TurnRateDeg`, so radius = v / ω** ⇒ at the SAME speed a speedboat and a ski turn the SAME. ⚠ The RHIB (35 °/s) is actually the most agile hull in the game | ⛔ **false** |
| *"it escapes over shallows the boats cannot cross"* | ⛔ **the designed bed shelves too steeply**: a 0.25 m ski reaches **99.6 %** of the water, a 1.25 m Swift **97.2 %** ⇒ the "ski lane" is a **0.30 km² fringe (2.4 %)** along the shores, not a route | ⛔ **false** |

### 7.3 ⭐⭐ What the jet ski really brings — and it makes a BETTER race

📐 Through a 51–62 m gap **every** craft must slow to the same radius *(r ≤ gap/2 ⇒ ~12–15 m/s at a boat's turn rate)*. ⇒ 🔒 **the gaps are a leveller, not an
advantage.** ⭐ **The edge is getting back up to speed afterwards:**

| | jet ski *(proposed)* | speedboat | CB90 |
|---|---|---|---|
| top speed | **28 m/s** | 18 | 20 |
| ⭐⭐ **acceleration** | **6 m/s²** | 2.5 | 2 |
| draught | 0.25 m | 0.40 | 0.90 |

⇒ ⭐⭐⭐ **A twisty course through Ko Thalu's six gaps rewards ACCELERATION, not top speed** — the ski re-accelerates **2.4×** harder out of every turn. ⛔ On open
water the speedboat closes again. 🔒 **That is a real racing dynamic and it falls out of the measured gaps, not out of tuning.**

### 7.4 ⭐ Proposed hull — **motion only; unreal owns the dimensions** *(user, `2026-12-27`: "Jet ski being prepared by unreal, will tell us the dimensions")*

```csharp
.WithHull(TkbEntityTypes.Boat_JetSki, new HullParamsDto
    { MaxSpeedMps = 28f, TurnRateDeg = 30f, AccelMps2 = 6f, DraughtM = 0.25f })
```

| ⭐ why each number | |
|---|---|
| **28 m/s** (~100 km/h) | a performance PWC; ⭐ fastest hull in the game, by 40 % over the CB90 |
| **30 °/s** | ⚠ r = 53 m at full speed ⇒ **1.5 g** — hotter than the fleet's ~1 g (speedboat 0.99, CB90 1.13, RHIB 0.84), ⭐ defensible for a light hull whose rider leans, ⛔ but it is the one number I would want a second opinion on |
| **6 m/s²** | ⭐ **the load-bearing one** — it is what makes §7.3's race work |
| **0.25 m** | ⚠ realistic, but measured as **nearly worthless on this terrain** (§7.2) ⇒ ⛔ do not build a scenario on it |
| ⛔ **geometry, mass, seats** | **unreal's**, when the model lands |

### 7.5 ⭐ The four jet-ski scenarios you named

| scenario | what it shows | needs |
|---|---|---|
| `ar-ski-race` | ⭐ a timed run through the six Ko Thalu gaps — **acceleration decides it**, not top speed | the hull + a route; ⚠ **no race/lap feature exists** — judge it as a time-to-waypoints scenario |
| `ar-ski-chase` | smugglers on skis, a CB90 in pursuit: ⭐ they gain in the gaps, she closes on the open legs | the hull; ⭐ the `Hunt` behaviour is the candidate (⚠ unverified for boats, §3 A) |
| `ar-ski-lands` | a ski runs up a beach and the rider dismounts | ⭐ beaching exists (`nv-beach`); ⚠ a rider dismounting to foot is the gangway/embark path — **check it covers a one-man open hull** |
| `ar-ski-attack` | armed skis make a run at a moored ship | ⭐ gunners on boats exist (`gb-two-guns-two-targets`); ⚠ a one-man hull that is BOTH helm and gunner may not be expressible — **the one thing to check before promising it** |

⚠ **Not measured**: whether a 6.7 m gap is even navigable by the boat mesh *(the water network may not thread it)*, and whether `Hunt` takes a boat. ⭐ Both are
one short run each, on a terrain that now exists.

## 8. ⛔⛔⛔ THE MEASUREMENTS — **the maze is in the TERRAIN but NOT in the ROUTING** *(aero, `2026-12-27`)*

### 8.1 ✅ `Hunt` does NOT take a boat — but `BoatDuel` already closes, so the chase needs no new behaviour

| 📐 measured | |
|---|---|
| ⛔ **`Hunt` is people only** | `HunterBehavior.cs:70` — `Classes = { "Infantry", "SecurityForce", "Civilian" }` ⇒ **§3 A's candidate is dead** |
| ⭐ a boat's WHOLE menu is five | `BoatDuel`, `BoatSupportByFire`, `DroneLaunchSwarm`, `FollowRoute`, `MoveToLocation` (class `SurfacePlatform`) ⇒ **no pursuit behaviour exists** |
| ⭐⭐ **but `BoatDuel` CLOSES** | `BoatDuelBehavior.cs:19` — *"outside the band it closes with him 50° off … in the band it runs with him on the beam"* (band 600–900 m) ⇒ 🔒 **a chase is authorable TODAY: `BoatDuel` on the pursuer, `FollowRoute` on the quarry.** ⭐ §3 A drops from *"a build"* to **authoring** |
| ⚠ what is still missing | a pursuit that wants to **intercept or board** rather than fight — ⛔ no boarding-at-sea behaviour exists |

### 8.2 ⛔⛔⛔ The boat's water network CANNOT thread the tight gaps — **measured on the imported terrain**

⭐ Imported Ko Thalu *(99 MB, 23 922 navmesh tiles, **226 s** — ⚠ and that is `CE-14034` in one line: the harness kills at 30 s)*, then ran two probes:

| probe | a route planned? | **passes the gap?** | reaches the far side? |
|---|---|---|---|
| `zz-gap-51` — across the **51 m** gap | ✅ | ⛔ **NO** | ✅ |
| `zz-gap-7` — across the **6.7 m** gap | ✅ | ⛔ **NO** | ✅ |

🔒 **It goes AROUND, both times** — it gets there, but never through.

### 8.3 ⭐⭐⭐ And the log says exactly why

```
[Terrain] open-water grid for 'arch-karst': 81 x 74 cells of 50 m (CE-5092)
```

🔒 **The boats' open-water route grid is 50 m cells.** ⇒ ⛔ **a 51 m gap is ONE cell and a 6.7 m gap is none** — ⭐ **any channel narrower than a couple of cells
(~100–150 m) does not exist for boat routing, however real it is in the terrain.**

| ⛔ what this costs the showcase | |
|---|---|
| ⛔⛔ **every "through the gaps" scenario fails today** — the ski race, the ski chase, the speedboat chase through the maze | ⭐ **and NOT because of the craft**: the hull, the draught and the turn radius are irrelevant. ⚠ **A jet ski would route round them exactly as the speedboat did** |
| ⭐ what still works | everything in open water: the duel, the gun run, the landing, the ferry, all the air scenarios. ⭐ The islets remain **cover and scenery** — the engine's line-of-fire already uses them |
| 🔒 **the irony worth stating** | ⭐ terrain's CE-5510 gave us the dense cluster the design asked for, and **the routing grid is what cannot use it** ⇒ ⛔ the showcase's best scene is blocked one layer below the terrain |

⇒ ⭐⭐ **Filed as `CE-14038`** for whoever owns `CE-5092`: a finer near-shore route grid, or a shore-band water network like the swimmers', is what the dense
archipelago needs. ⛔ **Not aero's to build** — but it is aero's finding, and it changes what can be promised.

⚠ **The two probes are COMMITTED RED, deliberately** (`zz-gap-51`, `zz-gap-7`), as the evidence. ⛔ They are diagnostics, not feature tests — ⭐ delete them when
the grid changes, and their `(P2)` row is the one that should turn green.

## 9. ⛔⛔⛔ §8 CORRECTED — **I reported the FALLBACK as the limit** *(user, `2026-12-27`: "What 50m limit? Isnt the area an 1m inset?")*

🔒 **The user was right to push back, and §8.3's conclusion does not follow from §8.2's observation.**

| 📐 what is actually there — TWO routers | |
|---|---|
| ⭐⭐ **① the boats' NAVMESH LAYER** — `NavLayerMask.Naval = 4u` | the small craft's layer, built from **the terrain's real water** (the 1 m data), kept clear of the bank by half a beam. ⭐ `Ship = 16u` is the deep-draught one |
| ⭐ **② the open-water grid, 50 m** (`CE-5092`) | reached only through `NavalMotion.cs:841`'s **`?? PlanOnOpenWater(...)`** ⇒ ⛔ **it is the FALLBACK**, for when the layer gives nothing — exactly what `NavalMotionTests.CE5092_ASmallCraftWhoseLayerGivesNothing_FallsBackToTheOpenWaterRoute` pins |

⇒ ⛔⛔ **"the grid is 50 m, therefore a narrow channel cannot be routed" is WRONG.** ⭐ A boat should plan on the FINE layer; the coarse grid is what it falls back to.

| ⭐ what survives, and what does not | |
|---|---|
| ✅ **the OBSERVATION stands** | the speedboat really did go round the 51 m and 6.7 m gaps, planning a route and reaching the far side — that was measured |
| ⛔ **the EXPLANATION does not** | ⭐ the real question is **why it fell back to the open-water route at all** — did the Naval layer not cover those channels? was it not baked? is it kept clear of the bank by more than the gap allows? ⚠ **I did not ask.** I saw a 50 m grid in the log and stopped |
| ⚠ **and the probes are now unrunnable** | they named `arch-karst`, which terrain's `CE-5510` has **deleted** in favour of `arch-phawt` ⇒ they must be re-pointed and re-run before anything is claimed |

⭐ **`CE-14038` is re-opened as a QUESTION, not a blocker**, and terrain's note has been corrected. ⛔ **Nothing in §2's catalogue should be treated as blocked until
the re-measurement on `arch-phawt` says so** — ⚠ and terrain has since added `ar-speedboat-between-towers`, whose `(F1)` asserts the plan **takes the channel**,
which is evidence AGAINST my §8 reading.

🔒 **The lesson, recorded because it is the same shape as two earlier misses today:** ⭐ **a log line that explains an observation is not the same as the
explanation.** ⛔ I had one fact (a 50 m grid exists) that FIT the symptom, and I stopped looking — the exact *"stop on fit, not on coverage"* failure this
repo's own rules name.

## 10. ✅ KO PHAWT MEASURED — **every channel is wide; the question is MOOT for the showcase** *(aero, `2026-12-27`)*

⭐ Terrain's `58e8baa6` replaced Phang Nga with **Ko Phawt** (Mergui Archipelago, Myanmar) — `arch-karst` is **deleted**, the terrain is **`arch-phawt`**,
5393 × 6580 m at 1 m. 📐 Generated and measured by §6's method:

| | |
|---|---|
| land / water | 16.6 % land · heights **−55 m to +224 m** |
| ⭐⭐ **the gaps, exact, shore to shore** | **136 · 152 · 164 · 168 · 207 m**, then 404 m and wider |

🔒 **Nothing is narrow.** ⇒ ⭐ **every craft fits everywhere**: a speedboat needs 69 m, a helicopter 120 m, and **the tightest channel here is 136 m.**

| ⭐ what that settles | |
|---|---|
| ✅ **the showcase is UNBLOCKED** | ⛔ my `CE-14038` blocks **nothing** on the terrain we actually have ⇒ the chase, the ski race and the heli run are all authorable on `arch-phawt` |
| ⭐ **and it is consistent with terrain's own scenario** | `ar-speedboat-between-towers` asserts the plan **takes the channel** — ⭐ with 136 m channels that should simply work |
| ⚠ **the old question is now UNREPRODUCIBLE** | `arch-karst` is deleted, so *"why did the boat fall back to the open-water route on a 51 m gap?"* **cannot be re-measured** ⇒ ⭐ it stays an open question for any FUTURE tight terrain, ⛔ not a live defect |
| ⭐ **the useful residue** | 🔒 **the two-router fact** — the `Naval` navmesh layer first, the 50 m open-water grid as the fallback (`NavalMotion.cs:841`) — ⭐ that is worth knowing whoever next designs a tight-water scene, and it is what my §8 got wrong |

⇒ ⭐⭐ **`CE-14038` should be closed as MOOT-and-unreproducible**, not as fixed. ⚠ **Its original explanation was wrong (§9) and its observation cannot be
repeated** — ⛔ carrying it as an open blocker on another lane would be the worse error.

### 10.1 ✅ CONFIRMED BY RUNNING TERRAIN'S OWN SCENARIOS

```
PASS  ar-speedboat-between-towers  (89 s)
        ✅ (F1) the plan is whole and TAKES THE CHANNEL between the south and east islands   ← the row in question
        ✅ (F2) it reaches the far side · (R1) never aground · (R2) its move never fails
        ✅ (R3) never crosses the long south / east / middle island
        ✅ load ≤ 30 s · load ≤ 4096 MB
PASS  ar-sub-refuses-the-reef      (89 s)
```

🔒 **A boat plans THROUGH a Ko Phawt channel, measured, not predicted.** ⇒ ⭐ **§8's reading is finished**: the showcase's water scenes have no routing problem,
and `CE-14038` is rightly closed moot.

⚠ **One contrast worth noting, not chased**: the harness **generated the terrain itself in 38.7 s** and imported it on first use, and the run still passed its
`load ≤ 30 s` row. 📌 That is the same shape as `CE-14034` *(a terrain build voiding a run against a 30 s kill)* **not biting here** ⇒ ⭐ CE-14034 may be narrower
than its row claims. ⛔ Not re-opened on one contrary observation — ⚠ noted so the next session checks rather than assumes.

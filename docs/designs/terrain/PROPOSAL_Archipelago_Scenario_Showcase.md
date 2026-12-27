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
| **1** | ⭐⭐⭐ **the ONE measurement**: fly a helicopter down a karst channel on `arch-karst` | 🔒 it is the only unknown in the whole list, and it decides whether **B** is an afternoon or a programme. ⛔ Everything else is authoring, so nothing else is blocked by it |
| **2** | ⭐ **author the three CROWD-PLEASERS that already work** — `ar-airshow-over-the-bay`, `ar-speedboat-duel`, `ar-ferry-jeep-and-passengers` | ⭐ they need **no engineering at all** and they are the three a visitor remembers. ⇒ a showcase exists within a day |
| **3** | the rest of §2 by theme, each with its `checks.json` rows (R-4277) | ⭐ every one reuses a green scenario's authoring |
| **4** | **A** (the chase), once its measurement says how | the only medium-sized build you named |
| **5** | `ar-loads` on the 20 km, last | ⛔ the performance check is meaningless until the cuts are green |

### 4a. ⛔ MEASURED, and it gates everything above: **the terrains are NOT BUILT YET**

📐 `2026-12-27`:

```
assets/terrain/arch-karst    1 file,  12K   ← a committed preview.jpg, nothing else
assets/terrain/arch-peleliu  1 file,  16K
assets/terrain/arch-lipe     1 file,  16K
assets/terrain/archipelago   1 file,  16K
assets/terrain/coast         9 files, 91M   ← what a BUILT terrain looks like
```

🔒 **Each archipelago directory holds only its `preview.jpg`.** ⇒ ⛔ **not one of these scenarios can run today.**

| ⭐ what that does and does not mean | |
|---|---|
| ⭐ **it is not necessarily a blocker** | the inputs exist (`archipelago.synth.json`, `arch-*.synth.json`) and say *"generated by the scenario suite when missing"* ⇒ the terrain is **built on demand** from its preset the first time a scenario asks for it |
| ⚠ **but which version is generated is UNVERIFIED** | the `.synth.json` names `preset: archipelago` — the **SYNTHETIC** generator — while the design's §0 v2 says **real islands (OSM + Copernicus) OVERRIDE** that generator. ⛔ **I have not checked whether the real-island composer is built**; that is terrain's to answer |
| ⚠ **and the first generation is slow** | 📌 `CE-14034`: a terrain build against the harness's 30 s no-progress kill is how three lanes lost runs this week ⇒ **generate each cut ONCE, deliberately, before authoring against it** |

⇒ ⭐⭐ **The honest first step is therefore smaller than §4 step 1**: ask terrain whether the v2 composer is built, and generate one cut. ⛔ Everything in §2 waits on that, and no estimate above should be read as "this week" until it is answered.

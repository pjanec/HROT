<!--STATUS
state: LIVE
doc-type: GENERATED from docs/capabilities.json by scripts/capability-catalogue.py — edit the JSON, not this file
current-answer: the whole file
related-designs:
  - CAPABILITIES.md — the readable feature list (the "sell"); this file is the complete, machine-checked set
  - DESIGN_Scenario_Regression.md §23 — smoke is designed to cover every feature here
-->
# Capability catalogue — every feature, its capabilities, and the scenarios that prove them

Derived from every scenario's description and check rows. ⚠ = no proving scenario is small (≤ 30 entities and ≤ 180 s) — smoke needs one written.

| mechanism | feature | what | capabilities | small |
|---|---|---|---|---|
| aggregates | `AGG-COMBAT` | Aggregate units fighting | 8 | 6 |
| aggregates | `AGG-COMMAND-MARCH` | Commanding and marching aggregate units | 5 | 5 |
| aggregates | `AGG-SPLIT-MERGE` | Units switching between aggregate and individual men | 7 | 6 |
| air | `AIR-COMBAT` | Fighter air combat and missile defence | 12 | 9 |
| air | ⚠ `AIRFIELD-OPS` | Airfield take-off, landing and taxiing | 10 | 0 |
| air | `CARRIER-OPS` | Aircraft carrier operations | 8 | 6 |
| air | `FLIGHT` | Flying aircraft over terrain and in displays | 7 | 4 |
| air | `GROUND-AIR-DEFENCE` | Ground air defence | 4 | 4 |
| air | `HELI-TROOP-LIFT` | Helicopter insertion and pilot rescue | 8 | 8 |
| air | ⚠ `PARACHUTING` | Parachute drops | 13 | 1 |
| animals | `ANIMALS` | Animals and hunting | 8 | 8 |
| buildings-doors | `DOORS-UNDERGROUND` | Doors, bunkers and dugouts | 7 | 7 |
| civilians-crowds | `CHECKPOINT-ESCALATION` | Checkpoints and escalation of force | 5 | 5 |
| civilians-crowds | `CIVILIAN-LIFE-FEAR` | Civilians going about life and fleeing danger | 9 | 9 |
| civilians-crowds | `RIOT-CONTROL` | Protests, riots and police lines | 8 | 8 |
| command-orders | `DEFEND-AREA` | Defending an area | 4 | 2 |
| command-orders | `ORDERS-AND-COMMANDERS` | Orders, missions and commander seats | 8 | 6 |
| command-orders | `SCENARIO-AUTHORING-TOOLS` | Runtime force insertion and blueprint behaviours | 7 | 7 |
| command-orders | `SUPPORT-REQUESTS` | Calling for fire and support | 8 | 5 |
| devices | `CREWED-WEAPONS` | Crewed and automatic weapons | 5 | 5 |
| devices | `DEVICE-OPERATION` | Operating handheld and mounted devices | 16 | 16 |
| devices | `REPLICAS-MALFUNCTIONS` | Physical replicas and device malfunctions | 6 | 6 |
| drones | `COMBAT-DRONES` | FPV and recon drones in combat | 14 | 13 |
| drones | `DRONE-LINK-JAMMING` | Drone radio links and counter-drone jamming | 6 | 6 |
| drones | `TRAINEE-DRONE-FLIGHT` | A trainee flies a drone with a ground station | 11 | 11 |
| fire | `AIR-TO-GROUND-ATTACK` | Aircraft attacking ground targets | 5 | 5 |
| fire | `ANTI-ARMOUR` | Vehicle armour and weapon choice | 10 | 10 |
| fire | `ARCHERY-MOUNTED` | Bows, crossbows and mounted warriors | 9 | 9 |
| fire | `BOAT-DAMAGE-SINKING` | Boat damage and sinking | 5 | 5 |
| fire | `FLAME-WEAPONS` | Flame weapons and burning | 18 | 17 |
| fire | `FRIEND-FOE-TARGETING` | Who a soldier may shoot | 10 | 9 |
| fire | `GRENADES` | Hand grenades | 4 | 4 |
| fire | `GUIDED-MISSILE-OPERATION` | A trainee fires a guided missile | 7 | 7 |
| fire | `INDIRECT-FIRE` | Mortars and artillery | 5 | 4 |
| fire | `INSURGENT-ATTACKS` | Bombs and motorcycle raids | 5 | 5 |
| fire | `REMOTE-WEAPON-STATION` | Remote weapon stations | 9 | 9 |
| fire | `SMALL-ARMS-FIRE` | Rifle fire and suppression | 7 | 7 |
| fire | `TRAINEE-RIFLE` | A trainee's rifle and ballistics | 8 | 8 |
| infantry-tactics | ⚠ `HOUSE-CLEARING` | A squad clears a house | 10 | 4 |
| infantry-tactics | `HOUSE-DEFENCE` | Defending a building | 5 | 5 |
| infantry-tactics | `MARCH-DANGER-CROSSING` | Marching and crossing danger areas | 9 | 7 |
| infantry-tactics | ⚠ `PLATOON-ATTACK` | Platoon and battalion attacks | 7 | 2 |
| infantry-tactics | `REACT-TO-CONTACT` | Reacting to being fired on | 10 | 9 |
| infantry-tactics | `SOLDIER-CONDITION` | Wounds, casualty care and morale | 10 | 10 |
| infantry-tactics | `SOLDIERS-VS-DRONES` | Soldiers reacting to drones | 8 | 8 |
| infantry-tactics | `SQUAD-MANOEUVRE` | Squad fire and movement | 10 | 9 |
| infantry-tactics | `TRENCH-FIGHTING` | Fighting from and for trenches | 6 | 3 |
| movement | `FOOT-MOVEMENT` | Walking, going prone and climbing ladders | 7 | 5 |
| movement | `SWIMMING-FORDING` | Swimming and fording water | 8 | 7 |
| movement | `TRENCH-TUNNEL-MOVEMENT` | Moving in trenches and tunnels | 7 | 6 |
| movement | `VEHICLE-DRIVING` | Ground vehicle driving and collisions | 12 | 12 |
| other | `AUDIO` | Procedural sound | 3 | 3 |
| perception | `HEARING-CONTACTS` | Hearing and contact memory | 7 | 7 |
| perception | `SIGHT-CONCEALMENT` | Line of sight and concealment | 8 | 7 |
| perception | `WEATHER-NIGHT-THERMAL` | Night, weather and thermal sight | 6 | 6 |
| rules-objectives | `OBJECTIVES-TRIGGERS` | Scenario objectives, triggers and match rules | 4 | 2 |
| terrain-change | ⚠ `BRIDGING` | Military bridging | 13 | 5 |
| terrain-change | `DESTRUCTIBLE-BUILDINGS` | Destroying buildings and walls | 8 | 8 |
| terrain-change | `GROUND-CHANGE` | Breaching, cutting and shaping the ground | 9 | 8 |
| terrain-change | `MINEFIELDS` | Minefields and mine clearing | 12 | 8 |
| terrain-change | `TERRAIN-SCALE` | Large and sparse terrains | 11 | 7 |
| training | `DRONE-COURSE` | Drone operator training course | 8 | 7 |
| training | `EPISODES-EVALUATION` | Per-trainee course attempts and verdicts | 9 | 9 |
| training | `FIRE-CONTROL-COURSE` | Vehicle fire-control course | 7 | 7 |
| training | `MARKSMANSHIP-COURSES` | Marksmanship courses | 8 | 8 |
| training | `SHOT-SCORING` | Shot recording and target scoring | 8 | 8 |
| training | `STATION-UI-DEBRIEF` | Trainee station screens and debrief | 5 | 5 |
| training | `TRAINEE-CHECK-IN` | A trainee checks in at a station | 12 | 11 |
| training | `TRAINING-PLANS` | Training plans, progression and navigation exercises | 7 | 7 |
| vehicles-riding | `BOAT-BOARDING` | Boarding, leaving and landing from boats | 15 | 10 |
| vehicles-riding | `CONVOYS-TRAFFIC` | Convoys and road traffic | 8 | 7 |
| vehicles-riding | `CREW-CABIN` | A crew trains in a shared vehicle cabin | 10 | 10 |
| vehicles-riding | `MOVING-PLATFORMS` | Riding moving decks, lifts and trains | 9 | 9 |
| vehicles-riding | `TANK-TACTICS` | Armoured fighting tactics | 7 | 5 |
| vehicles-riding | `VEHICLE-PASSENGERS` | Riding in buses and carriers | 11 | 11 |
| water-boats | `BOAT-COMBAT` | Fighting from and between boats | 9 | 8 |
| water-boats | ⚠ `SUBMARINES` | Submarines | 3 | 0 |
| water-boats | `WATER-NAVIGATION` | Boats and ships navigating | 12 | 8 |
| living-city | `LIVING-CITY` | Living City — the town, its emergency services and incidents | 41 | 30 |

## `AGG-COMBAT` — Aggregate units fighting

Stochastic units detect, fire on each other, defend, take area fire, spend ammunition and break contact.

- ⚠ `GROUND-AGG-BATTALION-FIGHT` — A battalion of stochastic companies fights another to an end with base-of-fire support and the HQ hearing of losses · `agg-battalion-fight`, `tut-43-battalion-fight`
- ⚠ `GROUND-AGG-BREAK-CONTACT` — A stochastic unit with no order that is fired on breaks contact by its SOP and withdraws away from the enemy · `agg-break-contact`, `tut-43-battalion-fight`
- `GROUND-AGG-DEFEND-HOLD-FIRE` — A defending stochastic unit holds its ground and fires only once the attacker is inside weapon reach · `agg-defend-fires`, `tut-43-battalion-fight`, `agg-hold-fire-lifts-on-contact`
- `GROUND-AGG-AGGREGATE-FIREFIGHT` — Two stochastic units fire on each other so both take losses and suppression, and the weaker side breaks first · `agg-platoon-duel`, `agg-hold-fire`, `tut-73-units-that-fight-as-one`, `tut-73b-out-of-ammunition` …
- `GROUND-AGG-AMMO-EXPENDITURE` — A stochastic unit expends its ammunition, stops firing when empty and reports ammunition Black · `agg-out-of-ammo`, `tut-73-units-that-fight-as-one`, `tut-73b-out-of-ammunition`, `tut-73c-dug-in` …
- `GROUND-AGG-PREPARED-DEFENCE` — A prepared or fortified stochastic defender takes losses more slowly than a less prepared one · `agg-prepared-defence`, `tut-73-units-that-fight-as-one`, `tut-73b-out-of-ammunition`, `tut-73c-dug-in` …
- `GROUND-AGG-AREA-FIRE-EFFECT` — Indirect fire on a stochastic unit causes losses and suppression only where the rounds land · `agg-shelled-unit`, `tut-73-units-that-fight-as-one`, `tut-73b-out-of-ammunition`, `tut-73c-dug-in` …
- `GROUND-AGG-DETECT` — A stochastic unit detects stochastic or physical units by range and optics, records the contact and reports SPOT up the chain · `agg-detect-by-range`, `agg-sees-physical`

## `AGG-COMMAND-MARCH` — Commanding and marching aggregate units

Aggregate units take orders by kind, march by road on time, retry routes, report to HQ and refuse orders they cannot run.

- `GROUND-AGG-ORDER-BY-KIND` — A physical commander orders each subordinate unit by its kind, so a stochastic unit runs the generic play and a physical one its physical play · `agg-battalion-fight`, `agg-commanded-split`, `agg-defend-fires`, `agg-mixed-company-attack` …
- `GROUND-AGG-HQ-CENSUS-SITREP` — A higher HQ counts stochastic units' slot-table men in objectives and sees their status and ammunition colour in its SITREP · `agg-battalion-fight`, `agg-mixed-company-attack`, `agg-out-of-ammo`, `agg-platoon-under-company` …
- `GROUND-AGG-MARCH` — A stochastic unit marches as a column, dismounted or mounted on roads, and arrives at the predicted time · `agg-march-mounted`, `agg-march-open`, `tut-96-units-on-the-march`
- `GROUND-AGG-ROUTE-RETRY` — A marching stochastic unit re-requests a dropped route and after repeated failures reports the task failed · `agg-route-dropped`
- `GROUND-AGG-REFUSED-ORDER` — An order with no behaviour for that unit kind and resolution is refused and reported as TaskFailed · `agg-refused-order`

## `AGG-SPLIT-MERGE` — Units switching between aggregate and individual men

A unit held as one stochastic aggregate splits into squads and men near the enemy and merges back, keeping order and losses.

- `GROUND-AGG-SPLIT-ON-CONTACT` — A stochastic unit de-aggregates into physical men, one level at a time, when an enemy enters the resolution band · `agg-platoon-splits-into-squads`, `agg-split-keeps-order`, `agg-split-on-contact`, `agg-hold-fire-split`
- `GROUND-AGG-FORCED-HANDOVER` — An enemy very close forces an immediate de-aggregation that skips planning, before any stochastic fire · `agg-forced-handover`
- `GROUND-AGG-MERGE-BACK` — Physical men merge back into stochastic units when contact ends or the instructor pins it, keeping every loss · `agg-merge-back`, `agg-platoon-merges-back`
- `GROUND-AGG-ORDER-SURVIVES-RESOLUTION` — A unit keeps its order across split and merge, re-resolved to the play of its new resolution · `agg-commanded-split`, `agg-merge-keeps-order`, `agg-platoon-splits-into-squads`, `agg-split-keeps-order`
- `GROUND-AGG-SPLIT-INTO-BUILDING` — A stochastic squad holding a house de-aggregates with its men created on planned window, door and roof posts · `agg-squad-holds-house`, `tut-96b-the-squad-becomes-men`
- ⚠ `PEOPLE-AGG-SPLIT-MERGE` — A platoon held as one unit splits into squads and men near the enemy and merges back, keeping its order · `tut-18-one-unit-many-squads`
- `GROUND-AGG-RECORD-REPLAY` — A run with stochastic units records and replays so their state at every keyframe equals live · `agg-recorded`

## `AIR-COMBAT` — Fighter air combat and missile defence

Fighters search by radar, dogfight with missiles and guns, and defeat inbound missiles by beaming, notching and decoys.

- ⚠ `AIR-DOGFIGHT` — Opposing fighters merge and fight until one is shot down, staying inside the arena. · `ac-dogfight-1v1`, `ac-dogfight-2v2`, `tut-107c-the-dogfight`
- ⚠ `AIR-CAP-TARGET-SEARCH` — Fighters on air patrol find bandits by radar and split targets between wingmen. · `ac-cap`, `tut-52-air-to-air`, `tut-52b-out-of-missiles`
- `AIR-MISSILE-RANGE` — Fighters fire air-to-air missiles only inside the allowed maximum shot range. · `ac-dogfight-2v2`, `ac-head-on-shot`, `tut-52-air-to-air`, `tut-52b-out-of-missiles`
- `AIR-AIR-GUN` — A fighter hits an air target with its gun, leading a drone or a hard-turning jet. · `ac-attack-evades`, `ac-guns-drone`, `ac-guns-turning`, `tut-52-air-to-air` …
- ⚠ `AIR-WINCHESTER` — A fighter with no weapons left disengages and leaves the fight. · `ac-winchester`, `ac-after-disengage`, `ac-after-the-kill`, `tut-52-air-to-air` …
- `AIR-PILOT-LAPSE` — Pilot lapses such as a late warning or fixation change who gets hit and break stalemates. · `ac-ir-hits-late`, `ac-stalemate-lapse`
- `AIR-PILOT-SKILL` — Pilot skill level decides air combat, with aces beating rookies. · `ac-skill-decides`, `tut-63-the-dogfight`, `tut-63b-low-and-hunted`, `tut-63c-past-the-sams`
- `AIR-IR-MISSILE-DEFENCE` — A fighter defeats an infrared missile by dragging, beaming and dropping flares. · `ac-attack-evades`, `ac-ir-defeated`, `ac-two-missiles`, `tut-63-the-dogfight` …
- `AIR-RADAR-MISSILE-NOTCH` — A low fighter beats a radar missile by beaming into the radar notch and dropping chaff. · `ac-radar-chaff-beam`, `tut-63-the-dogfight`, `tut-63b-low-and-hunted`, `tut-63c-past-the-sams`
- `AIR-MULTI-MISSILE` — A fighter tracks two inbound missiles at once and defends until none is inbound. · `ac-two-missiles`, `tut-63-the-dogfight`, `tut-63b-low-and-hunted`, `tut-63c-past-the-sams`
- `AIR-TRANSIT-SAM-DEFENCE` — A jet in transit past SAMs defends itself with beaming and decoys, then resumes its route where it left off. · `ac-sam-dodge`, `ac-sam-dodge-route`, `tut-63-the-dogfight`, `tut-63b-low-and-hunted` …
- `AIR-RADAR-WARNING-DIVE` — A tracked helicopter or drone dives below the radar's clutter floor and then carries on or climbs back. · `rs-transit-react`, `tut-89-pilots-and-radars`

## `AIRFIELD-OPS` — Airfield take-off, landing and taxiing

Planes taxi, take off, land into wind, go around, divert, share runways and park, flying sorties home by themselves.

- ⚠ `AIR-TAKEOFF` — A parked plane taxis to the threshold, lines up, takes off along the runway and then heads for its ordered point. · `af-ground`, `af-sortie`, `af-takeoff`, `ar-peleliu-takeoff` …
- ⚠ `AIR-LANDING` — A plane joins final, glides down, touches down in the first third, brakes, taxis back and parks. · `af-go-around`, `af-landing`, `af-wind-east`, `af-wind-west` …
- ⚠ `AIR-LAND-INTO-WIND` — A plane picks the runway direction so that it lands into the wind. · `af-wind-east`, `af-wind-west`, `tut-53-airfield-circuit`, `tut-53b-runway-blocked`
- ⚠ `AIR-GO-AROUND` — A plane on approach goes around when the runway becomes obstructed and lands on a later approach. · `af-go-around`, `tut-53-airfield-circuit`, `tut-53b-runway-blocked`
- ⚠ `AIR-DIVERT` — A plane holding because its runway stays blocked diverts to another runway and lands there. · `af-divert`
- ⚠ `AIR-GROUND-AVOID` — A taxiing plane does not collide with a vehicle crossing its taxi line. · `af-ground`, `tut-82-busy-airfield`, `tut-82b-shot-down`, `tut-82c-ground-traffic`
- ⚠ `AIR-RUNWAY-DECONFLICT` — Two planes share one runway, never both on the strip, and both get their turn. · `af-shot-down`, `af-two-planes`, `tut-82-busy-airfield`, `tut-82b-shot-down` …
- ⚠ `AIR-CLAIM-LAPSE` — The runway claim of a plane shot down on final lapses so a waiting plane can take off. · `af-shot-down`, `tut-82-busy-airfield`, `tut-82b-shot-down`, `tut-82c-ground-traffic`
- ⚠ `AIR-HELI-PARKING` — Helicopters returning to an airfield take separate free parking spots and keep off the strip and parked aircraft. · `af-heli-park`, `tut-82-busy-airfield`, `tut-82b-shot-down`, `tut-82c-ground-traffic`
- ⚠ `AIR-SORTIE-RTB` — A parked plane flies a mission-plan strike and then goes home by itself and parks. · `af-divert`, `af-hq-sortie`, `af-sortie`

## `CARRIER-OPS` — Aircraft carrier operations

Helicopters and jets ride, launch from and recover onto a moving carrier deck.

- `SEA-CARRIER-DECK-CARRIES-AIRCRAFT` — A parked aircraft is carried with a sailing carrier · `nv-carrier-heli-ride`
- `SEA-CARRIER-HELI-LAUNCH` — A helicopter takes off from a sailing carrier's deck · `nv-carrier-heli-launch`
- `SEA-CARRIER-HELI-LAND` — A helicopter ordered to a deck point lands on a stopped carrier · `nv-carrier-heli-land`
- `SEA-CARRIER-RECOVERY` — A helicopter returning to base claims a deck spot and lands on a carrier, moored or under way · `nv-carrier-heli-returns-after-she-moved`, `nv-carrier-plane-recovers`, `nv-carrier-plane-recovers-underway`, `nv-carrier-heli-lands-fast`
- ⚠ `SEA-CARRIER-RECOVERY-PLAN-STEP` — A helicopter whose plan step is return-to-base recovers onto a carrier that moves, returns or changes speed · `nv-carrier-heli-plan-authored-return`, `nv-carrier-heli-return-she-is-MOORED`, `nv-carrier-heli-return-she-sails-1ms`
- `SEA-CARRIER-JET-LAUNCH` — A jet launches from a carrier deck without touching the water · `nv-carrier-jet-launch`, `nv-carrier-jet-round-trip`
- ⚠ `SEA-CARRIER-JET-ROUND-TRIP` — A jet born on deck flies out and recovers onto the same carrier unordered · `nv-carrier-jet-round-trip`
- `PEOPLE-CARRIER-OPS` — A helicopter and jet ride a moving carrier and take off from its deck · `tut-19-the-carrier`

## `FLIGHT` — Flying aircraft over terrain and in displays

Jets and rotorcraft hold safe altitude, recover from dives, fly beyond the map edge and fly aerobatic and formation displays.

- `AIR-CRUISE-ALTITUDE` — A jet holds one terrain-clearing altitude per route leg and starts climbing before higher ground. · `ac-cruise-altitude`, `tut-115-the-jet-and-the-ground`
- `AIR-GCAS` — Ground-collision avoidance takes the stick and recovers a jet from a dive, inversion, ridge or unclimbable wall. · `ac-gcas-inverted`, `ac-gcas-ridge`, `ac-gcas-route-ridge`, `ac-gcas-steep-ridge`
- `AIR-BEYOND-MAP-EDGE` — A jet flies beyond the terrain grid edge and returns without trouble. · `ac-map-edge`, `tut-115-the-jet-and-the-ground`, `tut-91-past-the-edge-and-back`
- `PEOPLE-ROTOR-FLIGHT` — A rotorcraft (dragon) flies a route, lands and takes off again · `dr-dragon-flight`
- ⚠ `AIR-AEROBATIC-FIGURES` — An aircraft flies named aerobatic figures where its route puts them, with correct attitude and speed. · `as-full-show`, `as-solo`
- ⚠ `AIR-DISPLAY-SMOKE` — Display aircraft switch coloured smoke on and off at route waypoints. · `as-solo`, `as-trio`
- ⚠ `AIR-FORMATION-DISPLAY` — A commander flies several aircraft through a display programme in formation without collisions. · `as-full-show`, `as-trio`

## `GROUND-AIR-DEFENCE` — Ground air defence

SAMs, MANPADS and AA guns engage aircraft, warn them, and lose their track when their radar is knocked out.

- `AIR-SAM-ENGAGE` — A cued radar SAM turns its radar on, warns aircraft it searches and tracks, fires a salvo, shuts down and ignores targets below its lock floor. · `sam-site`, `tut-107b-the-air-threat`
- `AIR-SAM-RADAR-KNOCKOUT` — Damaging a SAM's radar mast makes it lose its track and stop warning and firing. · `ad-radar-hit`
- `PEOPLE-AIR-DEFENCE` — Ground air defence (missile and gun) engages aircraft, which get a missile warning and take damage · `stechovice-battle`, `air-defence`, `shootdown-eject`
- `AIR-GROUND-AIR-DEFENCE` — Ground MANPADS and anti-aircraft guns engage aircraft, and a helicopter warned of a missile breaks away low. · `ac-attack-evades`, `ac-sam-dodge`, `ua-air-defence`, `ua-shootdown-eject` …

## `HELI-TROOP-LIFT` — Helicopter insertion and pilot rescue

Helicopters land or fast-rope squads, and rescue squads pick up pilots who ejected and evaded.

- `AIR-FAST-ROPE` — A squad fast-ropes from a hovering helicopter onto a roof. · `ua-fast-rope-roof`, `tut-68-eject-and-evade`, `tut-68b-fast-rope`
- `PEOPLE-HELI-INSERT` — A helicopter lands a squad which dismounts only on the ground and marches to its objective · `air-assault`, `air-rescue`
- `AIR-HELI-ASSAULT` — A helicopter carries a squad to a landing zone, the squad dismounts on landing and marches on. · `ua-air-assault`
- `AIR-EJECT` — A pilot ejects from a failing or shot-up aircraft, gets a canopy and lands alive. · `ua-eject`, `ua-shootdown-eject`, `tut-68-eject-and-evade`, `tut-68b-fast-rope`
- `PEOPLE-EJECTION` — A shot-down jet's pilot ejects · `shootdown-eject`
- `AIR-PILOT-EVADE` — A downed pilot moves away from the enemy after landing and stays hidden. · `ua-eject`, `tut-68-eject-and-evade`, `tut-68b-fast-rope`
- `AIR-HELI-RESCUE` — A squad lands by helicopter, carries a wounded pilot aboard and leaves with everyone. · `ua-air-rescue`, `tut-107-rescue-and-the-air-threat`
- `PEOPLE-CSAR` — A helicopter brings a squad to pick up a downed pilot, seat them and lift off with all aboard · `air-rescue`

## `PARACHUTING` — Parachute drops

Paratroopers, vehicles and free-fall teams drop, steer canopies, land into wind, assemble and assault.

- ⚠ `AIR-PARA-STICK` — A transport or helicopter drops paratroopers one at a time, spaced, and they land safely. · `ab-c130-heavy-drop-raid`, `ab-c130-static-line`, `ua-airborne-drop`
- ⚠ `AIR-HEAVY-DROP` — A C-130 air-drops vehicles under cargo parachutes ahead of the men and they land intact. · `ab-c130-heavy-drop-raid`, `tut-10b-heavy-drop-raid`
- ⚠ `AIR-CANOPY-ROUTE` — A steerable-canopy jumper glides through waypoints and lands close to a point. · `ab-canopy-route`, `ab-haho-team`, `ab-too-high`, `tut-54-steering-a-canopy` …
- ⚠ `AIR-CANOPY-PATTERN` — A jumper flies a landing pattern and touches down facing into the wind. · `ab-canopy-route`, `ab-too-high`, `tut-54-steering-a-canopy`, `tut-54b-against-the-wind`
- ⚠ `AIR-CANOPY-SPIRAL` — A jumper released far too high spirals to lose height before landing. · `ab-too-high`, `tut-54-steering-a-canopy`, `tut-54b-against-the-wind`
- ⚠ `AIR-CANOPY-ROUTE-CUT` — A jumper cuts a route leg he cannot fly against the wind and goes straight to the landing point. · `ab-route-headwind`, `tut-54-steering-a-canopy`, `tut-54b-against-the-wind`
- ⚠ `AIR-CANOPY-UNDER-FIRE` — A jumper shot under canopy keeps steering if wounded or drifts down if killed, never freezing in the air. · `ab-route-shot-at`, `tut-69-free-fall-teams`, `tut-69b-high-opening`, `tut-69c-under-fire`
- ⚠ `AIR-HAHO-TEAM` — A team opens high and glides as a separated stack behind its leader to one landing point. · `ab-haho-team`, `tut-69-free-fall-teams`, `tut-69b-high-opening`, `tut-69c-under-fire`
- ⚠ `AIR-HALO-TEAM` — A team free-falls, opens low but safe, keeps separation and lands together. · `ab-halo-team`, `tut-69-free-fall-teams`, `tut-69b-high-opening`, `tut-69c-under-fire`
- ⚠ `PEOPLE-PARADROP` — Paratroopers jump one at a time, land under canopy and assemble · `airborne-drop`
- ⚠ `AIR-PARA-ASSEMBLE` — Paratroopers gather into an assembled group after landing. · `ab-haho-team`, `ab-halo-team`, `ua-airborne-drop`, `tut-69-free-fall-teams` …
- ⚠ `AIR-DROP-THEN-ASSAULT` — Dropped troops free their vehicles, mount, drive to the objective, dismount and clear a house. · `ab-c130-heavy-drop-raid`, `tut-10b-heavy-drop-raid`
- `AIR-BOARD-AIRCRAFT-RAMP` — Soldiers walk up a parked C-130's lowered ramp into its hold without passing through the hull. · `mb-c130-board`, `tut-69-free-fall-teams`, `tut-69b-high-opening`, `tut-69c-under-fire`

## `ANIMALS` — Animals and hunting

Prey, herds, birds and dogs react to people and shots, hunters hunt them and vehicles stop for them.

- `PEOPLE-HUNT-BIRDS` — A hunter with a shotgun shoots a hovering duck or flock: the duck falls dead, the flock's count drops and it flees · `an-duck-hunt`, `tut-70-animals-in-the-field`, `tut-70b-the-birds-give-them-away`, `tut-70c-the-farm-dog` …
- `PEOPLE-PREY-FREEZE-BOLT` — A prey animal freezes, then bolts in zigzags for cover when a person or dog comes close · `an-rabbit-bolts`, `rabbit-hunt`, `tut-45-animals-and-archers`
- `PEOPLE-HERD-FLEES` — Livestock panic and flee a vehicle or gunfire (and can break a fence, while penned animals stay put) · `farm-under-fire`, `ua-animal-herd-road`, `ua-animal-village-fight`, `audio-herd-road` …
- `PEOPLE-BIRDS-AMBUSH` — Birds flush and fall silent when people or shots come near, giving an ambush away · `farm-under-fire`, `ua-animal-flock-flush`, `tut-70-animals-in-the-field`, `tut-70b-the-birds-give-them-away` …
- `PEOPLE-GUARD-DOG` — A guard dog barks, bites an intruder, is marked dangerous and may then be shot in self-defence · `ua-animal-guard-dog`, `audio-guard-dog`, `tut-70-animals-in-the-field`, `tut-70b-the-birds-give-them-away` …
- `PEOPLE-NEVER-TARGET-ANIMAL` — Soldiers never target harmless livestock or their own hunting dogs · `ua-animal-village-fight`, `rabbit-hunt`, `tut-70-animals-in-the-field`, `tut-70b-the-birds-give-them-away` …
- `PEOPLE-HOUND-HUNT` — Hunting dogs flush rabbits and hunters shoot them · `rabbit-hunt`
- `PEOPLE-YIELD-ANIMAL` — A vehicle slows and stops short of an animal standing in its lane · `ua-animal-horse-blocks-car`

## `DOORS-UNDERGROUND` — Doors, bunkers and dugouts

Men open and route round doors and go down stairs into bunkers, dugouts and underground posts.

- `TERRAIN-DOORS-ROUTE-OBSTACLES` — A walking man routes round a locked door and opens a closed one to get to a room. · `bt-doors`
- `TERRAIN-DOOR-UNLOCK-OPEN` — A behaviour unlocks and opens a door and walks through it. · `bt-doors`
- `TERRAIN-VEHICLE-GARAGE-DOOR` — A car drives out of a house garage through its Garage door (it opens for it) and back in, and never through a Single door (CE-13292, door rule N2). · `lc-garage-drive`
- `TERRAIN-UNDERGROUND-POST-STAIR` — A man goes down the stair into a two-storey underground post and is hidden there from an outside observer. · `ug-underground-post`, `tut-97-into-the-earth`
- `FRONT-ENTER-BUNKER` — A man walks from a trench into a bunker through its door and stays below ground · `front-bunker`
- `FRONT-ENTER-SIDE-DUGOUT` — A man goes from a trench down steps through a door into a buried side dugout · `front-side-dugout`
- `TERRAIN-SIGHT-FIRE-DUGOUT-DOORWAY` — Sight and fire pass through a dugout's doorway. · `ug-dugout-doorway-fire`

## `CHECKPOINT-ESCALATION` — Checkpoints and escalation of force

A checkpoint stops and searches cars, climbs the warning ladder against threats and honours surrender.

- `PEOPLE-CHECKPOINT-SEARCH` — A squad checkpoint signals a car, the driver gets out hands up, is searched, released and drives on · `cp-civilian-stops`, `cp-routine-car`, `tut-20-the-checkpoint`
- `PEOPLE-CHECKPOINT-LADDER` — The checkpoint judges a non-stopping vehicle a threat and climbs the escalation ladder to warning, disabling and lethal fire · `cp-moto-attack`, `cp-vbied`, `tut-20-the-checkpoint`
- `PEOPLE-CHECKPOINT-WARN-ROE` — A warn-only force level holds fire until a ramming car becomes a lethal act · `cp-ram-barrier`, `tut-20b-ram-barrier`
- `PEOPLE-WARN-CELEBRATION` — Celebratory fire into the air draws only a warning; aiming at the patrol draws fire · `ua-armed-celebration`, `ua-civ-escalation`
- `PEOPLE-SURRENDER-FEINT` — A hostile raises their hands and is held, not shot; if they take up arms again they are engaged · `ua-armed-surrender`, `ua-civ-surrender`

## `CIVILIAN-LIFE-FEAR` — Civilians going about life and fleeing danger

Civilians idle, grow alarmed, spread panic, shelter, cower and gather round the hurt.

- `PEOPLE-CIV-TYPES` — Civilian and fighter types (Afghan village) spawn as their types, idle, unharmed and holding their posts · `civ-afghan-village`, `tut-99-friend-foe-and-civilian`
- `PEOPLE-CIV-ORDER-OVERRIDE` — A frightened civilian reacts on top of an order (unless inert) · `df-civilian-ordered`, `tut-74-panic-in-the-street`, `tut-74b-the-hurt-man`, `tut-74c-indoors` …
- `PEOPLE-CIV-FEAR-ROUTINE` — Civilians go from routine to alarmed to calm or casualty by what they hear · `df-civilian-ordered`, `ua-civ-routine-alarm`, `tut-74-panic-in-the-street`, `tut-74b-the-hurt-man` …
- `PEOPLE-CIV-PANIC-CONTAGION` — Fear spreads through a crowd to people who never heard the shots · `ua-civ-contagion`, `tut-74-panic-in-the-street`, `tut-74b-the-hurt-man`, `tut-74c-indoors` …
- `PEOPLE-CIV-COWER` — With no shelter in reach a frightened civilian cowers in place and recovers when the firing ends · `ua-civ-cower`, `tut-22-the-crowd`
- `PEOPLE-CIV-GATHER` — Onlookers walk to a hurt person and stand as a crowd in a ring round them · `ua-civ-gathering`, `tut-74-panic-in-the-street`, `tut-74b-the-hurt-man`, `tut-74c-indoors` …
- `PEOPLE-CIV-SHELTER` — A panicking civilian runs into an unlocked house through its door, never a locked one, and later despawns · `ua-civ-shelter`, `tut-74-panic-in-the-street`, `tut-74b-the-hurt-man`, `tut-74c-indoors` …
- `GROUND-INF-IDLE-LIFE` — Idle soldiers and civilians shift and make idle gestures within a small radius, while held or downed ones do not · `il-idle-life`
- `CIVILIAN-WEAPON-IN-VIEW` — People step aside for a man carrying a weapon, freeze when it is aimed at them, and one phones the police; a policeman's weapon troubles nobody · `s6-weapon-in-view`, `lc-showcase-weapon-in-view`

## `RIOT-CONTROL` — Protests, riots and police lines

Crowds protest, tip into riot with stones, blows and thrown-back gas, and police respond with graded force.

- `PEOPLE-CIV-PROTEST` — A crowd protests peacefully with fists and signs without turning hostile · `ua-civ-protest`
- `PEOPLE-CIV-PROVOKE-RIOT` — A police baton charge tips part of a peaceful crowd into riot, never the calm-attitude members · `ua-civ-provocation`, `tut-84-the-riot`, `tut-84b-the-first-stone`, `tut-84c-the-gas-comes-back`
- `PEOPLE-RIOT-STONE` — A rioter picks up stones and throws them, turning hostile only by their own act · `ua-civ-riot-stone`, `tut-84-the-riot`, `tut-84b-the-first-stone`, `tut-84c-the-gas-comes-back`
- `PEOPLE-RIOT-MELEE` — A rioter's blow knocks a policeman down and turns the rioter hostile · `ua-civ-melee`, `ua-civ-surrender`, `tut-84-the-riot`, `tut-84b-the-first-stone` …
- `PEOPLE-GAS-THROWBACK` — Tear gas makes a drifting cloud; a hardened rioter picks the canister up and throws it back · `ua-armed-gas-throwback`, `tut-84-the-riot`, `tut-84b-the-first-stone`, `tut-84c-the-gas-comes-back`
- `PEOPLE-POLICE-LINE` — A police line breaks up a riot with non-lethal force only and nobody dies · `ua-civ-police-line`, `tut-22-the-crowd`
- `PEOPLE-ESCALATION-LETHAL` — Police answer a gunman in a riot with warnings then lethal fire at that person only, non-lethal at the rest · `ua-armed-self-defence`, `ua-civ-escalation`
- `PEOPLE-ESCALATION-WARN` — A warn ceiling holds every police round and blow · `ua-civ-escalation-warn`

## `DEFEND-AREA` — Defending an area

Squads and platoons post in a sector or area and open fire as the enemy enters the engagement area.

- `GROUND-CMD-PLATOON-DEFEND` — A platoon defends with squads posted and holding fire until an enemy is in the engagement area, the reserve only returning fire · `pc-defend-dry`, `pc-defend-house`, `pc-corridor-fight`, `pd-area-wide-sector` …
- ⚠ `GROUND-CMD-PLATOON-DEFEND-AREA` — A platoon given an area and wide sector places its line squads separately and engages an approach before the enemy gets through · `pd-area-wide-sector`, `tut-100-the-platoon-defends`
- ⚠ `GROUND-INF-DEFEND-AREA-GUARD` — A guard chooses coverage posts around an area and engages approaching attackers before they close · `ia-area-defend`, `tut-100b-the-guard`
- `PEOPLE-DEFEND-SECTOR` — A squad or platoon defends an area with a drawn sector, spreading its squads and opening fire as the enemy appears · `stechovice-battle`, `tut-4-defend-area`, `tut-4b-defend-area-platoon`

## `ORDERS-AND-COMMANDERS` — Orders, missions and commander seats

Operator and LLM commander orders, multi-leg mission plans, attack and hold-fire orders are carried out as given.

- ⚠ `GROUND-LLM-COMMANDER` — A scripted or LLM commander seat commands a company or platoon, reacting to reports by running plays and ordering subordinates · `llm-company-aggregated`, `llm-platoon-attack`, `llm-platoon-duel`
- ⚠ `GROUND-LLM-SIDE-ISOLATION` — Two opposing commander seats each receive reports only from their own side's subordinates · `llm-platoon-duel`
- `GROUND-CMD-OPERATOR-ORDER-TIMING` — An operator order given while paused takes effect on the next step · `intent-order-while-paused`
- `GROUND-CMD-ORDER-HOLDS-PLAN` — An operator order holds the unit's mission plan until Resume restarts it at the held task · `plan-held-by-order`, `tut-113b-the-mission-plan-held`, `tut-93-orders-and-commanders`
- `GROUND-CMD-MISSION-LEGS` — A unit runs a multi-leg mission plan combined with its combat posture · `ua-universal-soldier`, `test-move`, `tut-113-the-mission-plan`
- `GROUND-CMD-ATTACK-ORDER` — A direct attack order on a man, vehicle or squad is carried through without the contact reaction pausing it · `ia-attack-order-live`, `va-attack-order-live`, `uf-corner-assault`, `tut-93-orders-and-commanders`
- `FRONT-ATTACK-ORDER` — Riflemen ordered to attack open fire on their target · `front-foxhole-vs-rifle`
- `TERRAIN-HOLD-FIRE-HONOURED` — A man ordered to hold fire never shoots even while under fire. · `gw-shoot-the-window`

## `SCENARIO-AUTHORING-TOOLS` — Runtime force insertion and blueprint behaviours

Triggers and a director insert force macros during a run, and blueprint and state-machine behaviours drive units like BTrees.

- `PEOPLE-MACRO-SPAWN` — A trigger inserts a platoon macro at runtime with correct hierarchy · `macro-platoon`, `showcase-bridgehead`, `tut-21-triggers-and-objectives`
- `GROUND-TOOL-MACRO-INSERT` — A trigger inserts a force macro at runtime with its side, position and rotation args, marked transient · `test-macro-insert`, `test-macro-two-teams`, `tut-88-macros-and-the-director`, `tut-88b-reinforcements`
- `GROUND-TOOL-MACRO-ORDER` — A macro-inserted chain of command accepts and executes an order · `test-macro-insert-order`, `tut-88-macros-and-the-director`, `tut-88b-reinforcements`
- `GROUND-TOOL-DIRECTOR` — A counter-attack director macro inserts a hostile team after a delay, raising enemy skill and sending a message · `test-director-early`, `test-director-late`, `tut-88-macros-and-the-director`, `tut-88b-reinforcements`
- `GROUND-VEH-HSM-BLUEPRINT` — A state-machine behaviour with blueprint guards and actions drives or fires a vehicle according to a flag · `hsm-channel-e2e`, `tut-88-macros-and-the-director`, `tut-88b-reinforcements`
- `TERRAIN-BLUEPRINT-BTREE-PARITY` — A behaviour written as a blueprint behaves like its BTree form. · `ua-danger-crossing`, `ua-danger-crossing-bp`, `tut-64-crossing-danger`, `tut-64b-contact-in-the-street`
- `PEOPLE-MISSION-BLUEPRINT` — A mission written as a blueprint drives a tank to advance, engage and return home · `mission-demo-bp`

## `SUPPORT-REQUESTS` — Calling for fire and support

Units request fire, air, reinforcement or drone strikes up the chain and the HQ tasks a free asset.

- ⚠ `AIR-HQ-AIR-SUPPORT` — A headquarters sends its parked strike plane on a platoon's fire request and reuses it only after turnaround. · `af-hq-sortie`
- ⚠ `PEOPLE-CAS-SORTIE` — An HQ calls a jet sortie that bombs the enemy artillery battery · `tut-15-the-sortie`
- `FIRES-AIR-SEAD-ORDER` — The HQ sends a fast jet against reported air defence first and holds the helicopter back. · `uc-a10-zu23-dry`
- `FIRES-REQUEST-FIRE-SUPPORT` — A platoon relays a spot and requests fire support, and the HQ sends an aircraft only after the request. · `uc-a10-zu23-dry`, `uc-request-chain`, `uc-request-chain-dry`, `tut-106-calling-for-help`
- `FIRES-INDIRECT-SPOTTER-CALL` — A covert spotter or observer calls indirect fire onto a distant enemy, even from off the terrain. · `ua-indirect-fire`, `uc-request-chain`
- `FIRES-REINFORCE` — A platoon under crisis asks to be reinforced and the HQ sends a free reserve squad to it. · `uc-reinforce-dry`
- `FRONT-KILL-CHAIN` — A sighting is reported up, HQ waits its delay and tasks a drone team whose FPV strikes the mortar · `front-seen-then-struck`
- ⚠ `SEA-GUNBOAT-CALL-FOR-FIRE` — A squad's request for fire support sends a gunboat to a station on water from which it shells the enemy · `sr-call-for-fire`

## `CREWED-WEAPONS` — Crewed and automatic weapons

Men man and deploy heavy MGs, carry launchers, and sentry guns fire by themselves.

- `PEOPLE-CREWED-WEAPONS` — Weapons as entities: sentry gun fires by itself, a gunner mans and deploys a heavy MG, a Javelin is carried · `m2-engage`, `weapon-systems`, `audio-auto-fire`, `tut-42-mg-and-rifle-line`
- `FIRES-CREWED-WEAPON` — A man takes the seat of a stowed heavy machine gun, deploys it and fires it at an intruder. · `ua-m2-engage`, `ua-weapon-systems`, `tut-42-mg-and-rifle-line`
- `FIRES-SENTRY-GUN` — An automatic sentry gun detects and fires on an intruder by itself. · `ua-weapon-systems`, `tut-42-mg-and-rifle-line`
- `FIRES-CARRY-WEAPON` — A man picks up a stowed portable launcher and carries it. · `ua-weapon-systems`, `tut-42-mg-and-rifle-line`
- `SEA-GUNNER-RUNS-TO-DECK-GUN` — A gunner runs aboard a ship over her gangway to an unmanned deck gun, mans it and engages a boat · `gw-gunner-runs-aboard`, `tut-55-harbour-attack`

## `DEVICE-OPERATION` — Operating handheld and mounted devices

A trainee picks up and works devices by buttons, sensor modes and HUDs, ranges and designates targets and hands them over links.

- `DEVICES-PICKUP` — A man walks to a loose device on the ground, takes it into his kit and views through it. · `dv-device-pickup`, `tut-47-devices-in-the-hand`
- `DEVICES-MENU-BUTTONS` — A trainee works a handheld device's menu and modes by its buttons, pressed by name or by clicking HUD chips. · `dv-menu-and-modes`, `dv-menu-and-modes-click`, `tut-47-devices-in-the-hand`
- `DEVICES-VIEW-ROUTING` — The view and its button presses go only to the device it is bound to: switching devices switches the HUD, and hand-held optics are raised and lowered. · `dv-menu-and-modes`, `dv-menu-and-modes-click`, `dv-switch-devices`, `tut-47-devices-in-the-hand`
- `DEVICES-SENSOR-MODE` — A device switches its sensor channel between day, thermal and night vision, per device. · `dv-sensor-switch`, `tut-47-devices-in-the-hand`
- `DEVICES-PAUSED-OPERATION` — Devices answer presses while the sim is paused (menu, preview range, gimbal) without the world moving, and mode presses queue for the first live frame. · `dv-drone-paused`, `dv-ltd-procedure`, `dv-paused-operation`, `dv-replay-hud` …
- `DEVICES-STACKED-DEVICE` — A device stacked on another is operated by the same man and points where the root device points, ignoring its own look. · `dv-stacked-devices`, `tut-47-devices-in-the-hand`
- `TRAINING-DEVICE-PARAMS` — Device parameters layer type defaults, replica preset and check-in value, and invalid or misspelt ones refuse the deploy. · `tr-device-params-edit`, `tr-device-params-layers`, `tr-device-params-range`, `tr-device-params-typo` …
- `DEVICES-WEAPON-SIGHT-HUD` — A possessed man sees his weapon's sight HUD (reticle, rounds, magazines, fire mode), replaced by a bound device's view. · `dv-rifle-sight-view`, `dv-sight-device-view`, `tut-78b-sights`
- `DEVICES-COCKPIT-HUD` — A possessed fighter pilot gets a cockpit HUD with the g read-out. · `dv-cockpit-view`
- `DEVICES-REAL-UI-INPUT` — A person's injected mouse and key input in the real UI reaches the viewed device (possess from the map menu, HUD keys, left-click trigger, pointer mode). · `dv-hud-click`, `dv-rifle-window`
- `DEVICES-REPLAY-HUD` — A review of a recorded run shows the recorded device state and HUD data, and returns to the live world. · `dv-replay-hud`
- `DEVICES-LASER-RANGE` — A trainee aims a laser rangefinder at named targets and reads the correct range, with the laser meeting that target. · `dv-paused-operation`, `dv-range-targets`, `dv-vehicle-station`
- `DEVICES-TARGET-HANDOFF` — A target measured by a rangefinder is sent over a link to another device (binoculars, designator), which shows a cue; unaddressed devices get nothing. · `dv-linked-target`, `dv-ltd-linked`, `dv-stacked-devices`, `tut-47-devices-in-the-hand`
- `DEVICES-LASE-DUTY` — A laser designator powers, sets its PRF code, lases within its duty limit and cools down, refusing invalid presses. · `dv-hud-click`, `dv-ltd-procedure`
- `TRAINING-DEVICE-LINKED` — Linked devices hand a measured target from a rangefinder to binoculars. · `tr-device-linked-pair`
- `TUTORIAL-T33-TRAINEE-DEVICES` — The trainee's devices set up in the editor (tutorial T33 answer key): designator, remote weapon station, range targets · `tut-33-the-trainees-devices`

## `REPLICAS-MALFUNCTIONS` — Physical replicas and device malfunctions

Physical replica inputs drive devices and are monitored, and injected malfunctions change what devices show and accept.

- `TRAINING-DEVICE-REPLICA-INPUT` — A physical-replica input source drives its device and outranks a scripted source. · `tr-device-replica-input`, `wm-replica-no-banner`, `tut-111-replicas-and-malfunctions`
- `TRAINING-DEVICE-REPLICA-DROP` — A silent replica is detected as no signal (also in pause), reported lost and reported back. · `tr-device-replica-drop`, `tut-111-replicas-and-malfunctions`
- `TRAINING-MALF-LIFECYCLE` — A device malfunction started by trigger or instructor lasts its time or until repaired, and the device records who started it. · `mf-instructor-repair`, `mf-instructor-start`, `mf-passes`, `tut-41-faults-and-the-instructor`
- `TRAINING-MALF-REFUSE` — A device refuses a malfunction kind its type does not list. · `mf-refused-kind`, `wm-not-listed`, `tut-111-replicas-and-malfunctions`
- `TRAINING-MALF-DEVICE-EFFECT` — Video loss, input fault and power loss change what a device shows and accepts, and a power cycle clears a power loss. · `mf-device-video-loss`, `mf-input-fault`, `mf-power-cycle`, `tut-41-faults-and-the-instructor`
- `TRAINING-HEART-RATE` — A heart-rate belt reading rises and lags with the trainee's movement. · `mk-combat-check`, `dv-heartrate-fake`, `mk-stress`, `tut-58-running-a-course`

## `COMBAT-DRONES` — FPV and recon drones in combat

FPV drones hunt, loiter and strike vehicles, foxholes, dugouts and houses, while recon drones orbit, look indoors and fly home.

- `AIR-FPV-TOP-ATTACK` — An FPV drone dives on a tank in the open and damages it from above. · `ua-drone-shelter`
- `AIR-ROTOR-SHELTER` — A tank that hears an FPV drone backs under a deck so the drone's dive bursts on the slab. · `ua-drone-shelter`
- `TERRAIN-FPV-DRONE-INTO-DUGOUT` — An FPV drone flies down a trench and through a dugout doorway and bursts inside. · `ug-fpv-into-dugout`
- `FRONT-FPV-BURST-WOUNDS` — An FPV drone's burst wounds a man in an open foxhole or a vehicle · `front-dugout-vs-bomber`, `front-netted-road`
- `FRONT-FPV-STRIKE-VEHICLE` — A fibre-guided FPV drone flies into a jammer vehicle unaffected by its jamming · `front-fibre-vs-jammer`
- `FRONT-FPV-TARGET-PRIORITY` — A hunting FPV picks a drone crew over closer riflemen · `front-fpv-hunt`
- `FRONT-FPV-LOITER-COMMIT` — A hunting FPV circles a hidden man without diving blind and strikes once he re-emerges · `front-fpv-hunt`
- `FRONT-DRONE-INDOOR-STRIKE` — An FPV flies into a house and bursts on an enemy in a back room without hurting friends outside · `front-drone-house-strike`
- ⚠ `PEOPLE-DRONE-RECON-FPV` — Drone teams launch recon and attack drones (including from a post's stock) · `city-battle`, `tut-9-underground`, `tut-m2-kill-chain`
- `FRONT-RECON-ORBIT` — A recon drone circles an area at height and moves its circle to follow a walking man · `front-recon-orbit`
- `FRONT-DRONE-BATTERY-RETURN` — A drone flies home at its battery reserve and lands at its post · `front-recon-orbit`
- `FRONT-DRONE-INDOOR-LOOK` — A drone enters a house by the open door, looks through rooms on both storeys and comes out · `front-drone-house-look`
- `SEA-FPV-OUT-OF-HATCH` — A crewless drone carrier stops, opens its hatch and releases its FPV drones one by one, then the group flies its ordered area · `usv-hatch-release`, `tut-55-harbour-attack`
- `SEA-USV-ATTACK-ORDERS` — A crewless boat takes an attack order: a missile boat fires at a ship, an explosive boat sets off its charge · `usv-orders`, `usv-harbour-attack`, `tut-55-harbour-attack`

## `DRONE-LINK-JAMMING` — Drone radio links and counter-drone jamming

Radio drones depend on their post's link range and walls, and jammers or nets bring them down.

- `PEOPLE-DRONE-JAMMED` — A radio-guided drone flying into a jammer's bubble loses its link and comes down · `tut-m2-kill-chain`, `tut-m3-soldiers-vs-drones`
- `FRONT-DRONE-LINK-POST-RANGE` — A radio drone's link depends on its team post: lost out of range or when the post is destroyed · `front-team-post`
- `FRONT-DRONE-LINK-WALLS` — Walls between a radio drone and its post break the link indoors and the drone comes down · `front-drone-house-look`, `front-drone-house-radio`
- `FRONT-JAMMER-DOWNS-RADIO` — A vehicle jammer makes a radio-guided FPV lose its link and fall short · `front-radio-vs-jammer`
- `FRONT-HAND-JAMMER` — A soldier switches a hand jammer on against a closing FPV, downs it and switches it off again · `front-jammer-burst`
- `FRONT-NET-STOPS-FPV` — An anti-drone net over a road makes an FPV burst on the mesh and spares the vehicle under it · `front-netted-road`

## `TRAINEE-DRONE-FLIGHT` — A trainee flies a drone with a ground station

A trainee pairs a ground station, flies a quadcopter, views its camera and handles battery, wind, GPS and link faults.

- `DEVICES-DRONE-FLY` — A trainee flies a quadcopter through a carried ground station: power, arm, take off, stick flight and land. · `dv-drone-fly`, `tut-34-the-drone-pilot`, `tut-34b-the-battery`
- `DEVICES-DRONE-CAMERA` — A drone ground station views through its drone's camera and tilts the gimbal. · `dv-drone-camera`, `dv-drone-paused`, `tut-34-the-drone-pilot`, `tut-34b-the-battery`
- `DEVICES-DRONE-BATTERY` — A drone whose battery runs out warns on the OSD and lands where it is. · `dv-drone-battery-out`, `tut-34-the-drone-pilot`, `tut-34b-the-battery`
- `DEVICES-DRONE-JAMMING` — A jammer breaks a drone's radio link and the drone's failsafe hovers, returns home and lands. · `dv-drone-jammed`, `tut-34-the-drone-pilot`, `tut-34b-the-battery`
- `TRAINING-DRONE-POS-ATTI` — A drone holds position in wind in POS mode and drifts downwind in ATTI mode. · `dt-atti-wind`, `dt-pos-wind`
- `TRAINING-DRONE-FAULT-AIRFRAME` — Motor failure, wind gust and fast battery drain physically change the drone's flight and warn on the OSD. · `dt-mf-drain`, `dt-mf-gust`, `dt-mf-motor`
- `TRAINING-DRONE-FAULT-NAV` — GPS loss and radio link loss trigger ATTI drift or the failsafe hover and return home, with warnings. · `dt-link-losses-natural`, `dt-mf-gps-loss`, `dt-mf-link-loss`
- `TRAINING-DRONE-ENDURANCE` — A scenario setting scales drone battery endurance. · `dt-battery-scale`
- `TRAINING-DRONE-OSD-ROUTE` — The drone OSD shows on/off route and the next waypoint. · `dt-osd-route`
- `TRAINING-DRONE-FLIGHT-LOG` — A drone keeps its flight history with take-off, link and touchdown events. · `dt-debrief`, `dt-flight-log`
- `TRAINING-DRONE-PAIRING` — A trainee's ground station is paired to the only or the named drone, or left unpaired. · `dt-pick-named`, `dt-pick-none`, `dt-pick-one`

## `AIR-TO-GROUND-ATTACK` — Aircraft attacking ground targets

Aircraft and helicopters bomb, strafe, fire rockets and door guns, drop laser-guided bombs and search out targets.

- `AIR-BOMB-STRIKE` — An attack aircraft drops one bomb accurately on a point or target and flies on. · `af-sortie`, `ua-air-attack`, `ua-air-strike`, `tut-36-attack-from-the-air`
- `AIR-GUN-ROCKET-RUN` — Attack aircraft and helicopters make gun and rocket runs on ground targets and break off in time. · `ac-attack-evades`, `ah-flame-attack`, `ua-air-attack`, `tut-36-attack-from-the-air`
- `AIR-DOOR-GUN-ORBIT` — A helicopter orbits a target firing door guns and reverses the orbit when a gunner falls. · `ua-air-attack`, `tut-36-attack-from-the-air`
- `DEVICES-LASER-GUIDED-BOMB` — An aircraft drops a laser-guided bomb that steers onto a designator spot with the matching code, and falls ballistically with no lase or a wrong code. · `dv-ltd-guided-bomb`, `dv-ltd-no-lase`, `dv-ltd-wrong-code`
- `FIRES-AIR-SEARCH-ATTACK` — A helicopter sent on an armed search flies to the reported point and attacks what it finds. · `uc-request-chain`, `uc-request-chain-dry`

## `ANTI-ARMOUR` — Vehicle armour and weapon choice

Vehicles choose weapons by target and need missile locks, armour stops small arms but not rockets, and kills record their kind.

- `PEOPLE-STEEL-VS-SMALL-ARMS` — Small arms cannot hurt armour (and are not wasted on it) while rockets kill it on the expected hit · `bulldozer-armour`, `ifv-standoff`
- `PEOPLE-ARMOUR-SCALE` — A scenario armour-lethality setting scales protection so a rocket no longer penetrates · `lethality-armour-scale`
- `PEOPLE-VEHICLE-KILL-KINDS` — A killing hit decides a kill kind (catastrophic ammunition fire) and a destroyed part stays destroyed without a kill · `tank-kill-kinds`, `audio-fire`
- `GROUND-VEH-KILL-KINDS` — A destroyed vehicle records its kill kind and destroyed parts · `va-tank-kill-kinds`, `tut-85-killing-armour`, `tut-85b-four-seconds`, `tut-85c-how-a-tank-dies` …
- `PEOPLE-WEAPON-CHOICE` — A vehicle picks the weapon and ammunition by target (kinetic or TOW for armour, soft rounds for people and trucks) · `tank-ammo`, `weapon-choice`
- `FIRES-TANK-AMMO-CHOICE` — A tank picks kinetic rounds for armour and HE/HEAT for soft targets. · `ua-tank-ammo`, `tut-105-armour-against-armour`
- `FIRES-VEHICLE-WEAPON-CHOICE` — An IFV uses its autocannon in bursts on infantry and its missile on a tank. · `ua-weapon-choice`, `tut-85-killing-armour`, `tut-85b-four-seconds`, `tut-85c-how-a-tank-dies` …
- `FIRES-GUIDED-MISSILE-LOCK` — A guided AT missile needs seconds of continuous sight to lock, so short exposures deny it. · `ua-javelin-lock`, `tut-85-killing-armour`, `tut-85b-four-seconds`, `tut-85c-how-a-tank-dies` …
- `DEVICES-AI-ATGM` — An AI gunner acquires and fires an anti-tank guided missile without a fire-control device. · `dv-ai-tow-unchanged`, `tut-85-killing-armour`, `tut-85b-four-seconds`, `tut-85c-how-a-tank-dies` …
- `GROUND-VEH-STANDOFF` — An IFV fights from stand-off range beyond RPG reach, while close in it is vulnerable · `ua-ifv-standoff`

## `ARCHERY-MOUNTED` — Bows, crossbows and mounted warriors

Archers shoot silent arcing arrows, score at targets and fight from horseback in mounted raids.

- `PEOPLE-BOW-AMBUSH` — Silent arrows kill from ambush: with no gunshot and unseen archers the patrol never fires back · `archer-ambush`, `tut-61-archers`, `tut-61b-the-silent-ambush`
- `FIRES-BOW-ARC` — Arrows fly a gravity low arc, led by flight time, and wound or kill the target. · `bw-arrow-arc`, `bw-stuck-body`, `tut-61-archers`, `tut-61b-the-silent-ambush`
- `FIRES-CROSSBOW-SPAN` — A crossbow shoots bolts no faster than its long re-span time. · `bw-crossbow`, `tut-61-archers`, `tut-61b-the-silent-ambush`
- `FIRES-ARROWS-STICK` — Arrows stick in walls or bodies and stay there as marks. · `bw-stuck-body`, `bw-stuck-wall`
- `FIRES-BOW-SILENT` — Bow shots are not heard by enemy AI outside sight range. · `bw-unheard`, `tut-61-archers`, `tut-61b-the-silent-ambush`
- `FIRES-ARCHERY-SCORE` — Target hits are scored by ring, summed per archer and in a contest total with a named best archer. · `bw-archery-contest`, `tut-45-animals-and-archers`
- `FIRES-BOW-MOUNTED` — An archer in a horse's saddle shoots on the gallop and stays mounted. · `bw-mounted-archers`
- `PEOPLE-MOUNTED-FIRE` — A rider fires from horseback on their own initiative while the war horse does not bolt · `ua-animal-horse-rider`, `war-party`
- `PEOPLE-MOUNTED-CIRCLE` — A mounted war party gallops to ring points, circles a camp shooting and rides to a rally · `war-party`

## `BOAT-DAMAGE-SINKING` — Boat damage and sinking

Rounds hole hulls and knock out internal parts, wrecked boats sink and shot men fall overboard.

- `SEA-BOAT-HULL-DAMAGE` — Rounds through a boat's hull wall damage the craft according to its armour · `nv-boat-under-fire`, `nv-lcm-engine-hit`, `tut-44-boats-under-fire`
- `SEA-BOAT-PART-DAMAGE` — Hits reach internal parts (engine, magazine) behind the plating and knock out mobility or blow the boat up · `nv-cb90-magazine`, `nv-lcm-engine-hit`
- `SEA-BOAT-BREACH` — A rocket opens a hole in a boat's plating that later rifle fire passes through · `nv-lcm-he-hole`, `tut-90-damage-at-sea`
- `SEA-BOAT-SINKS` — A wrecked boat floods and goes down while its men swim clear · `nv-boat-sinks`, `tut-44-boats-under-fire`
- `SEA-SHOT-MAN-OVERBOARD` — A man hit at the rail of a moving boat falls into the sea, floats and is left behind · `gb-man-overboard`, `tut-44-boats-under-fire`

## `FLAME-WEAPONS` — Flame weapons and burning

Flamethrowers, firebombs and dragon breath set men, buildings, wrecks and ground alight within ROE limits.

- `PEOPLE-FLAME-BREATH-CONE` — A dragon breathes a flame cone that burns those in it, not bystanders, riders or itself · `dr-dragon-breath`
- `PEOPLE-FLAME-RELEASE-GATES` — Flame is withheld when a civilian is in it or the ROE forbids incendiaries · `dr-dragon-holds`, `roe-holds`
- `PEOPLE-FLAMETHROWER-CONE` — A flamethrower sets alight what its cone reaches with a clear line, including a car, not what is shielded · `player-station`, `flamethrower-cone`
- `FIRES-FLAME-JET` — A flamethrower burns the men and vehicles its fuel jet reaches, and solid bodies block it. · `fl-flamethrower-cone`, `tut-60-flame`, `tut-60b-bunker-and-napalm`
- `FIRES-FLAME-THROUGH-OPENING` — Flame put through a window burns men inside the room but not those behind the wall. · `fl-clear-the-bunker`, `tut-60-flame`, `tut-60b-bunker-and-napalm`
- `FIRES-INCENDIARY-ROE` — Incendiary rules of engagement hold flame when civilians are in it or the weapon's ROE forbids it. · `fl-flamethrower-cone`, `fl-roe-holds`, `tut-60-flame`, `tut-60b-bunker-and-napalm`
- `FIRES-GROUND-FIRE` — Ground set on fire keeps burning and hurts people who walk into it later. · `fl-napalm-strike`, `tut-60-flame`, `tut-60b-bunker-and-napalm`
- `FIRES-WRECK-FIRE` — A destroyed tank's wreck catches fire and burns men standing next to it, with time of death recorded. · `th-burning-wreck`
- `AIR-FLAME-ATTACK` — A flame helicopter strafes low and burns infantry but uses rockets instead on armour. · `ah-flame-attack`, `tut-36-attack-from-the-air`
- `FIRES-FIREBOMB-AIR` — An aircraft drops a napalm firebomb that sets everyone in an ellipse alight. · `fl-napalm-strike`, `tut-60-flame`, `tut-60b-bunker-and-napalm`
- `PEOPLE-DRAGON-STRAFE` — A flying dragon strafes men with breath in passes, coming down low and climbing out · `dr-dragon-attack`
- `PEOPLE-BUILDING-BURNS` — A timber building set alight burns and kills those inside; a brick one does not burn · `dr-dragon-village`, `timber-house`
- `FIRES-BUILDING-FIRE` — A flame sets a timber building alight and the fire kills those inside, while a brick one never burns. · `fl-timber-house`
- `FIRES-HOSE-DOUSES` — A fire hose or a fire engine's roof monitor puts out a burning house; the unhosed house beside it burns on · `fw-hose-douses-house`, `fw-fire-engine-monitor`
- `FIRES-FIREFIGHTER` — A firefighter told to put a house out finds a stand from which his hose's water gets into the burning room (never inside the house), sprays it room by room and puts the house out; a fire engine drives up, puts its crew out to do so and plays its roof monitor on the fire; a unit's FireService request makes the HQ send its free engine · `ff-one-fireman`, `ff-crew-puts-out-house`, `ff-callout`
- ⚠ `FIRES-SPREAD` — A fire runs through a wood (faster downwind), never over bare ground, lights the timber houses in its path, and a hose keeps one of them · `fw-fire-spreads-wood`
- `FIRES-ROOM-BY-ROOM` — Any house burns its rooms' contents, room by room through its doors and up its stair; a hose at a door holds the fire on its side · `fw-house-burns-room-by-room`, `fw-hose-holds-at-door`
- `FIRES-STREAM-END` — A water or flame stream ends where its arc comes down: inside a room through a window, against a solid wall outside; the water puts out only the room it reaches · `fw-hose-through-window`, `fw-hose-at-solid-wall`, `fw-monitor-upstairs-window`

## `FRIEND-FOE-TARGETING` — Who a soldier may shoot

Soldiers pick the most threatening hostile, spread fire, never hit friends or neutrals and judge hostility by acts.

- `GROUND-INF-TARGET-PRIORITY` — A soldier shoots the most threatening visible hostile and never the neutral civilian or unseen enemy · `ua-threat-ranking`, `tut-99-friend-foe-and-civilian`
- `PEOPLE-TARGET-PRIORITY` — A soldier engages the armed near threat first and never a civilian · `threat-ranking`
- `PEOPLE-NO-SHOT-NEUTRAL-IN-LINE` — A shooter holds while a civilian is in the line of fire or burst cone and fires once clear · `ua-armed-blend-back`, `ua-armed-shield`, `dr-dragon-holds`, `roe-holds` …
- `PEOPLE-NEUTRAL-NEVER-TARGET` — Neutrals, armed or not, are never targeted until they turn hostile · `ua-civ-neutral-gate`, `sv-night-and-heat`, `threat-ranking`, `tut-20-the-checkpoint`
- `PEOPLE-HOSTILE-BY-ACT` — A covert armed person turns hostile only when aiming, not when drawing, and concealment is respected · `ua-armed-blend-back`, `ua-armed-draw-aim`, `tut-99b-the-covert-man`
- `PEOPLE-WITNESS-MEMORY` — Only the patrol that saw the act remembers a person who has hidden the weapon again · `ua-armed-blend-back`
- ⚠ `GROUND-INF-NO-FRIENDLY-FIRE` — Soldiers in a squad or platoon fight never hit their own side · `of-platoon-attack`, `pc-defend-house`, `uf-car-shootout`, `uf-corner-assault` …
- `TERRAIN-NO-FRATRICIDE-CIVILIANS` — Men clearing a building do not hit their own side or civilians. · `bc-house-clear`, `bc-house-defended`, `bc-room-clear`
- `GROUND-INF-FIRE-DISTRIBUTION` — A squad leader pools contacts and spreads targets among riflemen · `ua-fire-distribution`
- `PEOPLE-FIRE-DISTRIBUTION` — A squad leader spreads fire across targets · `fire-distribution`, `tut-31-fire-and-movement`

## `GRENADES` — Hand grenades

Men throw grenades on arcs, choose them over rifle fire, react to incoming ones, and fragments hurt by posture and cover.

- `FIRES-GRENADE-THROW` — A man throws a hand grenade on a gravity arc that bursts after its fuze, including over low cover at a hidden enemy. · `bt-grenade-posture`, `rf-grenade-reaction`, `ua-grenade-or-rifle`, `tut-101-grenades-and-suppressing-fire` …
- `FIRES-FRAG-POSTURE-COVER` — Fragment injury depends on posture and cover: a standing man behind a low wall is hurt, a prone one is not. · `bt-grenade-posture`, `tut-101-grenades-and-suppressing-fire`
- `FIRES-GRENADE-OR-RIFLE` — Men choose between blind rifle fire and closing to throw a grenade at a target hidden behind cover. · `ua-grenade-or-rifle`
- `FIRES-GRENADE-REACTION` — Men near a landing grenade run clear or go prone, and one may pick it up and throw it back. · `rf-grenade-reaction`, `tut-101b-run-or-throw-back`

## `GUIDED-MISSILE-OPERATION` — A trainee fires a guided missile

A trainee arms a console and fires command-guided, stick-guided and lock-on missiles, steering and re-locking in flight.

- `DEVICES-SACLOS-SIGHT` — A trainee fires a command-guided missile through a sight unit and tracks a moving target with his look to hit it. · `dv-sight-empty`, `dv-sight-procedure`, `dv-steer-in-flight`, `dv-steer-unsteered` …
- `DEVICES-MANUAL-STICK-MISSILE` — A trainee steers a manually guided missile in flight with a stick from a control box. · `dv-steer-manual`, `dv-steer-paused`, `tut-57-guided-missiles`
- `DEVICES-LOCK-ON-MISSILE` — A lock-on missile refuses to launch until TRACK locks a target, then flies to it. · `dv-lock-fire`, `dv-view-cycle`, `tut-57-guided-missiles`
- `DEVICES-RETARGET-IN-FLIGHT` — A wire-linked missile can be switched to stick steering in flight and re-locked onto another target, while an unlinked one flies as launched. · `dv-nolink-fixed`, `dv-retarget-in-flight`, `tut-57-guided-missiles`
- `DEVICES-MISSILE-VIEW` — A shooter switches his view to the missile in flight and back, automatically for auto-view units, with the view returning when the flight ends. · `dv-lock-lost`, `dv-steer-view-toggle`, `dv-view-cycle`, `tut-57-guided-missiles`
- `DEVICES-LOCK-LOST` — A seeker missile loses lock when its target moves behind cover, shows NO LOCK and does not hit the hidden target. · `dv-lock-lost`, `tut-57-guided-missiles`
- `DEVICES-CONSOLE-PROCEDURE` — A weapon console or sight unit goes through off, self-test, standby and armed, refusing early or paused presses and arming an empty launcher. · `dv-rws-lock`, `dv-rws-look-lay`, `dv-rws-mg`, `dv-rws-remote` …

## `INDIRECT-FIRE` — Mortars and artillery

Mortars and guns fire adjusted missions and time-on-target strikes, bursts are sheltered by floors and launches are heard.

- `GROUND-FIRE-ARTILLERY-STRIKE` — A battery lands a time-on-target strike on an aim point · `agg-shelled-unit`, `tut-73-units-that-fight-as-one`, `tut-73b-out-of-ammunition`, `tut-73c-dug-in` …
- `FIRES-MORTAR-ARTY-FIRE-MISSION` — Crewed mortars and self-propelled guns fire on a called target, with adjusting rounds, fire for effect and time-on-target. · `bt-mortar-roof`, `ua-indirect-fire`
- ⚠ `PEOPLE-MORTAR-FIRE` — Mortar crews man tubes and fire bursts onto a target without hitting their observer · `tut-23-indirect-fire`
- `FIRES-HEAR-LAUNCH` — A squad hears a distant mortar launch and reports indirect fire near the tubes. · `uc-request-chain`
- `FIRES-BLAST-BUILDING-SHELTER` — Mortar bombs burst on roofs or in courtyards, and floor slabs protect a man inside from the roof burst. · `bt-mortar-roof`

## `INSURGENT-ATTACKS` — Bombs and motorcycle raids

Car bombs, suicide vests, parked motorcycle bombs, drive-by shootings and motorcycle swarm raids.

- `PEOPLE-CAR-BOMB` — A charge in a car's boot is set off near soldiers or at a checkpoint and hurts those close · `cp-compliant-bomber`, `cp-vbied`, `ua-car-bomb`, `tut-20-the-checkpoint`
- `PEOPLE-HIDDEN-BOMB` — A walking bomber with a concealed vest stays neutral until the blast, whose casualties follow distance · `ua-armed-bomber`
- `GROUND-MOTO-PARKED-BOMB` — Riders park a bomb on a motorcycle, walk clear and it detonates on a timer · `ua-moto-parked-bomb`, `tut-37-the-motorcycle-raid`
- `GROUND-MOTO-DRIVE-BY` — A motorcycle pillion rider fires or throws a grenade at a post while passing and escapes · `ua-moto-drive-by`, `ua-moto-drive-by-grenade`, `tut-37-the-motorcycle-raid`
- `GROUND-MOTO-SWARM-RAID` — A group of motorcycles converges from several bearings, fights and disperses to a rally point · `ua-moto-swarm-raid`, `tut-37-the-motorcycle-raid`

## `REMOTE-WEAPON-STATION` — Remote weapon stations

A gunner lays a remote weapon by stick or look, locks and leads targets, and consoles command uncrewed guns.

- `DEVICES-RWS-STICK-LAY` — A gunner lays a vehicle's remote weapon station with the stick at a lay rate, and the gun follows onto the ranged line and fires. · `dv-rws-mg`, `dv-rws-point`, `tut-56-remote-weapon-station`
- `DEVICES-RWS-LOOK-LAY` — A gunner lays a remote weapon station by turning his look, held during pause with no jump afterwards. · `dv-rws-look-lay`
- `DEVICES-RWS-FIRE-MODES` — A remote weapon fires single, burst or automatic according to its mode switch. · `dv-rws-modes`, `tut-56-remote-weapon-station`
- `DEVICES-RWS-LOCK-LEAD` — A remote weapon station locks a moving target, leads it and hits it; unlocked it fires only along the cross's line. · `dv-rws-lock`, `dv-rws-unlocked`, `tut-56-remote-weapon-station`
- `DEVICES-RWS-RANGED-POINT` — A remote weapon station ranges a distant parked target under the cross, converges and hits it without a lock. · `dv-rws-point`, `tut-56-remote-weapon-station`
- `DEVICES-REMOTE-GUN` — A console operator fires a free-standing uncrewed gun, whose own brain lays and shoots it. · `dv-rws-remote`
- `DEVICES-MULTI-GUN-CONSOLE` — One console commands two remote guns; only the selected one fires and the other holds. · `dv-rws-two-guns`, `tut-56-remote-weapon-station`
- `DEVICES-UNPAIRED-AUTO-WEAPON` — An automatic weapon with no console engages enemies on its own, including moving vehicles. · `dv-ai-ground-unchanged`, `dv-sentry-unchanged`
- `TRAINING-FC-SIGHT-EYE` — Target first-seen is judged by the man's own eye, not the remote weapon station's sight. · `fc-sight-record`

## `SMALL-ARMS-FIRE` — Rifle fire and suppression

Riflemen fire bursts sized by range, suppress unseen positions and hit targets, calibrated against real firefights.

- `PEOPLE-BURST-DISCIPLINE` — Riflemen choose burst length by range and fire suppressing bursts from memory · `rifle-bursts`
- `FIRES-BURST-DISCIPLINE` — Riflemen size their bursts by range and fire longer suppressing bursts at unseen positions. · `rifle-bursts`, `tut-101c-short-and-suppressing-bursts`
- `FIRES-BLIND-SUPPRESS` — Men fire at a last-known or remembered position they cannot see, putting the enemy under fire. · `rifle-bursts`, `ua-grenade-or-rifle`, `tut-101c-short-and-suppressing-bursts`
- `GROUND-FIRE-DIRECT-HIT` — A unit fires on a target on order and damages it · `ua-three-hosts`, `hsm-channel-e2e`, `test-fire`, `tut-88-macros-and-the-director` …
- `GROUND-FIRE-BEYOND-BOUNDS` — Rounds hit targets outside the terrain's bounds · `cv-traffic-fire`
- `TERRAIN-OPEN-GROUND-FIREFIGHT-MEASURE` — Two squads fight across open ground at 100, 200 and 275 m, recording casualty times for calibration against stochastic resolution. · `c8-open-100`, `c8-open-200`, `c8-open-275`, `tut-42-mg-and-rifle-line`
- `PEOPLE-ACCURACY-SKILL` — A scenario skill amplifier changes side accuracy · `lethality-accuracy`

## `TRAINEE-RIFLE` — A trainee's rifle and ballistics

A trainee fires a rifle device or replica with fire modes, reloads, clears stoppages, and rounds fly true ballistics.

- `DEVICES-RIFLE-DEVICE` — A trainee fires a rifle through its device with safe, single and auto lever settings, as human shots without AI spread. · `dv-rifle-crosshair`, `dv-rifle-window`, `tut-38-rifle-range`
- `DEVICES-RIFLE-BALLISTICS` — A rifle zeroed at 100 m drops below its aim point at 300 m under true ballistics. · `dv-rifle-crosshair`, `tut-38-rifle-range`
- `TRAINING-BALLISTIC-WIND` — Wind drifts a bullet by the ballistically derived amount. · `mk-wind`, `mk-wind-calm`, `tut-59-the-trainees-rifle`
- `TRAINING-TEST-AIM-SWAY` — A scripted shooter places rounds at exact face offsets with seeded sway. · `mk-sway`
- `TRAINING-WEAPON-STOPPAGE` — A weapon stoppage blocks firing until the trainee charges the weapon, with a HUD banner only when no physical replica is used. · `wm-instructor-stoppage`, `wm-replica-no-banner`, `wm-split`, `tut-59-the-trainees-rifle`
- `TRAINING-WEAPON-NATURAL-STOPPAGE` — Weapons jam on their own only when a per-round chance is configured. · `wm-natural-off`, `wm-natural-seeded`, `tut-59-the-trainees-rifle`
- `TRAINING-DEVICE-REPLICA-WEAPON` — A replica weapon is a real weapon in the trainee's hands with that weapon's own fire modes. · `tr-checkin-no-kit`, `tr-replica-pistol`, `tr-replica-weapon-spawn`
- `TRAINING-DEVICE-REPLICA-RELOAD` — A rifle replica's trigger, fire selector and magazine drive the man's weapon, including reload. · `tr-device-magazine`, `tut-59-the-trainees-rifle`

## `HOUSE-CLEARING` — A squad clears a house

Squads stack, grenade, breach and clear rooms and buildings, deciding by doctrine whether to clear or bypass.

- `GROUND-INF-ENTER-CLEAR-HOUSE` — Soldiers enter and clear buildings, including approaching from a windowless side and fighting a defender inside · `ia-area-clear`, `ia-house-hunt`, `pc-urban-ambush`, `tut-95-houses-held-and-cleared`
- ⚠ `PEOPLE-CLEAR-BUILDING` — A squad clears a building room by room without hitting civilians · `tut-29-clearing-a-house`
- `PEOPLE-HOUSE-DUEL` — A defender fights from a house and an attacker clears it, optionally following a plan to fire from cover · `tut-1-house-duel`, `tut-1b-house-duel-plan`, `tut-2-squad-house`
- ⚠ `TERRAIN-SQUAD-CLEARS-BUILDING` — A squad clears a building room by room from its front door and reports it cleared. · `bc-house-clear`, `bc-house-defended`
- `TERRAIN-SQUAD-CLEARS-ROOM` — A squad stacks beside a door, breaches and clears a single room, entering one man at a time. · `bc-room-clear`
- `TERRAIN-GRENADE-BEFORE-ENTRY` — A clearing drill throws a grenade into a room it knows or suspects is held before entering. · `bc-room-clear`, `bd-sixth-sense-clear-known`
- ⚠ `TERRAIN-FIGHT-DOORWAY-FROM-PIE` — A stack under fire at the way in fights from beside the doorway instead of walking through it, and enters after a lull. · `bc-house-defended`
- ⚠ `PEOPLE-SQUAD-ASSAULT` — A squad gathers out of sight and assaults a defended house · `tut-2-squad-house`
- ⚠ `FRONT-SQUAD-DRONE-FIRST-CLEAR` — A squad clearing a house sends its drone in first and then goes to the room where it found the enemy · `front-house-drone-first`
- ⚠ `GROUND-CMD-REACT-BUILDING-FIRE` — A platoon fired on from a building decides by doctrine to clear it or to bypass it · `pc-ambush-bypass`, `pc-urban-ambush`

## `HOUSE-DEFENCE` — Defending a building

Defenders take window and roof posts, fire first when alerted, drop grenades on wall-huggers and relocate between windows.

- `GROUND-INF-DEFEND-HOUSE` — A squad defends a multi-storey building from window and roof posts, holds fire until the sector is entered and displaces under fire · `agg-squad-holds-house`, `ia-house-hunt`, `sq-defend-house`, `pc-defend-house` …
- `TERRAIN-DEFEND-HOUSE-WINDOW` — A man defending a house takes a window post and fights an attacker outside from it. · `bt-window-duel`, `gw-fire-out`
- `TERRAIN-ALERTED-DEFENDER-FIRES-FIRST` — A defender in a house alerted by an approaching man fires first when the attacker does not know the house is held. · `bd-sixth-sense-clear`
- `FIRES-DEFEND-AGAINST-WALL-HUGGER` — Building defenders deal with an enemy against their wall by dropping a grenade on them. · `rf-wall-hugger`
- `FIRES-AT-AMBUSH-RELOCATE` — An anti-tank man fires from a building window, moves to another window, and the ambushed vehicles fire back. · `ua-rpg-window`

## `MARCH-DANGER-CROSSING` — Marching and crossing danger areas

Squads and platoons march in file and order, take concealed approaches and cross roads and open ground by drill.

- `GROUND-INF-SQUAD-MARCH` — A squad marches in file at march pace with stragglers closing up on the lead's trail · `ua-squad-march-loose`, `pc-urban-move`, `tut-64-crossing-danger`, `tut-64b-contact-in-the-street`
- `GROUND-INF-DANGER-AREA-CROSSING` — A marching squad recognises open ground on its route and crosses it by bounding · `ua-squad-bound-open-ground`
- ⚠ `PEOPLE-DANGER-CROSSING` — A squad crosses a road as a danger area · `tut-30-shaping-the-ground`
- `TERRAIN-DANGER-CROSSING-SOLO` — A lone man senses danger areas (road crossings), rates them by enemy watch, holds until safe and then crosses. · `ua-danger-crossing`, `ua-danger-crossing-bp`, `tut-64-crossing-danger`, `tut-64b-contact-in-the-street`
- `TERRAIN-SQUAD-ROAD-CROSSING` — A squad crosses a road by drill: security set, pairs cross, far side watches, reform and march on. · `ua-squad-danger-crossing`
- `TERRAIN-SQUAD-CROSSING-CONTACT` — A squad that meets contact mid-crossing drops the drill and fights while split across the road. · `ua-squad-danger-crossing-contact`, `tut-64-crossing-danger`, `tut-64b-contact-in-the-street`
- `TERRAIN-SQUAD-CROSSING-HOLD` — A squad low on ammunition holds at a threatened crossing instead of crossing. · `ua-squad-danger-crossing-hold`, `tut-64-crossing-danger`, `tut-64b-contact-in-the-street`
- ⚠ `GROUND-CMD-URBAN-MOVE` — A platoon moves along a multi-leg urban route with squads following in order at spacing · `pc-ambush-bypass`, `pc-urban-ambush`, `pc-urban-move`
- `GROUND-INF-COVERED-APPROACH` — A soldier advances along a concealed approach and engages enemies coming up the street · `ua-universal-soldier`

## `PLATOON-ATTACK` — Platoon and battalion attacks

Platoons attack with a base of fire and manoeuvre squads, flank machine guns and run battalion-timed attacks.

- `GROUND-CMD-PLATOON-ATTACK` — A platoon attacks with one squad as base of fire while others bound, assault and clear the objective · `of-platoon-attack`, `llm-platoon-attack`, `pc-attack-dry`, `pc-defend-house` …
- ⚠ `PEOPLE-PLATOON-ATTACK` — A platoon attacks across open ground with support and manoeuvre squads, using cover, without friendly fire · `platoon-attack`
- ⚠ `GROUND-INF-PLATOON-FLANK-CONTACT` — A platoon contacted on one squad keeps manoeuvring with other squads rather than freezing · `of-platoon-attack`, `of-platoon-flank-contact`
- ⚠ `GROUND-INF-MACHINE-GUN-FLANK` — A platoon attacks a machine-gun house by suppressing it and going round through back gardens while staying off the street · `village-street-mg-flank`
- ⚠ `GROUND-CMD-BATTALION-CHAIN` — A battalion HQ to company to platoon chain executes a timed attack against a defending company · `cc-battalion`, `cc-battalion-collapse`, `cc-battalion-stall`
- ⚠ `GROUND-CMD-BOUND-HOLD-RESUME` — A platoon bounds squad by squad on set reports, holds on an enemy spot and then resumes its task · `cc-platoon-bound`, `tut-94-the-platoon-attack`
- `GROUND-CMD-SKIP-DEAD-SQUAD` — A platoon march orders only its live squads and does not wait for a wiped-out one · `sl0-platoon-march`

## `REACT-TO-CONTACT` — Reacting to being fired on

Soldiers open and return fire, get low and into cover, avoid bunching and break contact when outmatched.

- `GROUND-INF-REACT-TO-CONTACT` — A squad under first fire returns fire within seconds and gets into cover instead of standing in the open · `of-platoon-flank-contact`, `of-squad-bounds-to-contact`, `of-squad-meets-fire-team`, `uf-car-shootout` …
- `GROUND-INF-BREAK-CONTACT` — An outmatched squad returns fire then withdraws cover to cover out of the enemy's sight instead of assaulting · `of-squad-outmatched`, `tut-86-first-contact`, `tut-86b-the-squad-under-fire`, `tut-86c-caught-in-the-open`
- `GROUND-INF-SELF-REFLEX` — An unordered soldier reacts to hostile fire by his SOP, while an inert one does not · `df-lone-soldier-reflex`, `tut-86-first-contact`, `tut-86b-the-squad-under-fire`, `tut-86c-caught-in-the-open`
- `GROUND-INF-UNDER-FIRE-REFLEX` — A soldier under near misses crouches, rushes, drops prone, stays pinned, then sidesteps and moves on · `uf-alone-under-fire`, `uf-squad-under-fire`
- `FIRES-PINNED-DOWN` — A man caught alone under fire drops prone, returns fire and crawls to cover. · `rf-pinned-in-open`, `tut-86-first-contact`, `tut-86b-the-squad-under-fire`, `tut-86c-caught-in-the-open`
- `FRONT-RETURN-FIRE` — A man under aimed fire shoots back within 10 s · `front-foxhole-vs-rifle`, `front-trench-assault-under-drone`
- `FRONT-OPEN-FIRE-ON-SIGHT` — A soldier with default SOP and no task opens fire on a hostile he sees · `front-foxhole-vs-rifle`, `front-open-fire`
- `FRONT-NO-UPRIGHT-UNDER-FIRE` — A soldier under aimed fire gets low or to cover, in a foxhole, trench or the open · `front-foxhole-vs-rifle`, `front-trench-assault-under-drone`, `front-trench-occupy`
- `FRONT-NO-BUNCHING` — Defenders do not bunch up while fighting · `front-trench-assault-under-drone`
- ⚠ `GROUND-INF-STREET-FIGHT-COVER` — Squads fighting down a street keep to cover and walls instead of bunching in the open · `uf-car-shootout`, `uf-corner-fight`, `pc-corridor-fight`, `village-street-fight` …

## `SOLDIER-CONDITION` — Wounds, casualty care and morale

Wounded men drop out and are cared for, leaders are replaced, and health and nerve decide posture, aggression and breaking.

- `GROUND-INF-INCAPACITATED` — A man wounded below the incapacitated line loses movement and fire and lies where he is · `ua-fire-distribution`
- `PEOPLE-WOUNDED-OUT` — A badly hurt man goes prone and stops moving and shooting · `fire-distribution`, `tut-25-the-wounded`
- `GROUND-INF-CASUALTY-CARE` — A squad covers while its medic drags a downed man to cover · `ua-casualty-care`, `ua-casualty-care-leader`
- `PEOPLE-CASUALTY-CARE` — A squad medic carries a casualty to cover under covering fire · `casualty-care`, `tut-25-the-wounded`
- `GROUND-INF-CASUALTY-DEFERRED` — A squad under heavy fire postpones rescue until the fire dies down · `ua-casualty-care-heavy`
- `GROUND-INF-LEADER-SUCCESSION` — The next man takes command when the squad leader goes down · `ua-casualty-care-leader`
- `GROUND-INF-REVIVE` — A killed soldier can be revived to full health with movement and fire restored · `ua-revive`, `tut-112-nerve-bravery-and-the-wounded`
- `GROUND-INF-POSTURE-BY-HEALTH` — A soldier chooses fight or defend posture from his health without flickering · `ua-posture`, `ua-three-hosts`, `tut-112-nerve-bravery-and-the-wounded`
- `GROUND-INF-TEMPERAMENT-AGGRESSION` — Bravery changes how aggressively a soldier attacks · `ts-aggression`
- `GROUND-INF-STRESS-BREAK` — Soldiers under fire break, surrender or hold according to nerve, resolve and obedience · `ts-fire-discipline`, `ts-house-defenders`, `ts-three-defenders`, `uf-squad-under-fire` …

## `SOLDIERS-VS-DRONES` — Soldiers reacting to drones

Squads post sky watchers, hold fire at recon drones, shoot attacking FPVs, stay in foxholes and keep fighting under drones.

- `PEOPLE-DRONE-SOLDIER` — A squad's sky watcher does not shoot the recon drone, switches a hand jammer briefly and stops the FPV · `tut-m3-soldiers-vs-drones`
- `FRONT-BLIND-PASS-HOLD` — Soldiers hold fire at a drone that only flies past, and the man in a foxhole stays in it · `front-fpv-bait`
- `FRONT-HOLD-FIRE-ON-RECON` — Soldiers do not shoot at a recon drone that is not attacking · `front-hold-fire`, `front-trench-assault-under-drone`
- `FRONT-FIRE-AT-ATTACKING-DRONE` — Riflemen shoot at, and sometimes down, an FPV that is attacking them · `front-fpv-vs-rifles-share-1`, `front-fpv-vs-rifles-share-2`, `front-fpv-vs-rifles-share-3`, `front-fpv-vs-rifles-share-4` …
- `FRONT-DEFEND-UNDER-DRONE` — A defending squad under a watching recon drone keeps fighting instead of all hiding · `front-trench-assault-under-drone`
- `FRONT-FOXHOLE-STAY` — A man in a foxhole stays in it when a drone dives on him · `front-foxhole-vs-fpv`, `front-fpv-bait`
- `FRONT-SKY-WATCH` — A squad posts one sky watcher per fireteam, who spots drones sooner, and rotates the duty · `front-jammer-burst`, `front-sky-watch`
- `FRONT-GUNNER-ONLY-ENGAGES-DRONE` — Under a diving FPV only the targeted gunner fires and the others get low · `front-hold-fire`

## `SQUAD-MANOEUVRE` — Squad fire and movement

Squads bound by halves and buddy pairs, keep a base of fire, flank and reposition to regain sight.

- `GROUND-INF-BOUND-AT-CONTACT` — A squad bounds with each bound ending in cover and then fights forward by fire and movement · `of-squad-bounds-to-contact`, `of-squad-meets-fire-team`, `tut-86-first-contact`, `tut-86b-the-squad-under-fire` …
- `GROUND-INF-BOUNDING-OVERWATCH` — A squad bounds by halves to cover points on 'set' reports and holds fire until contact · `ua-bounding-overwatch`, `ua-squad-bound-open-ground`
- `PEOPLE-BOUNDING-OVERWATCH` — A squad crosses or advances by bounding overwatch, holding fire until contact · `bounding-overwatch`, `platoon-attack`, `squad-bound-open-ground`
- `GROUND-INF-FIRE-AND-MOVEMENT` — A squad closes under contact by halves, one suppressing while the other rushes on covering fire · `ua-fire-and-movement`, `uf-squad-under-fire`
- `PEOPLE-FIRE-AND-MOVEMENT` — A squad in contact closes by halves, one covering while one rushes · `fire-and-movement`, `tut-31-fire-and-movement`
- `GROUND-INF-BUDDY-PAIRS` — Within the moving half, buddy pairs rush and cover each other in turn · `ua-fire-and-movement-pairs`, `tut-87-bounds-and-rushes`, `tut-87b-the-base-of-fire`
- `FIRES-FIRE-AND-MANOEUVRE` — A squad keeps a base of fire while another man or element moves to a flank. · `rf-car-squads`, `tut-87-bounds-and-rushes`, `tut-87b-the-base-of-fire`
- `FIRES-FIGHT-REPOSITION` — Men in a firefight do not sit idle: they change firing spots and flank with no orders. · `rf-car-duel`, `rf-car-squads`, `rf-house-obstacle`, `tut-87-bounds-and-rushes` …
- ⚠ `GROUND-INF-FLANK-CORNER-ASSAULT` — A squad attack suppresses from one side and assaults from a side the defender does not watch · `uf-corner-assault`
- `GROUND-INF-REGAIN-SIGHT` — A soldier whose target moves out of sight flanks or takes a firing position to regain sight and fire · `ua-attack-approach`

## `TRENCH-FIGHTING` — Fighting from and for trenches

Squads occupy and fight from trenches, leave them on order and assault enemy trenches.

- `FRONT-TRENCH-FIRE` — A squad defends and returns fire from a trench · `front-trench-assault-under-drone`, `front-trench-occupy`
- `FRONT-TRENCH-OCCUPY` — A squad takes up fighting positions standing on a trench's boards · `front-line-terrain`, `front-line-terrain-short`, `front-trench-exit`, `front-trench-occupy`
- ⚠ `FRONT-TRENCH-ASSAULT` — A squad assaults a trench: fire, grenade into it, get in and clear it · `front-trench-assault`, `front-trench-clear`, `front-trench-junction`
- ⚠ `FRONT-TRENCH-DEFEND` — A squad defends a trench from inside it: turns to the corner an attacker will come round, grenades it, reinforces along the boards, falls back corner by corner, never over the top · `front-trench-defend`
- `PEOPLE-DEFEND-TRENCH` — A squad occupies trench fighting positions and fights from them without standing upright in sight · `tut-m1-ground`
- ⚠ `FRONT-TRENCH-EXIT` — A squad climbs out of a trench together on an order and not before · `front-trench-exit`

## `FOOT-MOVEMENT` — Walking, going prone and climbing ladders

Walkers slow on slopes, go prone at walls and berms, and climb ladders upright.

- ⚠ `FRONT-WALK-GRADE` — A walking man is slowed by slopes and banks, scrambles steep ones and still gets across · `front-slope-walk`
- `GROUND-INF-PRONE-CLEARANCE` — A man asked to go prone near a wall is pushed back or turned so his body does not pass through it, or stays crouched if it cannot fit · `bt-prone-alcove-stays-crouched`, `bt-prone-wall-push-back`, `bt-prone-wall-turn`
- `GROUND-INF-PRONE-REST-BERM` — A man goes prone behind a low berm without being shifted, resting his rifle over it · `bt-prone-berm-post`
- ⚠ `PEOPLE-LADDER` — A man climbs a ladder upright to a roof · `tut-9-underground`
- `TERRAIN-CLIMB-LADDER-ROOF-TOWER` — A man climbs a building's outer ladder, a placed ladder or a tower ladder, upright and visible on it. · `lt-ladder-roof`, `lt-placed-ladder`, `lt-tower-lookout`
- `TERRAIN-LADDER-REMOVED` — If a ladder is destroyed on the way, the move ends as unreachable and nobody climbs it. · `lt-ladder-removed`
- `TERRAIN-SHAFT-LADDER-EXIT` — A man leaves a tunnel up the ladder in its end shaft. · `lt-tunnel-shaft-exit`

## `SWIMMING-FORDING` — Swimming and fording water

Ordered men swim and climb out, vehicles ford within their depth, amphibians swim, and unordered units take bridges.

- `SEA-SWIM-ORDERED-CROSSING` — A man under a ford or ashore order swims through water as part of one route and lands · `nv-archipelago`, `nv-man-overboard`, `tut-81-swimmers`, `tut-81b-the-ford`
- `SEA-NO-SWIM-UNORDERED` — Without a ford order, infantry take the bridge and never enter the water · `nv-archipelago`, `nv-unordered-no-swim`, `sp-outer-ford`, `tut-81-swimmers` …
- `SEA-CLIMB-OUT-OF-WATER` — A swimmer hauls himself out onto a quay wall · `nv-quay-climb`, `tut-81-swimmers`, `tut-81b-the-ford`
- `SEA-FORD-ON-OUTER-GROUND` — On the coarse outer terrain, ordered men and vehicles wade a road ford · `sp-outer-ford`, `tut-81-swimmers`, `tut-81b-the-ford`
- `SEA-VEHICLE-FORD-ORDERED` — A vehicle ordered to ford drives across water within its fording depth · `sp-outer-ford`, `vf-truck-ford-ordered`, `tut-26-water-crossing`, `tut-81-swimmers` …
- `SEA-VEHICLE-FORD-DEPTH-LIMIT` — A vehicle never enters water deeper than it can ford and goes round instead · `vf-hmmwv-too-deep`, `vf-tank-brook-car-round`, `tut-26-water-crossing`
- `SEA-VEHICLE-FORD-UNORDERED` — Unordered vehicles cross shallow brooks but take a bridge rather than a ford · `vf-convoy-takes-bridge`, `vf-tank-brook-car-round`, `tut-26-water-crossing`
- ⚠ `SEA-AMPHIBIAN-SWIMS` — An amphibious vehicle swims deep water and climbs out, unordered · `am-river-swim`, `am-ship-to-beach`, `tut-26-water-crossing`

## `TRENCH-TUNNEL-MOVEMENT` — Moving in trenches and tunnels

Men get in and out of trenches low, move along boards and walk tunnels under rivers.

- `TERRAIN-TRENCH-CLIMB-OUT` — A man climbs out of a V trench without standing upright on its edge. · `lt-trench-climb-out`
- `TERRAIN-TRENCH-GET-IN` — A man gets down into a V trench from the ground, staying low over the lip. · `lt-trench-jump-in`
- `TERRAIN-PLAYER-TRENCH-CLIMB` — A player-possessed soldier climbs out of a trench with the up key and walks back down. · `front-player-trench`
- `FRONT-TRENCH-MOVE` — A man moves along a trench on its board floor without climbing out · `front-bunker`, `front-line-terrain`, `front-line-terrain-short`, `front-side-dugout` …
- `TERRAIN-TUNNEL-UNDER-RIVER` — A man walks an infantry tunnel under a river without climbing out over the top. · `ug-tunnel-under-river`
- ⚠ `PEOPLE-TUNNEL-UNDERGROUND` — Men cross under a river through a tunnel from trench to trench, and a drone reaches into a buried dugout · `tut-9-underground`
- `FRONT-TRENCH-LOW-POSTURE` — A man moving in a trench crouches so he is not upright in enemy sight · `front-trench-move`

## `VEHICLE-DRIVING` — Ground vehicle driving and collisions

Vehicles drive and route round obstacles within their grade, stop at each other, and heavy ones push, crush and ram.

- `GROUND-VEH-MOVE` — A vehicle drives to an ordered point and stops there · `intent-order-while-paused`, `test-move`
- `TERRAIN-LOW-WALL-VEHICLE-BARRIER` — Vehicles roll over a 10 cm kerb but are stopped by a 1 m garden wall. · `tt-dozer-breach`
- `TERRAIN-VEHICLE-ROUTES-ROUND-BUILDING` — A vehicle drives around a building on the vehicle route to reach its point. · `tt-nav-los`, `tut-71-seeing-and-hiding`, `tut-71b-the-still-man`, `tut-71c-earth-and-timber`
- `FRONT-VEHICLE-GRADE-LIMIT` — A vehicle only drives slopes its type's grade allows and slows on steep ones · `front-slope-vehicles`, `front-vehicle-unreachable`
- `FRONT-VEHICLE-ROUTE-OBSTACLES` — Vehicles route around anti-tank ditches and berms · `front-line-terrain`, `front-line-terrain-short`, `front-slope-vehicles`, `tut-103-slopes-and-steep-ground`
- `FRONT-VEHICLE-NEAREST-REACHABLE` — A vehicle sent somewhere it cannot go drives to the nearest point it can reach · `front-vehicle-unreachable`
- `FRONT-VEHICLE-HULL-TILT` — A vehicle hull pitches to follow the ground and stays level on the flat · `front-slope-vehicles`
- `GROUND-VEH-CREW-SWITCHES` — Vehicle lights, light discipline and crew hatches follow the crew's settings, including blackout at night · `va-crew-switches`, `va-lights-night`
- `GROUND-VEH-RAM-STOP` — Vehicles are impenetrable: a ramming car stops at the other vehicle and both are damaged · `vv-car-rams-truck`
- `GROUND-VEH-HEAVY-PUSH-CRUSH` — A heavy vehicle shoves a light one aside (bulldozer) or drives over and crushes it (tank) · `vv-dozer-pushes-car`, `vv-tank-crushes-car`, `tut-92-rams-and-crushes`
- `GROUND-VEH-RUN-OVER-PERSON` — A heavy vehicle driving over a man kills him and leaves a bystander unharmed · `ua-dozer-runover`
- `PEOPLE-CAR-RAM-BARRIER` — A car rams through a weak barrier at speed · `cp-ram-barrier`, `tut-20b-ram-barrier`

## `AUDIO` — Procedural sound

Weapons, the world and authored ambience layers produce procedural sound.

- `PEOPLE-AUDIO-WEAPONS` — Weapon sounds come from procedural models: rifle shots, a weapon's own automatic burst, flamethrower sequence · `audio-auto-fire`, `audio-flamethrower`, `audio-rifle-bursts`
- `PEOPLE-AUDIO-WORLD` — World sounds come from procedural models: footsteps by ground, engines, fire crackle, glass, animal calls · `audio-dozer-breach`, `audio-fire`, `audio-footsteps`, `audio-glass` …
- `PEOPLE-AMBIENCE` — Authored and triggered ambience layers (distant war, air-raid siren) start and end on time · `ambience-air-raid`

## `HEARING-CONTACTS` — Hearing and contact memory

Sentries see within view cones, hear and localise shooters, fuse sight and sound and forget hidden enemies.

- `PEOPLE-HEAR-LOCALISE` — Listeners hear one shooter through walls, doors, windows or open ground and hold exactly one contact where the shooter is · `pe-house-shot`, `pe-one-shot-four-ears`, `pe-wall-and-door`, `tut-72-what-they-hear` …
- `PEOPLE-HEAR-TWO` — Two separate shooters heard stay two contacts · `pe-two-shooters`, `tut-72-what-they-hear`, `tut-72b-a-shot-in-the-house`, `tut-72c-steps-round-the-corner` …
- `PEOPLE-SEE-HEAR-FUSE` — A seen shooter's shots are attributed to the sighting, with no phantom heard contact · `pe-seen-shooter`
- `PEOPLE-STEPS-ROUND-CORNER` — Footsteps behind a building are heard only as a place to look, not a position · `pe-steps-round-corner`, `tut-72-what-they-hear`, `tut-72b-a-shot-in-the-house`, `tut-72c-steps-round-the-corner` …
- `PEOPLE-BURSTS-NOT-ENEMY` — Shell bursts never create phantom enemy contacts · `pe-shelled`, `tut-72-what-they-hear`, `tut-72b-a-shot-in-the-house`, `tut-72c-steps-round-the-corner` …
- `PEOPLE-MEMORY-DECAY` — A hidden enemy is remembered for a while and then forgotten · `pe-seen-then-hidden`, `tut-102b-seen-then-hidden`
- `PEOPLE-VIEW-CONE` — A sentry's view cone hides a person behind them until seen or heard; they then turn toward the sound · `ld-sentry-surprise`, `ld-sentry-surprise-360`, `tut-102-sentries-and-the-senses`

## `SIGHT-CONCEALMENT` — Line of sight and concealment

Walls, earth, vegetation, roofs and the sea horizon block sight, glass does not, and stillness and camouflage delay detection.

- `TERRAIN-SEE-THROUGH-GLASS` — Glass does not block sight, so shooters keep engaging a man behind a pane. · `gw-fire-out`, `gw-shoot-the-window`
- `TERRAIN-WALL-BLOCKS-SIGHT` — A high wall blocks sight while a target in the open is seen. · `tt-nav-los`, `tut-71-seeing-and-hiding`, `tut-71b-the-still-man`, `tut-71c-earth-and-timber`
- `TERRAIN-EARTH-BLOCKS-SIGHT` — Men in buried rooms or dugouts are not visible through the earth, while men in trenches are. · `ug-dugout-hidden`, `ug-earth-rules`, `tut-71-seeing-and-hiding`, `tut-71b-the-still-man` …
- `FRONT-LOG-COVER` — A fallen trunk is recorded as cover a man can use · `front-log-cover`, `tut-71-seeing-and-hiding`, `tut-71b-the-still-man`, `tut-71c-earth-and-timber`
- `FRONT-VEGETATION-HIDES` — A man crouched in a tree line is not seen across a field while one in the open is · `front-line-terrain`, `front-line-terrain-short`, `tut-102c-the-hedge-hides`
- `FRONT-MOTION-CAMOUFLAGE` — A still, camouflaged man takes longer to be seen than a moving one but is still seen · `front-still-vs-recon`, `tut-71-seeing-and-hiding`, `tut-71b-the-still-man`, `tut-71c-earth-and-timber`
- `FRONT-THIN-ROOF` — A thin branch roof hides a man from a drone overhead but does not protect him from its burst · `front-dugout-vs-bomber`
- ⚠ `SEA-RADAR-SEA-HORIZON` — Sensors cannot see targets below the earth's curved sea horizon, and height extends the range · `sp-hull-down`, `sp-radar-horizon`

## `WEATHER-NIGHT-THERMAL` — Night, weather and thermal sight

Night and fog limit sight, weather regions can be driven through, and thermal sensors see heat sources and marks.

- `PEOPLE-NIGHT-SIGHT` — Night shortens sight range · `ua-night-sensing`, `tut-24-night-smoke-and-weather`
- `PEOPLE-FOG-SIGHT` — Fog limits sight range to the visibility · `ua-weather-sensing`, `tut-24-night-smoke-and-weather`
- `PEOPLE-WEATHER-REGIONS` — Local weather regions (fog, overcast) can be driven through · `ua-weather-regions`
- `PEOPLE-THERMAL-CONTACT` — A thermal observer detects a person, a sun-heated hull or an idling engine by temperature contrast, and not a cold or matching-background one · `th-hull-in-the-sun`, `th-hull-on-hot-soil`, `th-idling-tank`, `th-man-at-dawn` …
- `PEOPLE-HEAT-SOURCES` — The simulation produces heat and light sources (engine, lamps, body, burning wreck) for night and thermal views · `sv-night-and-heat`, `air-assault`
- `PEOPLE-HEAT-MARK` — A vehicle that idled leaves a warm ground mark when it drives off · `sv-night-and-heat`, `th-vehicle-left-warm-spot`

## `OBJECTIVES-TRIGGERS` — Scenario objectives, triggers and match rules

Objectives, phases and triggers judge and drive the exercise, including team match rules.

- `PEOPLE-OBJECTIVES` — Objectives are judged achieved or failed by zones, holds and deadlines and roll up into a scored composite · `sr-objectives-march`, `sr-triggers-march`, `tut-21-triggers-and-objectives`
- `PEOPLE-TRIGGERS` — Triggers fire on time or objective status to send messages, switch objectives, spawn units and end the exercise · `sr-triggers-march`, `showcase-bridgehead`, `tut-13-bridging`, `tut-21-triggers-and-objectives`
- ⚠ `PEOPLE-MATCH-RULES` — Team domination/match rules: capture points, ticket drain, scores, timed supply drops, comeback and respawn · `player-station`, `showcase-crossfire`
- ⚠ `PEOPLE-PHASED-MISSION` — A chain of objective phases orders a platoon to march, attack and defend, with a later enemy reaction force and civilian inject · `showcase-bridgehead`

## `BRIDGING` — Military bridging

Engineers lay, recover and blow assault and floating bridges, and units cross bridges or are stopped by rivers.

- ⚠ `PEOPLE-BRIDGE-LAY` — A bridge layer spans a river, a rule then orders squads across without wading · `tut-13-bridging`, `tut-32-blow-the-bridge`
- ⚠ `PEOPLE-BRIDGE-BLOW` — A charge drops a laid bridge span and vehicles route to another · `tut-32-blow-the-bridge`
- ⚠ `TERRAIN-BRIDGE-LAY` — An engineer vehicle lays an assault bridge over a gap and squads then cross it. · `bl-assault-crossing`, `bl-river-crossing`
- ⚠ `TERRAIN-BRIDGE-RECOVER` — An engineer recovers a laid bridge, making the river a barrier again. · `bl-recover`, `bl-river-crossing`
- ⚠ `TERRAIN-FLOATING-BRIDGE` — A floating-bridge engineer lays a long ribbon bridge that a vehicle column crosses one at a time. · `bl-floating-bridge`
- `TERRAIN-BRIDGE-DEMOLISHED` — A charge on a laid bridge drops the span, destroys what is on it and closes the crossing to later movers. · `bl-blow-the-bridge`, `bl-river-crossing`
- `TERRAIN-LAID-BRIDGE-CROSSING` — A tank and a squad drive and march over a laid bridge deck across a river. · `bl-assault-crossing`, `bl-placed-bridge`
- `TERRAIN-BRIDGE-LAY-REFUSED` — A bridge-laying order over a gap wider than the span is refused with a reason. · `bl-too-wide`
- ⚠ `TERRAIN-BRIDGE-OBJECTIVE-RULES` — Scenario rules and objectives drive follow-on orders when engineering events happen. · `bl-assault-crossing`, `bl-recover`, `bl-river-crossing`
- ⚠ `TERRAIN-ENGINEERING-ASSAULT-DEFEND` — Blue seizes a far bank and holds it against a sapper sent to blow the bridge. · `bl-river-crossing`
- `TERRAIN-OSM-BRIDGE-DECK` — An imported road bridge becomes one deck that tanks and squads cross without dropping into the river. · `te-osm-bridge`
- `TERRAIN-RIVER-BARRIER` — A river without a crossing stops vehicles and men. · `bl-placed-bridge-absent`, `bl-recover`, `bl-too-wide`
- ⚠ `TERRAIN-TANK-CROSSES-LAID-SPAN` — A tank crosses a span a bridge layer has just laid, over the deck and never in the river · `bl-tank-crosses-laid-span`

## `DESTRUCTIBLE-BUILDINGS` — Destroying buildings and walls

Bombs, shells, tank rounds, charges and rams collapse buildings, hole walls and break glass.

- `PEOPLE-RAM-BUILDING` — A tank collapses a building and drives through, while a light car is held by it · `tut-14b-tank-through-garage`
- `TERRAIN-VEHICLE-RAMS-BUILDING` — A bulldozer or tank drives through small solid buildings and collapses them, while light vehicles are held. · `sc-dozer-sheds`, `tut-114-bulldozers-and-shells`, `sc-tank-through-garage`
- `TERRAIN-BOMB-COLLAPSES-BUILDING` — An aircraft bomb collapses a building and kills the occupant. · `bd-destruction`
- `TERRAIN-SHELL-COLLAPSES-SOLID` — Artillery HE flattens small solid buildings but not ones too big for its explosive charge. · `sc-garage-shelled`, `tut-114-bulldozers-and-shells`
- `TERRAIN-TANK-ROUND-WALL-HOLE` — A tank's HE round makes a hole in a wall that opens line of sight. · `bd-destruction`
- `TERRAIN-DEMOLITION-CHARGE-BREACH` — A demolition charge blows a passage in a building wall that men then walk through, leaving no pit. · `bd-destruction`
- `TERRAIN-WINDOW-GLASS-BREAKS` — Glass window panes break from rounds fired out through them or repeatedly in through them. · `gw-fire-out`, `gw-shoot-the-window`
- `PEOPLE-WINDOW-BREAK` — Shots through a window break the pane · `audio-glass`, `tut-14-buildings-that-break`

## `GROUND-CHANGE` — Breaching, cutting and shaping the ground

Charges, dozers and wrecks open and close passages, ground is raised or ditched and buildings are edited, with routes following.

- `PEOPLE-BREACH-ROADBLOCK` — A charge destroys a barrier or wall, the navmesh rebakes and men or vehicles go through the gap · `roadblock-blast`, `player-station`, `tut-14-buildings-that-break`
- `PEOPLE-WRECK-BLOCKS` — A killed vehicle's wreck becomes an obstacle closing a gate, which a charge can reopen · `wreck-blocks-street`, `tut-98b-the-wreck-in-the-gate`
- `PEOPLE-DOZER-CUT` — A dozer cuts through a wall and men walk through the cut · `audio-dozer-breach`, `tut-30-shaping-the-ground`
- `TERRAIN-DOZER-CUTS-WALL` — A bulldozer cuts a passage through a free or fence wall that men can then use. · `tt-dozer-breach`, `va-dozer-breach-wall`
- ⚠ `PEOPLE-RAISE-GROUND` — Ground can be raised and men stand on it · `tut-30-shaping-the-ground`
- `TERRAIN-GROUND-SHAPING-HEIGHT` — Raise and lower areas carve flat terrain so men stand at the new height. · `tt-ground-shaping`
- `TERRAIN-DITCH-STOPS` — A drawn ditch stops vehicles and stops walkers who have no climb order. · `tt-ground-shaping`
- `TERRAIN-EDIT-MAKE-ENTERABLE` — A scenario edit turns a solid block into an enterable building. · `te-make-enterable`, `tut-98-editing-the-built-world`
- `TERRAIN-EDIT-REMOVE-BUILDING` — A scenario edit removes a baked building so men walk straight across its footprint. · `te-remove-building`, `tut-98-editing-the-built-world`

## `MINEFIELDS` — Minefields and mine clearing

Mines strike by weight, sides learn and mark minefields, route round them and engineers breach lanes.

- `FIRES-MINE-STRIKE` — A mine detonates once under a man or vehicle that steps on it, maiming a man without killing him or damaging a tank from below. · `mf-at-vs-vehicle`, `mf-clear-lane-and-cross`, `mf-strike-and-halt`
- `FIRES-MINE-TYPE-WEIGHT` — An anti-tank mine ignores a man on foot and only triggers under a vehicle's weight. · `mf-at-vs-vehicle`, `tut-104-mines-that-tell-man-from-vehicle`
- ⚠ `FIRES-MINE-BREACH-LANE` — A mine-clearing vehicle cuts a lane through a minefield, supported by fire, without its own mine bursts hurting anyone. · `mf-clear-lane-and-cross`, `mf-engineers-answer`
- ⚠ `PEOPLE-MINE-CLEAR-LANE` — An engineer vehicle clears a lane in a minefield and a convoy crosses inside it · `tut-12-mines-and-weather`
- `FIRES-MINE-STRIKE-DRILL` — A unit hit by a mine halts in a MineStrike drill, and men on foot back out along their own tracks. · `mf-at-vs-vehicle`, `mf-clear-lane-and-cross`, `mf-strike-and-halt`, `tut-104-mines-that-tell-man-from-vehicle`
- `FIRES-MINE-HALT-SHORT` — A squad whose march leads into a known minefield halts short of it, holds and does not enter. · `mf-engineers-answer`, `mf-no-way-round`
- ⚠ `FIRES-MINE-RECON-MARK` — An engineer traces an unknown minefield at detector pace without stepping into it and marks it for his side. · `mf-clear-lane-and-cross`, `mf-recon-and-mark`
- `FIRES-MINE-ROUTE-AROUND` — Route planning skirts a known minefield with clearance so nobody is blown up. · `mf-no-way-round`, `mf-way-round`
- `FIRES-MINE-CROSS-LANE` — Friendly troops cross a minefield through a cleared lane to their objective. · `mf-clear-lane-and-cross`, `mf-engineers-answer`, `mf-knowledge-survives`
- `FIRES-MINE-KNOWLEDGE` — A side learns which cells are suspected or known mined from blasts, probing and marking, while the other side does not share it. · `mf-clear-lane-and-cross`, `mf-knowledge-survives`, `mf-recon-and-mark`, `mf-strike-and-halt`
- `FIRES-MINE-KNOWLEDGE-PERSIST` — A side's minefield knowledge and cleared lanes survive save/load and replay. · `mf-knowledge-survives`
- ⚠ `FIRES-MINE-ENGINEER-REQUEST` — A unit stopped by a minefield requests engineers up the chain and the HQ sends a free engineer unit to breach. · `mf-clear-lane-and-cross`, `mf-engineers-answer`

## `TERRAIN-SCALE` — Large and sparse terrains

Large towns, front lines and battles load, and units cross seams between fine insets and the coarse outer terrain.

- `SEA-SPARSE-WATER-PORTAL` — A boat's single route crosses between the fine harbour inset and the coarse open sea through a water portal · `sp-boat-leaves-the-inset`, `sp-carrier-off-the-inset`, `ar-loads`, `tut-62-the-big-map` …
- `SEA-SPARSE-TERRAIN-HEIGHTS` — Units stand at the correct ground height in both fine insets and the coarse outer · `sp-two-insets-stand`
- `SEA-SPARSE-WALK-ACROSS-PORTAL` — Infantry walk from a fine inset out onto the coarse outer and back on one route · `sp-walk-out-of-the-village`, `ar-lipe-village`, `tut-62-the-big-map`, `tut-62b-out-of-the-harbour`
- ⚠ `SEA-OSM-TWO-INSETS-DRIVE` — An OSM terrain made by the wizard as a 20 m coarse area with two 1 m insets: a vehicle drives from one inset to the other across the outer (CE-5517, DESIGN_Terrain_From_OSM §15) · `osm-two-insets-drive`
- ⚠ `SEA-CROSS-BY-BRIDGE-OUTER` — A vehicle plans across the coarse outer terrain and crosses a river by its bridge · `sp-cross-country-bridge`, `tut-62-the-big-map`, `tut-62b-out-of-the-harbour`
- `SEA-SPARSE-COVER-OUTER` — A man takes cover behind terrain on the coarse outer ground · `sp-cover-out-there`, `tut-62-the-big-map`, `tut-62b-out-of-the-harbour`
- `PEOPLE-TOWN-LOADS` — A large hand-planned town terrain loads and units stand on it · `town-loads`
- ⚠ `FRONT-TERRAIN-LOAD-TRENCHES` — A large front-line terrain loads with carved trenches and ditches and a squad spawns on it · `front-line-terrain`, `front-line-terrain-short`
- ⚠ `PEOPLE-BIG-BATTLE` — A large combined-arms battle loads and runs with civilians, drones and fire on both sides · `city-battle`, `stechovice-battle`
- `TERRAIN-BIG-SPARSE-LAND-PLANS` — A 40 km sparse land with town insets loads in budget and a vehicle plans 6 km across it by the one bridge in seconds · `sp-big-land-town-to-town`
- `TERRAIN-BIG-SPARSE-SEA-PLANS` — A 40 km sparse sea with insets loads in budget and a boat plans to open sea and round an island in seconds · `sp-big-sea-loads-and-sails`, `ar-loads`

## `DRONE-COURSE` — Drone operator training course

A drone course inserts its kit, draws faults, scores route, landing and fault reactions, and shows a debrief.

- `TRAINING-DRONE-MEASURES` — Drone measures score landing accuracy, battery margin and only natural link losses, excluding injected faults. · `dt-battery-margin-na`, `dt-landing-accuracy`, `dt-link-losses-natural`
- `TRAINING-DRONE-REACTION` — A drone operator's reaction to a fault is scored met or missed. · `dt-reaction-met`, `dt-reaction-missed`
- `TRAINING-DRONE-COURSE` — A drone course inserts its own kit at any site, links the station, scores the route and landing, and cleans up. · `dt-course-kit`, `dt-course-kit-moved`, `dt-course-kit-stop`
- `TRAINING-DRONE-INPUT-KIND` — The attempt records whether it was flown with keyboard or gamepad. · `dt-controls-keyboard`, `tr-drone-basic-t`, `tr-drone-emergency-t`, `tr-drone-route-t`
- `TRAINING-DRONE-DEBRIEF` — The drone debrief shows fault verdicts, measures, flown path and run variant. · `dt-debrief`
- ⚠ `TRAINING-DRONE-REPEAT` — Repeat-same replays the same drawn drone faults at the same delays. · `dt-repeat-same`
- `TRAINING-DRONE-PLAN-STEPS` — Drone plan steps record attempts and stay locked until prerequisites and stick input are met. · `tr-drone-basic-q`, `tr-drone-basic-t`, `tr-drone-emergency-q`, `tr-drone-emergency-t` …
- `TRAINING-VARIANT-DRAW` — A scenario run variant draws which fault triggers fire and when, while the authored variant keeps all at their lower bounds. · `dt-variant-only-faults`, `dt-variant-pick`, `dt-variant-zero`

## `EPISODES-EVALUATION` — Per-trainee course attempts and verdicts

Courses run as episodes inside a scenario, giving each trainee their own fair attempt and live evaluation.

- `TRAINING-EPISODE-LIFECYCLE` — An episode (course) is started and stopped inside a running scenario, removing its entities or keeping them. · `tr-episode-course`, `tr-episode-keep`, `tr-episode-lane-reset`, `tut-75-episodes-and-attempts`
- `TRAINING-EPISODE-ATTEMPT` — Each course on a site makes its own attempt with an episode run id and recording window. · `tr-episode-site-two-courses`, `tr-run-ids`, `tut-75-episodes-and-attempts`
- `TRAINING-EPISODE-VERDICT-SCOPE` — Each trainee gets their own verdict, and a course judges only trainees on its own site. · `tr-episode-scoped`, `tr-episode-verdict-per-trainee`, `tut-49-fair-judging`
- `TRAINING-EPISODE-JOIN-LEAVE` — Late join, mid-course check-out and re-check-in are judged fairly (not-observed or aborted, new attempt). · `tr-episode-checkout-mid`, `tr-episode-late-join`, `tr-episode-recheckin`, `tr-episode-stop-at-join` …
- `TRAINING-SCENARIO-LATE-TRAINEE` — A trainee joining a scenario exercise late still gets their own evaluation. · `tr-scenario-two-trainees-late`, `tut-75b-the-late-trainee`
- `TRAINING-EPISODE-DEATH` — A trainee's death either continues the same attempt after respawn or fails it at once. · `tr-episode-death-continue`, `tr-episode-death-fail`, `tut-49-fair-judging`
- `TRAINING-EPISODE-REVIEW` — Reviewing during a course neither aborts nor duplicates the attempt. · `tr-episode-seek`, `tut-75-episodes-and-attempts`
- `GROUND-TRAIN-COURSE-PER-MEMBER` — Evaluation macros create one independent objective course per trainee · `test-macro-two-courses`
- `TRAINING-HUD-INDICATORS` — A trainee sees live evaluation bars on the HUD, including over a device view. · `tr-nav-hud`, `dt-osd-bars`

## `FIRE-CONTROL-COURSE` — Vehicle fire-control course

A cabin gunner engages course targets from a weapon station, scored for leads, exposures, no-fire and procedure.

- `TRAINING-FC-CONSOLE-FIRE` — A cabin gunner lays a remote weapon station and hits parked trucks and window targets with auto bursts. · `fc-debrief-c6`, `fc-static`, `fc-windows`, `tut-108-the-fire-control-course`
- `TRAINING-FC-MOVERS` — A gunner must lead a crossing vehicle, and tracking error is measured. · `fc-movers`, `fc-tracking-record`, `tut-108-the-fire-control-course`
- `TRAINING-FC-COURSE-TARGETS` — A fire-control course inserts its targets and tracks a figure row for each. · `fc-course-smoke-l1`, `fc-course-smoke-l2`, `fc-course-smoke-l3`, `tut-40-fire-control-course`
- `TRAINING-FC-EXPOSURE` — Windows of visibility of a target passing behind cover are recorded, and whether they were used. · `fc-console-exposure-record`, `fc-exposure-record`, `fc-fleeting`
- `TRAINING-FC-NOFIRE` — Hitting a neutral vehicle counts as a no-fire violation and fails the course. · `fc-nofire`, `fc-nofire-record`, `tut-108-the-fire-control-course`
- `TRAINING-FC-PROCEDURE` — The console refuses arming during self-test and the procedure-order error is scored. · `fc-procedure`, `fc-procedure-record`, `tut-40-fire-control-course`
- `TRAINING-FC-VEHICLE-RECORD` — A rifle round at a vehicle is recorded as a figure hit or a miss on its hull plane. · `fc-nofire-record`, `fc-vehicle-record`

## `MARKSMANSHIP-COURSES` — Marksmanship courses

Courses raise targets, grade GO or NO-GO, cover positions, movers, engagement and stress, isolated per lane.

- `TRAINING-COURSE-RUN` — A marksmanship course raises targets, ends itself and records one GO or NO-GO attempt. · `mk-qualification`, `mk-qualification-nogo`, `mk-field-fire`, `tut-58-running-a-course` …
- `TRAINING-COURSE-CHECKS` — Graded checks pass or fail on group size and unlock the next level. · `mk-basic-check`, `mk-basic-check-nogo`, `tut-38-rifle-range`
- `TRAINING-COURSE-ENGAGE` — An engagement or shoot/no-shoot course with advancing enemies and civilians computes hit ratios and fails on a civilian hit. · `mk-advanced-check`, `mk-advanced-check-nogo`, `mk-engage-civilian-hit`, `mk-engage-patrol` …
- `TRAINING-COURSE-STRESS` — A stress course with running and reloading records heart rate and muzzle safety. · `mk-combat-check`, `mk-combat-check-nogo`, `mk-stress`, `tut-58-running-a-course`
- `TRAINING-COURSE-ISOLATION` — Courses swapped on one lane or run on two lanes count only their own shots. · `mk-course-swap`, `mk-two-lanes`
- `TRAINING-COURSE-POSITIONS` — A trainee fires prone, kneeling and standing on cue and each shot records the stance. · `mk-positions`, `tut-58-running-a-course`
- `TRAINING-COURSE-MOVERS` — Hitting moving targets needs lead, and misses are recorded ahead or behind. · `mk-advanced-check`, `mk-movers`, `tut-58-running-a-course`
- `TRAINING-LANE-RESET` — Between courses the trainee is returned to the lane point and standing. · `tr-episode-lane-reset`

## `SHOT-SCORING` — Shot recording and target scoring

Every round is recorded and scored on faces, figures and pop-up targets, with marksmanship measures.

- `TRAINING-SHOT-RECORD` — Every aimed round is recorded with its trace, place on the face or miss. · `mk-shot-record`, `mk-shot-record-review`, `mk-sway`, `tut-38-rifle-range`
- `TRAINING-SHOT-REVIEW` — Shot records are identical when the run is reviewed. · `mk-popup-review`, `mk-shot-record-review`
- `TRAINING-FIGURE-ZONES` — Rounds at a human figure are scored by body zone, and near misses are attributed to the man. · `mk-engage-record`, `tut-76-scoring-the-shot`
- `TRAINING-FACE-ZONES` — Printed scoring faces are scored by ring or zone to the bullet edge. · `mk-face-zones`, `tut-76-scoring-the-shot`
- `TRAINING-POPUP-TARGET` — Pop-up targets rise on schedule, fall when hit, cannot be hit while down and time the reaction. · `mk-popup`, `mk-popup-review`, `tut-76b-pop-up-targets`
- `TRAINING-MEASURES` — Marksmanship measures compute score, group size and mean-point bias. · `mk-basic-check`, `mk-measures`, `mk-grouping-25`, `mk-kd-100` …
- `TRAINING-GIZMO-TRAINEE-HIDDEN` — Aimed-shot markers are hidden from a live trainee and shown in review. · `mk-gizmo-visibility`
- `TRAINING-TARGETS-PLACE` — Shooting-range targets can be placed through the Add Entity gallery. · `mk-targets-placed`

## `STATION-UI-DEBRIEF` — Trainee station screens and debrief

A trainee logs in, starts a step, and reviews a marksmanship or fire-control debrief and replay.

- `TRAINING-UI-LOGIN` — A trainee logs in, starts a step through the station screens, and logs out; a wrong PIN is refused. · `tr-start-self-training`, `tr-station-screens`, `tr-station-screens-bad-pin`, `tut-109-the-trainees-station`
- `TRAINING-UI-WATCH-REPLAY` — From a debrief a trainee replays the run, or seeks to one shot, and returns. · `tr-mk-engage-watch`, `tr-mk-watch-replay`, `tr-watch-replay`, `tut-109-the-trainees-station`
- `TRAINING-UI-DEBRIEF-MK` — The marksmanship debrief shows targets, holes, per-figure marks and indicators. · `tr-mk-debrief`, `tr-mk-debrief-holes`, `tr-mk-engage-debrief`, `tr-station-episode-step` …
- `TRAINING-UI-DEBRIEF-FC` — The fire-control debrief opens with the run's rounds and hits. · `fc-debrief-c6`, `tut-108-the-fire-control-course`
- `TRAINING-UI-EPISODE-STEP` — A course step chosen on the station runs as an episode and saves exactly one attempt at debrief close. · `tr-mk-watch-replay`, `tr-station-episode-step`, `tut-109-the-trainees-station`

## `TRAINEE-CHECK-IN` — A trainee checks in at a station

Trainees check in and out, get their role, kit and replica, take over units, and conflicts and retries are refused safely.

- `TRAINING-CHECKIN-SPAWN` — A checked-in trainee is spawned at the role's spawn point, stamped as that trainee, with his bound equipment. · `tr-checkin-spawn`, `tr-checkin-two-sites`, `tr-device-equip-at-spawn`, `tr-replica-weapon-spawn`
- `TRAINING-CHECKIN-REFUSE` — The deploy server refuses a trainee who is not checked in, or whose exercise has ended, and makes no man. · `tr-checkin-after-end`, `tr-checkin-unauthenticated`, `tut-77-check-in-refused-and-retried`
- `TRAINING-CHECKIN-CONFLICT` — A spawn point already taken refuses a second trainee without disturbing the first, and two trainees on two lanes get their own points. · `tr-checkin-point-taken`, `tr-checkin-two-sites`, `tut-46-trainee-check-in`
- `TRAINING-CHECKIN-REPLICA` — A replica that is busy, out of service or not yet heard cannot be held at check-in. · `tr-checkin-replica-busy`, `tr-checkin-replica-inactive`, `tr-checkin-unseen-replica`, `tut-46-trainee-check-in`
- `TRAINING-CHECKIN-ROLE-KIT` — A check-in gets the chosen kit of an authored role, and a missing or unsuitable kit is refused. · `tr-checkin-authored-role`, `tr-checkin-no-kit`, `tut-46-trainee-check-in`
- `TRAINING-CHECKIN-RETRY` — A repeated deploy request with the same id never makes a second man. · `tr-checkin-retry`, `tut-77-check-in-refused-and-retried`
- `TRAINING-CHECKOUT-TEARDOWN` — Check-out or a lost station despawns what was made for the trainee and frees his replica. · `tr-cabin-last-out`, `tr-checkout-despawn`, `tr-station-lost`, `tut-46-trainee-check-in`
- `TRAINING-GAME-LEAVE` — A game (non-training) player leaving keeps their man alive and hands it back to the AI. · `tr-game-leave-unchanged`
- ⚠ `PEOPLE-PLAYER-SEATS` — Playable units run as AI until a player joins; a player range with vehicles and a welcome message · `player-station`
- `PEOPLE-TWO-STATIONS` — Two trainee stations possess different units at once without taking each other's · `sr-two-stations`, `tut-77b-two-stations`
- `TRAINING-HARNESS` — A test can drive the training service with a fresh data tree and a settable clock. · `tr-harness-smoke`
- `TRAINING-ATTEMPT-SPOOL` — An attempt made while the training service is down is delivered once when it returns. · `tr-nav-spool`

## `TRAINING-PLANS` — Training plans, progression and navigation exercises

Plans unlock steps on GO and gate retries, and navigation attempts pass only through checkpoints in order.

- `TRAINING-PLAN-PUBLISH` — An admin drafts, validates and publishes training plans and an instructor releases steps. · `tr-plan-publish`, `tut-39-training-plan-operations`
- `TRAINING-PLAN-UNLOCK` — A GO earns a level and unlocks the next steps of a training plan. · `tr-mk-plan-unlock`, `tr-nav-level-unlock`, `tr-nav-level2-go`, `tut-39-training-plan-operations`
- `TRAINING-PLAN-GATE` — After a failed rehearsal, a cool-down and owed training runs block a retry. · `tr-mk-plan-nogo-cooldown`, `tr-mk-plan-retraining`, `tr-nav-nogo-cooldown`, `tr-nav-retraining-gate` …
- `TRAINING-PLAN-ADVICE` — The plan recommends steps, fades proficiency over time and can force the recommendation. · `tr-nav-guided`, `tr-nav-proficiency-fade`, `tut-110-land-navigation-training`
- `TRAINING-NAV-CHECKPOINTS` — A navigation step is GO only when all checkpoints are reached in order within the limit. · `tr-nav-early-checkpoint`, `tr-nav-go`, `tr-nav-level2-go`, `tr-nav-order` …
- `TRAINING-NAV-FORBIDDEN` — Entering a forbidden area fails the navigation attempt. · `tr-nav-forbidden-area`, `tr-nav-level2-go`, `tut-110-land-navigation-training`, `tut-110b-the-forbidden-area`
- `TRAINING-NAV-GIVE-UP` — Giving up records an aborted attempt that unlocks nothing. · `tr-nav-give-up`, `tut-110-land-navigation-training`

## `BOAT-BOARDING` — Boarding, leaving and landing from boats

Troops and vehicles board and leave boats and ships over quays, ramps and sides, and land ashore in amphibious raids.

- ⚠ `SEA-SHIP-LOADS-AT-QUAY` — Troops board a ship from a quay over a ramp and sail away with it · `os-carrier-loads`, `os-carrier-sails`
- `SEA-BOARD-BOAT-FROM-BEACH` — Soldiers wade and swim out to a boat and climb over its side · `nv-board-speedboat`, `tut-50-boarding-by-sea`
- `SEA-JET-SKI-RIDE` — A soldier swims to a jet ski, takes its driver's seat and rides it to a point (CE-3899) · `nv-jet-ski-ride`, `nv-jet-ski-carves`, `nv-jet-ski-carve-g`, `tut-116-craft-at-sea`
- ⚠ `SEA-TANKER-HOLDS-COURSE` — A 322 m crude tanker works up to its service speed and holds a straight course on the open sea (CE-3908) · `nv-tanker-holds-course`, `tut-116-craft-at-sea`
- `SEA-PATROL-BOAT-ENGAGES` — An 18 m patrol boat runs a leg at 30 kn, then its 12.7 mm bow turret engages a hostile boat (CE-3908) · `nv-patrol-boat-engages`, `tut-116-craft-at-sea`
- `SEA-BOARD-CRAFT-OVER-RAMP` — Soldiers walk up a landing craft's ramp, taking seats or standing on the deck when seats are full · `nv-board-and-stand`, `tut-50-boarding-by-sea`
- `SEA-LEAVE-BOAT-OVER-SIDE` — Seated soldiers leave a boat over the side and get ashore, wading in shallows and swimming in deep water · `nv-speedboat-to-beach`, `nv-wade-ashore`
- `SEA-DISEMBARK-OVER-RAMP` — A landing craft lowers its ramp and troops walk off the bow onto the beach, not before the ramp is down · `nv-landing-craft-beach-standing`, `nv-landing-craft-seated`, `ar-beach-landing`, `tut-50-boarding-by-sea`
- `SEA-VEHICLE-OFF-LANDING-CRAFT` — A vehicle rides in a landing craft's well and drives down the ramp ashore · `nv-landing-craft-jeep`, `am-ship-to-beach`, `nv-ferry-jeep-drives-off`, `tut-50-boarding-by-sea`
- `SEA-BOARD-FROM-WATER` — A swimmer gets back aboard by swimming round the hull and climbing the lowered ramp · `nv-board-from-deep-water`, `nv-man-overboard`, `nv-swim-round-the-hull`, `tut-81-swimmers` …
- ⚠ `SEA-BOAT-BEACHING` — A landing craft beaches, holds on the shore and backs off again · `nav-beach`, `sr-raid-opposed`, `sr-ship-raid-quiet`, `sp-carrier-off-the-inset` …
- ⚠ `SEA-AMPHIBIOUS-RAID` — A platoon asks its ship for lift, the ship launches RHIBs with the stowed squads, and they land dry and hold offshore · `sr-raid-opposed`, `sr-ship-raid-quiet`, `tut-66-amphibious-raid`
- ⚠ `SEA-LANDING-FIRES` — A gunboat covers a landing and shifts its fire off the beach as the boats close · `sr-raid-opposed`, `tut-66-amphibious-raid`
- `SEA-VEHICLE-DRIVES-ABOARD-FERRY` — A vehicle lines up with a beached ferry's ramp, waits for it to come down and drives onto the car deck · `nv-ferry-jeep-drives-on`, `nv-ferry-jeep-round-trip`, `tut-80-life-aboard`, `tut-80b-car-ferry` …
- `SEA-GANGWAY-BOARD-AND-LEAVE` — Men walk up a ship's gangway to stand on her deck, and down it ashore; the gangway comes up before she sails · `gw-gangway-boards`, `gw-ashore-again`, `tut-55-harbour-attack`

## `CONVOYS-TRAFFIC` — Convoys and road traffic

Convoys keep column through live traffic, handle blocked roads, red lights, wall-closed lanes and IED ambushes.

- `GROUND-CONVOY-COLUMN` — A road convoy follows its lead on our own route without splitting, joining and leaving the road and holding its lane · `cv-ambush`, `cv-mode-1-to-2`, `cv-offroad-join-leave`, `tut-35-traffic-and-the-convoy`
- `GROUND-CONVOY-SUMO-MODE` — A convoy lead handed to live SUMO traffic hands back to own routing when leaving the network · `cv-blocked-road`, `cv-mode-1-to-2`, `cv-no-cut-in`, `cv-red-lights` …
- `GROUND-CONVOY-TRAFFIC-GAPS` — Traffic cannot cut into a convoy's gaps · `cv-no-cut-in`, `tut-35-traffic-and-the-convoy`
- `GROUND-CONVOY-BLOCKED-ROAD` — A convoy stops behind a breakdown, waits as one and moves on once it is cleared · `cv-blocked-road`, `tut-35-traffic-and-the-convoy`
- `GROUND-CONVOY-PRIORITY-RED` — A priority convoy passes a red light together · `cv-red-lights`, `tut-35-traffic-and-the-convoy`
- `GROUND-CONVOY-AMBUSH-IED` — A convoy hit by a triggered IED pushes through the kill zone and resumes its route · `cv-ambush`, `uc-convoy-hit`, `uc-convoy-hit-ifv`, `uc-urban-battle`
- ⚠ `GROUND-CONVOY-URBAN-BATTLE` — A combined-arms convoy ambush runs end to end with mortar, air support and HQ support command · `uc-urban-battle`
- `TERRAIN-SUMO-TRAFFIC-WALL-REOPEN` — A wall closes road lanes to SUMO-driven traffic and cutting it re-opens the lane. · `va-dozer-breach-wall`

## `CREW-CABIN` — A crew trains in a shared vehicle cabin

Trainees check into cabin seats, drive the vehicle and work their own seat devices with shared views.

- `TRAINING-CABIN-SEAT-ISOLATION` — Each cabin position can operate only its own seat device. · `tr-cabin-driver-alone`, `tr-cabin-only-driver-drives`, `tr-cabin-only-gunner-lases`, `tut-48-the-crew-cabin`
- `TRAINING-CABIN-DESIGNATE` — A cabin gunner aims and lases with the vehicle laser designator. · `tr-cabin-ltd-marks`, `tr-cabin-only-gunner-lases`, `tut-48-the-crew-cabin`
- `TRAINING-CABIN-SLEW` — A cabin sight slews in its mount by aim or handles independently of the hull and turns with it when left still. · `tr-cabin-ltd-slew`
- `TRAINING-CABIN-DISPLAYS` — Cabin stations show a shared hull view and each crew member's own device view. · `tr-cabin-own-monitor`, `tr-cabin-replay`, `tr-cabin-shared-view`, `tut-48-the-crew-cabin`
- `TRAINING-CABIN-CREW` — Trainees checking into cabin positions are seated in one shared cabin vehicle and operate their seat devices without being possessed. · `tr-cabin-checkin`, `tr-cabin-second-finds-vehicle`, `tut-48-the-crew-cabin`
- `TRAINING-CABIN-LEAVE` — The cabin vehicle stays while anyone remains and is removed when the last trainee checks out. · `tr-cabin-checkout-one`, `tr-cabin-last-out`
- `TRAINING-CABIN-DRIVE` — A trainee drives, steers, brakes and reverses the cabin vehicle from the driver controls. · `tr-cabin-drive`, `tr-cabin-driver-alone`, `tr-cabin-reverse`, `tut-48-the-crew-cabin`
- `TRAINING-CABIN-REPLAY` — A recorded cabin drive replays identically with the derived shared view following the hull. · `tr-cabin-replay`
- `TRAINING-STATION-POSSESS-VEHICLE` — A game station can possess a plain vehicle and drive it directly. · `tr-cabin-fps-contrast`
- `DEVICES-VEHICLE-STATION` — A device pre-mounted in a vehicle's device station is operated by the crewman in the seat that owns it. · `dv-vehicle-station`

## `MOVING-PLATFORMS` — Riding moving decks, lifts and trains

Men stand, walk and go below on moving ships and ride lifts and trains as moving rooms.

- `SEA-RIDE-STANDING-ON-DECK` — Men standing on a moving ship or boat are carried with it and stay dry · `nv-board-and-stand`, `nv-carrier-deck`, `nv-deck-ride`, `tut-50-boarding-by-sea`
- `SEA-WALK-ON-MOVING-DECK` — Men walk round obstacles to another place on a deck that is turning or under way · `gb-deck-walk`, `nv-carrier-deck`
- `SEA-SHIP-INTERIOR` — Men go through a door and down a stair into a ship's cabin while it sails · `nv-ship-decks`, `tut-80-life-aboard`, `tut-80b-car-ferry`, `tut-80c-the-lift`
- `SEA-SMOKE-ON-MOVING-SHIP` — A smoke cloud thrown inside a ship moves with the ship · `nv-ship-smoke`, `tut-80-life-aboard`, `tut-80b-car-ferry`, `tut-80c-the-lift`
- `PEOPLE-LIFT-TRAIN` — Men ride a lift and coupled train cars as moving rooms · `tut-17-moving-rooms`
- `TERRAIN-LIFT-RIDE` — A man takes a lift to an upper floor: calls it, boards, rides and walks out. · `mb-lift-ride`
- `TERRAIN-LIFT-DOOR-SAFETY` — A lift does not move while someone stands in its landing doorway. · `mb-lift-safety`, `tut-80-life-aboard`, `tut-80b-car-ferry`, `tut-80c-the-lift`
- `TERRAIN-TRAIN-RIDE` — Men ride a two-car train through a tunnel, walk between cars and get off at the other station. · `mb-train`
- `SEA-VEHICLE-RIDES-SAILING-FERRY` — A vehicle parked on a ferry's car deck rides with it as it backs off the beach and sails, never sliding · `nv-ferry-jeep-round-trip`, `tut-80-life-aboard`, `tut-80b-car-ferry`, `tut-80c-the-lift`

## `TANK-TACTICS` — Armoured fighting tactics

Tanks and gun trucks fight hull-down, peek and shoot-and-scoot, and pop smoke when targeted.

- ⚠ `GROUND-VEH-HILL-ATTACK` — A tank platoon attacks in alternating pairs from hull-down or baseline positions, firing and reversing back to new slots · `ua-hill-attack`
- `GROUND-VEH-PEEK-FIRE` — A tank ranks the anti-tank threat first and fights by peeking between hide and firing points · `ua-tank-corner`
- `GROUND-VEH-SHOOT-SCOOT` — Gun trucks edge out from cover, fire at long range and scoot back · `ua-technical-scoot`
- `GROUND-VEH-POP-SMOKE` — A tank hit by a missile launch pops smoke and backs out of sight · `va-pop-smoke`
- `PEOPLE-SMOKE-SCREEN` — A tank under missile attack pops smoke and backs out of sight · `tut-24b-pop-smoke`
- ⚠ `PEOPLE-HULL-DOWN` — A tank platoon attacks from hull-down, cresting to fire and reversing · `hill-attack`
- `PEOPLE-SHOOT-AND-SCOOT` — An anti-tank vehicle fires from a hide and pulls back, not exposing itself in the open · `tut-5-vehicle-duel`

## `VEHICLE-PASSENGERS` — Riding in buses and carriers

Troops board, ride, fire from and dismount buses and APCs, and react when the vehicle is under fire.

- `GROUND-BUS-BOARD-RIDE` — Soldiers board a bus through its doors and ride seated or standing in their own places · `bus-firefight-moving`, `bus-ride`, `tut-83-the-bus`, `tut-83b-under-fire` …
- `GROUND-BUS-STAND-DISEMBARK` — Passengers stand up, walk the aisle, leave through doors or sit down again · `bus-stand-and-sit`, `tut-83-the-bus`, `tut-83b-under-fire`, `tut-83c-on-the-move`
- `GROUND-BUS-UNDER-FIRE` — Passengers under fire drop to the floor and leave on the side away from the gun · `bus-under-fire`, `tut-83-the-bus`, `tut-83b-under-fire`, `tut-83c-on-the-move`
- `GROUND-BUS-FIRE-FROM-MOVING` — Men fire out of a moving bus and incoming rounds damage its hull and reach occupants · `bus-firefight-moving`, `tut-83-the-bus`, `tut-83b-under-fire`, `tut-83c-on-the-move`
- `GROUND-BUS-WINDOWS` — A round breaks only the window pane it hits · `bus-window-shot`
- `GROUND-SQUAD-BOARDS-ONE` — A squad boards one vehicle: an empty one's driver and gunner seats are taken by its men, a crewed one keeps its crew · `hv-squad-boards-one`
- `GROUND-SQUAD-APC-REAR` — A squad mounts and dismounts an APC at its rear: round the hull, over the ramp or through the doors one at a time · `hv-squad-rear-ramp`
- `GROUND-CREW-DOORS` — Men get in and out of a vehicle through its doors or over its ramp, each by himself; nobody appears in a seat or beside it · `hv-hmmwv-doors`, `lc-army-doors`
- `FOOT-ROUND-PARKED-VEHICLES` — People on foot walk round a vehicle that stands and a landed aircraft, never through it · `wk-round-parked-cars`, `lc-showcase-air-ambulance`
- `GROUND-CONVOY-DISMOUNT` — Troops in a halted carrier dismount through its ramp and fight · `uc-convoy-hit`, `uc-urban-battle`
- `PEOPLE-APC-DROPOFF` — An APC carries a squad, drops it, the squad takes its objective and the APC withdraws · `tut-8a-apc-dropoff`

## `BOAT-COMBAT` — Fighting from and between boats

Gunboats manoeuvre and make firing passes, gunners respect mount arcs and men fight from moving decks and well decks.

- `BOAT-GUNNER-OBEYS-VEHICLE-RULE` — A crewman follows the fire rule set on the vehicle he mans; his own order wins over it · `gb-gunner-holds-fire`
- `SEA-BOAT-DUEL` — A gunboat manoeuvres in a fight to keep its guns bearing and stay out of the enemy's arc, never stopping · `gb-duel`, `gb-duel-vs-rhib`, `tut-67-gunboat-fight`, `tut-67b-gun-run` …
- `SEA-BOAT-DAMAGED-WITHDRAWS` — A badly damaged boat turns away from the fight · `gb-duel`, `tut-67-gunboat-fight`, `tut-67b-gun-run`, `tut-67c-deck-rifles`
- `SEA-GUNBOAT-FIRING-PASSES` — A gunboat with no stand-off line of sight makes repeated firing passes past a hidden target · `sr-gun-run`, `tut-67-gunboat-fight`, `tut-67b-gun-run`, `tut-67c-deck-rifles`
- ⚠ `SEA-GUNBOAT-DRIVE-THROUGH` — A boat ambushed in a river returns fire and drives through without stopping · `sr-river-ambush`
- `SEA-BOAT-GUNS-ARCS` — A boat's gunners each pick a target within their mount's arc and never fire on their own boat · `gb-deck-rifles`, `gb-duel`, `gb-duel-vs-rhib`, `gb-two-guns-two-targets` …
- `SEA-FIRE-FROM-MOVING-DECK` — Riflemen on a fast moving deck engage an enemy without hitting their own boat · `gb-deck-rifles`, `tut-67-gunboat-fight`, `tut-67b-gun-run`, `tut-67c-deck-rifles`
- `SEA-FIRE-INTO-WELL` — Men standing in an open well deck fight over its sides and are fired on, their own craft not blocking them · `nv-lcm-he-hole`, `nv-well-firefight`, `tut-67-gunboat-fight`, `tut-67b-gun-run` …
- `SEA-DECK-COVER` — A sailor under fire takes cover behind the deckhouse on a sailing ship · `nv-deck-cover`

## `SUBMARINES` — Submarines

A submarine dives and hides, looks round, surfaces, and puts soldiers ashore in rubber boats.

- ⚠ `SEA-SUBMARINE-DIVES-AND-HIDES` — A submarine dives when it sees an enemy, is hidden by the water, looks round at periscope depth and surfaces when the enemy has gone · `us-dive-and-hide`, `ar-sub-refuses-the-reef`, `tut-65-the-submarine`, `tut-65b-dive-and-hide`
- ⚠ `SEA-SUBMARINE-LANDS-A-SQUAD` — A surfaced submarine puts a squad ashore in rubber boats created beside it, and never while it is dived · `us-land-the-team`, `us-raid-ashore`, `tut-65-the-submarine`, `tut-65b-dive-and-hide`
- ⚠ `SEA-SUBMARINE-RAID` — A squad landed from a submarine at night goes inland and attacks a guard post · `us-raid-ashore`, `tut-65-the-submarine`, `tut-65b-dive-and-hide`

## `WATER-NAVIGATION` — Boats and ships navigating

Boats run rivers and harbours, ships take open-sea routes, avoid each other, dock at berths and back out.

- `SEA-BOAT-PLANS-WATER-ROUTE` — A boat plans a water route round land and through narrow connected water instead of steering straight · `nav-around-island`, `nav-sea-to-lake`, `nav-ship-too-deep`, `os-carrier-round-the-shoal` …
- `SEA-BOAT-RIVER-NAVIGATION` — A boat runs a bending river and estuary without grounding, across reaches at different water levels · `nav-river-bends`, `nav-river-to-reservoir`, `nav-sea-to-lake`, `sr-river-ambush` …
- `SEA-BOAT-PASSES-BRIDGE-PIER` — A boat passes under a bridge and steers round its mid-river pier · `br-boat-under-bridge`, `tut-51-boats-find-their-way`, `tut-51b-under-the-bridge`
- `SEA-BOAT-UNREACHABLE` — A boat ordered to unconnected water reports the move unreachable and stays put · `nav-unreachable`, `tut-91b-no-way-by-water`
- `SEA-BOAT-CONVOY` — Boats sail a river in column, the leader first, without ramming or grounding · `sr-river-transit`, `tut-51-boats-find-their-way`, `tut-51b-under-the-bridge`
- ⚠ `SEA-SHIP-OPEN-SEA-ROUTE` — A deep-draught ship takes an open-water route round islands and shoals · `os-carrier-round-the-shoal`, `sp-deep-hull-round-the-island`, `ar-sub-refuses-the-reef`, `tut-79-ships-at-sea` …
- `SEA-SHIP-DOCKS-AT-QUAY` — A ship sails a dredged approach and moors at an exact berth and heading · `os-carrier-backs-out`, `os-carrier-docks`, `os-carrier-loads`, `os-carrier-sails` …
- ⚠ `SEA-SHIP-BACKS-OUT` — A moored ship releases after a timed hold, backs straight out and sails on · `os-carrier-backs-out`, `os-carrier-sails`, `tut-79-ships-at-sea`, `tut-79b-stern-to-the-quay` …
- ⚠ `SEA-SHIPS-AVOID-EACH-OTHER` — Two ships on crossing courses give way so their hulls never overlap · `os-ships-cross`, `tut-79-ships-at-sea`, `tut-79b-stern-to-the-quay`, `tut-79c-out-of-the-berth`
- ⚠ `SEA-SHIP-BERTHS-ASTERN` — A large ship swings on the spot and berths stern-first at a quay, then leaves ahead · `os-cinderella-berths-astern`, `tut-79-ships-at-sea`, `tut-79b-stern-to-the-quay`, `tut-79c-out-of-the-berth`
- `SEA-USV-CREWLESS-SAIL` — A sea drone with nobody aboard (Magura V5 / V5 carrier / V7) sails an ordered point and stops there without grounding · `usv-boats-sail`, `tut-28-sea-drones`
- `SEA-USV-PLANS-WAIT` — Crewless boats coordinate by mission plans that wait for each other's legs · `usv-plans-wait`, `tut-55-harbour-attack`

## `LIVING-CITY` — Living City — the town, its emergency services and incidents

Stations, emergency vehicles and helicopters, door kinds, car parks and underground garages, beacon and siren, population areas (S1); and the emergency services at an incident (S3–S5): attack macros, civilians after a blast, the dispatch HQ, the emergency run, the police cordon and patrols, medics with triage, stretcher, ambulance and hospital, the fire service with rescue first, police / news / air-ambulance helicopters and the witnesses who call it in. Terrain living-town.

- `CITY-DOOR-KINDS` — Single, double and garage doors open and close on an operator's command · `lc-door-kinds`, `tut-117-doors-garages-and-ramps`
- `CITY-VEHICLE-RAMP` — A vehicle drives a car park's ramp to the upper deck · `lc-carpark-ramp`, `tut-117-doors-garages-and-ramps`
- `CITY-UNDERGROUND-GARAGE` — A vehicle drives out of an underground garage up its ramp · `lc-underground`, `tut-117-doors-garages-and-ramps`
- `CITY-SERVICE-TYPES` — Stations, ambulance, news van and the three civil helicopters exist and travel · `lc-new-types`
- `CITY-BEACON-SIREN` — A crew switches the beacon on; a priority drive lights it and sounds the siren · `lc-beacon`
- `CITY-ROOF-LANDING` — A helicopter lands on a building's flat roof and lifts off again · `lc-roof-landing`
- `CITY-POPULATION` — A population area fills an outline with civilians who stay inside it · `lc-population`
- `CITY-STATION-LAUNCH-RECOVER` — A station launches an ambulance with its crew; back at its bay it goes into the stock and the bay door shuts · `lc-station-launch`
- `CITY-STATION-PAD-AIRCRAFT` — A station launches its aircraft from the roof pad and takes it back when it has landed there · `lc-station-heli-launch`
- `CITY-ATTACK-MACROS` — An attack macro (car ram then blast, bomb, car bomb) placed anywhere hurts people where it goes off and calls the dispatch HQ (Casevac and Police) · `ir-ram-then-blast`, `ir-bomb-macros`
- `INSTRUCTOR-INJECTS` — The instructor inserts an incident macro into the running exercise from the Game master (or POST /incidents/insert); it plays its own story · `ii-instructor-car-bomb`
- `CITY-BLAST-CIVILIANS` — Civilians after a blast hear it, drop flat, one in five freezes, the rest run 60 m clear and then take shelter away from it; the walking wounded walk to the collection point · `ir-blast-civilians`
- ⚠ `CITY-BLAST-FIRE` — A bomb sets alight the burnable rooms within its ignition reach and the fire spreads through the house; the fire commander sends the engine to its stand and the crews put the fire out room by room · `ir-blast-fire`, `ir-fire-response`
- ⚠ `CITY-DISPATCH-HQ` — A dispatch HQ (one macro) takes the town's stations under it and answers an emergency call: the nearest station launches an ambulance or a police car, which drives to the scene with beacon and siren; it keeps one incident picture (casualties, the lead) and moves it from Called to Working by reports and SOP timeouts, the police taking the lead · `ir-dispatch`, `ir-command-handover`, `ir-two-incidents`
- ⚠ `CITY-TRAFFIC-ACCIDENT` — A traffic accident (one macro): two vehicles crash in the town's traffic and stay as wrecks, everyone aboard hurt by the crash; a passer-by who hears it phones it in; the dispatch HQ answers small - one police car, one ambulance, no cordon, no helicopter; the police close the wrecks' lane and wave the two sides past in turn, in the oncoming lane; the medics get the badly hurt driver out of his car and take him to the hospital; an engine comes only when a car burns · `lc-showcase-traffic-accident`, `ir-traffic-accident`, `ir-traffic-accident-fire`
- `CITY-ARREST` — A police arrest: a guard holds a man who has given up and phones it in; one police car comes; its officer cuffs and searches him, walks him to the car, seats him in the back and drives him to the police station, where he is handed over; a man who has not given up is held by nobody and nothing is sent · `s6-shoplifter`, `s6-shoplifter-unheld`, `lc-showcase-shoplifter`
- `CITY-STREET-TALK` — People stop to talk in pairs and threes, face each other and take turns; a quarrel heats up to yelling and pointing before any blow · `lc-street-talk`, `lc-street-argument`, `lc-showcase-city-life`
- ⚠ `CITY-BENCH` — People in a park take a free seat on a bench, one person per place, sit a while and talk to whoever sits beside them, get up and walk on; a fright stands them up and they run · `lc-park-benches-mini`
- `CITY-STREET-FIGHT` — A street fight (one macro): two men argue, then come to blows; people stop and stand round at a distance and one phones it in; one police car comes, its officer tells them to stop; the one who listens walks away, the one who keeps on is arrested; a blow between two civilians makes neither an enemy of the police; left alone the fight blows over; a police car on its beat that sees it deals with it alone, nothing leaves the station · `lc-showcase-street-fight`, `s6-street-fight`, `s6-street-fight-patrol`
- `CITY-GARAGE-DRIVE` — A car drives out of a house garage through its garage door, which opens for it, and back in — never through a single door · `lc-garage-drive`
- `CITY-EMERGENCY-RUN` — An emergency vehicle runs out with beacon and siren to the rendezvous point, waits there until it is called in, and goes home with priority only while it carries a casualty — in traffic, beacon off, when empty · `ir-priority-run`, `ir-staging`, `ir-station-run`
- `CITY-POLICE-CORDON` — The police secure the scene: a post on every road crossing into it, the inside warned and cleared, no traffic driving through · `ir-police-cordon`, `ir-no-run-over`
- ⚠ `CITY-POLICE-PATROL` — Police cars patrol their district in traffic and never leave it; a call is answered by a police car that can reach the scene in time · `ir-patrol`, `ir-adopted-patrol-cordon`
- `CITY-MEDICS-TRIAGE` — Paramedics search the scene, triage the casualties, stabilise the most urgent first and never take a casualty another medic already has · `ir-medics-treat`
- ⚠ `CITY-STRETCHER-AMBULANCE` — Two medics carry a stabilised casualty on a stretcher to the ambulance, which waits at its stand until he is aboard and then drives to the hospital · `ir-triage-transport`
- `CITY-HOSPITAL-ADMISSION` — A casualty brought to a hospital is unloaded and admitted: a bed of his priority is taken and the admission counted · `ir-hospital-admission`
- `CITY-FIRE-RESCUE` — The fire service rescues first: no water on the house while a man is trapped in the fire, a firefighter is sent in to carry him out, a small incendiary lights a room without killing the man beside it · `ir-fire-rescue`
- `CITY-WINDOW-RESCUE` — A firefighter raises a ladder to the window of a man trapped upstairs, climbs in and brings him down · `s6-window-rescue`, `lc-showcase-window-rescue`
- `CITY-CARJACKING` — A robber, or the player, pulls a driver out of a standing car, gets in and drives away; a witness phones. · `s6-carjacking`, `lc-showcase-carjacking`
- `CITY-DRIVERS-UNDER-FIRE` — The driver of an ordinary traffic car that is hit, or stops right beside the shooting, gets out by his door and runs away from the shots into a building · `s6-driver-under-fire`
- ⚠ `CITY-STREET-ROBBERY` — A robber takes a passer-by's bag at gunpoint, runs and hides; she phones, one police car comes, its officer searches for him, runs after him and arrests him · `s6-street-robbery`, `lc-showcase-street-robbery`
- `CITY-CAR-DOORS` — People get into and out of a parked car through their own seats' doors, over time, one at a time through each door, and the doors open and shut with them · `lc-car-doors`, `lc-army-doors`
- `CITY-DROPPED-THINGS` — A bag or a pistol falls from a man's hand (he gives up, he is shot), lies on the ground, and an officer collects it or its owner takes it back · `s6-gunman-drops-his-pistol`, `s6-bag-taken-back`
- ⚠ `CITY-ARMED-RESPONSE` — Shots are phoned in; the patrols stay out of it, the police station's armed team goes in by halves under the police fire rule, reports the scene safe, and only then the ambulances come in · `s6-armed-response`, `lc-showcase-armed-response`
- `CITY-BACKGROUND-CRIME` — Now and then a place starts a small crime among the people already there (a mugging, a parked car taken); the police come only when somebody saw it, and search by the description he gives · `s6-background-crime`, `s6-unseen-crime`, `lc-showcase-noticing`
- ⚠ `CITY-DANGEROUS-ANIMAL` — A stray dog bites people in the street, an escaped buffalo tosses who is in its way; people run and phone it in, one patrol car comes and its officer deals with the animal · `s6-dog-attack`, `s6-buffalo`, `lc-showcase-dog-attack`, `lc-showcase-buffalo`
- `CITY-HELICOPTER-WATCH` — Police and news helicopters fly to an incident and circle it · `ir-helicopters`, `ir-searchlight`
- `CITY-AIR-AMBULANCE` — The air ambulance flies to a landing site, a casualty is stretchered aboard and it lands on the hospital roof · `ir-air-ambulance`, `lc-showcase-air-ambulance`
- ⚠ `CITY-WITNESS-CALL` — A civilian who sees an incident calls it in with a phone-call gesture, and the dispatch HQ answers his call · `pl-witness`
- ⚠ `CITY-FIRE-CREW` — A fire engine leaves its station with its crew, beacon and siren on; the firefighters fetch whoever lies in the fire, put it out and climb back in · `lc-showcase-square`
- `CITY-CAR-BOMB-GONE` — A car or motorcycle blown up by the charge it carries is gone with everyone in it: only the crater is left · `lc-showcase-square`, `ir-ram-then-blast`

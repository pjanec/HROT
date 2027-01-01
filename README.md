# HROT — High-Realism Operations Technology

**A simulation engine for military and civil-security training and analysis: soldiers, police, rescuers and civilians that think and act together, a world that breaks, and every run on the record.**

> 🎞️ **[See the presentation](docs/presentation/PRESENTATION.md)** — a short overview, then a deep dive into the architecture, the behaviours, the data model and the training, as infographics viewable right here on GitHub.

- **Ready-made behaviours for a wide range of situations — the battlefield and the city** — about 190 behaviours, plays and standing orders,
  tuned and proven by scenarios: the rifleman, the squad, the battalion, the tank crew, the drone team, the boarding party and the pilot; and the police
  cordon and patrol, the paramedic, the firefighter, the rioter, the passer-by who phones it in and the stray dog. Assign one in the editor — no
  programming — and the people act on their own.
- **Groups that coordinate** — a squad covers and bounds, a staff reports up and orders down, a convoy keeps its order; at a city incident one dispatch
  HQ brings police, medics, firefighters and helicopters together, each service doing its own job and handing over to the next.
- **Computer-generated forces that fight like soldiers** — they react to fire, use cover, suppress, bound, break contact and break under
  stress, from the single rifleman up to a battalion — in open country and room by room inside a building.
- **A synthetic environment that changes under fire** — walls are breached, ground is cratered, buildings burn, bridges are laid and blown, minefields are cleared lane
  by lane, and every node of the exercise sees the same change at the same moment.
- **Your area of operations in minutes** — built from OpenStreetMap or imported from another simulator's terrain, with every house
  enterable.
- **Serious gaming built in** — trainees take the place of any soldier, crew or vehicle and fight alongside and against the AI, in the same
  world, on the same record.
- **Individual training, managed end to end** — trainee plans with levels and earned rehearsals, proficiency that fades with time, the next step
  recommended; self-training stations with real weapon and device replicas; marksmanship courses scored shot by shot.
- **Opposing forces that think for themselves** — a language model can take a commander's seat and plan, adapt and explain its tactics,
  while HROT's soldiers carry them out — a thinking enemy that never fights the same battle twice.
- **Every exercise recorded, reviewable and resumable** — review during the action, debrief after it, and go live again from any moment.
- **A brain that fits your world** — the AI runs on HROT's own perception, motion and navigation, or on yours: they are
  interchangeable reference implementations.
- **Proven, not promised** — every capability ships with scenarios the machine judges, run as regression tests.

> Status marks: ✅ built and proven by its scenarios · 🚧 in development · 🧪 experimental.
> The full, itemised list with the proving scenario for each line: [**docs/CAPABILITIES.md**](docs/CAPABILITIES.md).

---

## What HROT is

HROT is simulation **middleware**: the engine that runs the forces, the environment and the exercise, and serves them to the systems
around it — image generators, instructor stations, player stations, other simulators. It runs in a single process on one laptop for
authoring and demonstration, or distributed across many machines for a full exercise, with the same scenario and the same results.

HROT's own 2-D and 3-D maps are **engineering and instructor views**. The pictures your trainees see come from your **image generator**:
HROT publishes everything a renderer needs to show the battle convincingly, and the **SimNetGateway** connects your image generator to it (§ Integration).

**Bring your own world.** HROT does not set out to be a whole-earth terrain server. Its value is the forces, the exercise and the training that
run on top of an environment, and the environment is replaceable. The AI reaches the world only through interfaces — perception (line of sight,
raycasts, environment queries), motion and navigation — answered by a simulation host that runs as its own node. You can answer them from **your own
virtual environment**: your terrain service, physics, pathfinding and sensor models, at your scale. HROT's own environment — large terrains built
from real places (a coarse outer land and sea carrying high-resolution insets such as cities, towns, harbours or islands), navigation meshes, physics, line of sight — is a sophisticated **reference implementation**, not a requirement
([Technical overview §5](docs/TECHNICAL_OVERVIEW.md)).

---

## Why HROT stands out

| | |
|---|---|
| **Ready-made behaviours, for the battlefield and the city** | Not an empty shell: about 190 behaviours, plays and standing orders ship ready to assign — infantry, armour, air, sea, the modern front with its drones and trenches, crowds and riots, and a living city with its police, medics and firefighters. Each is tuned for the situations it meets and proven by scenarios the machine judges, so a scenario is authored by placing people and giving them tasks, not by programming them. |
| **A city that lives on its own** | A town going about its day rather than waiting for the exercise: people walk their routines, stop to talk, argue and sit in the park; cars drive in live traffic that keeps the rules at every junction; now and then a crime or an accident happens among them, and the police come only if somebody saw it and phoned. 🚧 Taxis answering calls, several incidents at once · 📐 household cars out of their garages to work and the shops, and a city director that paces the incidents from a menu the author sets. |
| **Groups that act together** | People coordinate the way their organisations do: a squad covers and bounds, a commander's staff reports up and orders down, a platoon flanks; at a city incident a dispatch HQ answers the call and police secure the scene, medics triage and carry, firefighters rescue first and then put the fire out — each service handing over to the next, nothing scripted. |
| **AI that fights like soldiers** | Behaviour is driven by what each soldier perceives and how much stress he is under, not by scripts. A suppressed man goes to cover; a squad bounds from cover to cover; a defence that breaks rallies, reports and does not walk back into the ground it lost. |
| **A world that changes** | Breaches, craters, collapsing buildings, fires that spread from room to room and house to house until firefighters put them out, felled trees, laid and blown bridges and cleared minefield lanes change sight, fire and movement for every unit in the same tick, and survive save, replay and seek. |
| **Real places, on demand** | An area built from OpenStreetMap or imported from another simulator's terrain — heights, roads, woods, walls and every building enterable — ready for the AI to fight in. Large worlds are a coarse outer terrain, land and sea, carrying high-resolution insets such as cities or islands, and units cross between them on one route. |
| **Trainees in the loop** | Any unit can be played: a trainee joins, picks a side and a unit, and takes it over in first person or over the shoulder — driving, gunning, leading — while the AI runs everyone else and takes the unit back when the trainee leaves. Human and AI units obey the same physics, the same damage and the same rules, and are reviewed the same way. |
| **Training managed, not just run** | A trainee logs in at a station, holding his real rifle or binoculars replica, and the training service gives him the next step of his plan, briefs him, runs it, judges it against its standards and keeps his progress — every attempt a recorded run he can watch again. Instructors steer it from a web app. |
| **Review without stopping** | Pause a live exercise, rewind to show the trainee what happened, then carry on live — or branch a new exercise from any recorded moment. |
| **Built for today's battlefield** | The war in Ukraine as a training ground: V trenches with board floors, dugouts, bunkers, buried posts and tunnels on a real front-line terrain, under a sky full of drones. Soldiers hide, keep still and report a drone, and only the right weapons engage one that attacks. Coordinated drone strikes — and future autonomous swarms — are designed into the same machinery. |
| **Land, sea and air in one world** | Boats find their way over connected sea, rivers and lakes, fight, sink and land troops on a beach; a submarine dives out of sight and puts a squad ashore; aircraft taxi, take off and land on runways drawn in the scenario; soldiers ride, walk and fight aboard moving vehicles — a landing craft, a patrol boat's deck, a bus, a transport aircraft. All in the same world, with the same damage, sight and fire. |
| **Echelons from team to battalion** | Higher echelons can run as aggregated units that fight as numbers and **deaggregate into individual soldiers and vehicles on contact**, keeping every identity. |
| **Objective evaluation** | Exercises are scored by measurable objectives and standards, live and in the debrief, and every score traces back to the recorded moment that earned it. |
| **Deterministic and verifiable** | The same scenario gives the same result at 1, 4 or 8 threads, and every scenario states its expectations as machine-checked conditions. |
| **A thinking opposing force** 🧪 | A language model — local, on the exercise's own hardware — commands a platoon: it reads the situation as its radio reports it, decides, and HROT's soldiers execute with their own drills. The OPFOR adapts to what the trainees actually do and explains every decision for the debrief. |
| **A brain you can take with you** | The AI "brain" is separate from the world it acts in: perception, motion and navigation sit behind interfaces. HROT's own implementations are strong, but they are **reference implementations** — plug in your environment's sensors, vehicle dynamics or pathfinding and the same tactics run on top of them. |
| **Open to your systems** | Your image generator connects through the SimNetGateway (DDS, with a client guide and a reference client); DIS 7 and HLA RPR from the same gateway; renderer-facing state including physics-based thermal drivers. |

---

## Capabilities

### The individual soldier
| | |
|---|---|
| ✅ **Senses** | sight, hearing (a shot is heard where the shooter cannot be seen), thermal by temperature contrast, radar; memory that ages; night, fog and weather shorten what he senses |
| ✅ **Threat and posture** | contacts ranked by danger and freshness; advance, take cover, suppress, fall back or hold, chosen without flicker; peek-and-fire from windows and corners |
| ✅ **Cover** | cover and firing positions found by environment queries; a suppressing soldier fights from cover his rounds can reach, never from the open |
| ✅ **Under fire** | runs crouched, drops at a near miss, stays down while pinned; stress and nerve per man — militia break, regulars hold, a cornered man surrenders |
| ✅ **Weapons** | weapon and round chosen per shot by effectiveness and range; anti-armour weapons kept for vehicles; aim time and spread per weapon |
| ✅ **Wounds** | damage by body part; wounded, incapacitated, bleeding out; casualty care and evacuation under covering fire |
| ✅ **Rules of engagement** | combatants engaged for who they are, civilians only for what they do; no shot through bystanders; surrender and hands-up honoured |

### Squad and platoon tactics
| | |
|---|---|
| ✅ **Drills** | react to contact, fire and movement by halves or pairs, bounding overwatch, danger-area crossing, fire distribution, break contact cover to cover |
| ✅ **After the fight** | rally, report (LACE, SPOT), remember the ground the enemy covers, never assault frontally a force it broke from without superiority |
| ✅ **Command** | the leader commands through orders; succession when a leader falls; reports and requests travel up the chain |
| ✅ **Platoon and company** | platoon march, bound, attack objective by objective (base of fire, flank, assault, consolidate), defence; a company assault under fire with mortars and smoke, a reserve that is committed when the attack stalls |
| ✅ **The HQ answers** | fire support and reinforcement requests answered with the right asset — air defence first suppressed, then air, helicopter or artillery |
| ✅ **Standing orders** | per-unit SOPs and a character (risk, obedience, nerve, resolve, skill) that shape how the same order is carried out |

### Close quarters and the fight in built-up areas
| | |
|---|---|
| ✅ **House clearing** | a squad clears a house room by room from its front door, the fire teams taking turns, the civilians inside spared |
| 🚧 **Room entry** | the team stacks beside the door out of the window's view, breaches it and enters one man at a time to his point of domination (being hardened) |
| ✅ **Doors** | doors open, close, lock and are breached; a mover routes round a locked door and opens a closed one on his way; a locksmith unlocks one |
| ✅ **Fighting from a building** | window duels storey by storey; defenders take window and roof posts and open fire as the enemy enters their sector (🚧 being hardened) |
| ✅ **Windows** | a glass pane cracks and then breaks under fire; a man firing out through a closed window shatters it; blast and fragments break panes |
| ✅ **Grenades and blast indoors** | throws fly a real arc; fragments hit the body parts the stance exposes, so a prone man survives what wounds a standing one; a roof burst spares the floor below; a door inside the blast is breached |
| ✅ **Buildings to fight in** | every house enterable, with storeys, stairs, roofs, doors and windows — imported with the terrain or built from templates |

### Higher echelons — aggregated units 🧪
| | |
|---|---|
| **One entity per platoon, company or battalion** | its men and vehicles kept as slots (health, ammunition, stress); the same orders, reports and SITREPs as physical units, at a fraction of the cost |
| **Probabilistic movement, detection and combat** | killer–victim tables generated from the real weapon and armour models |
| **Deaggregation on contact** | a unit splits into real soldiers and vehicles when the fight comes close — keeping every identity — and merges back later |

### Vehicles and armour
| | |
|---|---|
| ✅ **Armour** | the face hit depends on where the round arrives (top attack meets the roof); armour per face per penetrator |
| ✅ **Damage and kills** | damage per part — tracks, engine, turret, gun — giving mobility and firepower kills; a kill is knocked out, burnt out or catastrophic |
| ✅ **Tactics** | fight from cover (hide, expose, fire, withdraw), hull-down attack over a crest, shoot and scoot, stand-off against anti-tank teams |
| ✅ **Guided weapons** | command, fire-and-forget and IR guidance, top attack, minimum range; smoke dischargers that screen sight and infrared |
| ✅ **Convoys and checkpoints** | a convoy that pushes through or dismounts under attack; a checkpoint that ladders a car by its time to stand-off (warning shot, disabling fire, lethal fire) |
| ✅ **Crews and lights** | hatches, ramps and doors that open as the squad dismounts; light discipline (normal, convoy, blackout) by SOP and darkness |
| ✅ **Breaching** | a tank breaks fences and walls; a bulldozer clears roadblocks; wrecks and craters re-route traffic |
| ✅ **Riding and fighting aboard** | a vehicle can carry a building inside it — floors, walls, windows, doors: troops stand in a landing craft's well and fight from it, men walk a patrol boat's deck while it turns, a transport aircraft has its hold and upper deck, a bus its saloon; fire passes windows and doors and stops at walls · 🚧 a firefight on a moving bus, lifts and trains |

### Air and air defence
| | |
|---|---|
| ✅ **Helicopters** | air assault (troops dismount only on landing), air rescue, gun and rocket runs, door-gun orbits |
| ✅ **Jets** | terrain-safe flight with automatic ground-collision recovery; dogfights with missiles and guns where pilot skill decides; combat air patrol; an air show — loops, rolls and formation figures named on the route, with coloured smoke |
| ✅ **Missiles that can be beaten** | energy-limited missiles, flares and chaff, beaming, a late break; missile and radar warning |
| ✅ **Air defence** | AA guns and a radar SAM site (search and tracking radar); the HQ suppresses air defence before sending aircraft |
| ✅ **Drones** | FPV drones with the operator's delay, which a hard-turning vehicle can defeat; recon and bomber drones; drone teams; jammers and fibre-optic drones; counter-drone fire with real fire discipline; vehicles that hear a drone and hide |
| ✅ **Airborne** | rope and parachute descent drifting on the wind; pilot ejection |
| ✅ **Airfields** | draw a runway (graded and paved); aircraft taxi, take off into the wind, fly their task, return on a 3° approach, go round when the strip is blocked, land and park on a free spot — one runway, several aircraft, no tower to author · 🚧 returning home by themselves, HQ sorties, helicopters at the field |

### Sea, rivers and the shore
| | |
|---|---|
| ✅ **Boats** | a patrol boat with two machine guns, a combat boat with a mortar turret, a landing craft with a bow ramp, a speedboat, an assault RHIB and a small ship; they float and ride the waves |
| ✅ **Navigation on water** | routes over sea, river mouths, rivers and lakes as one network, only where deep enough for the hull; round islands, along winding rivers, under bridges between the piers; a ship refused a shallow river; beaching on a gentle shore; boats in column up a river; a ship sails a dredged approach, moors at an exact berth and heading, backs out and sails on; two ships on crossing courses give way; water with no connection is reported unreachable |
| ✅ **Damage at sea** | hits through the hull count on the boat by its armour; hits reach the engine or the magazine behind the plating; a rocket opens a hole that later rifle fire passes through; a flooded boat settles to the bottom and the men aboard swim off as the deck goes under; a man hit at the rail falls overboard and is left behind |
| ✅ **People and water** | soldiers swim out of their depth and wade in it; a landing craft carries a squad standing in its well, beaches and lets it out; a squad fights from the well |
| ✅ **Boarding and landing** | troops board a ship from a quay over a ramp; wade and swim out to a boat and climb over its side; walk up a landing craft's ramp to a seat, or stand on deck when the seats are full; leave over the side, wading in the shallows and swimming in deep water; walk off the bow only once the ramp is down; a vehicle rides in the well and drives down the ramp ashore; a swimmer gets back aboard up the lowered ramp |
| ✅ **Life aboard a moving ship** | men on deck are carried with the ship and stay dry; they walk round obstacles while it turns, go through a door and down a stair into a cabin under way; smoke thrown inside moves with the ship; a sailor under fire takes cover behind the deckhouse |
| ✅ **Fords, swimmers and amphibians** | infantry swim only when ordered to ford, otherwise they take the bridge; a swimmer hauls himself onto a quay wall; vehicles ford within their depth and go round deeper water; an amphibious vehicle swims deep water and climbs out |
| ✅ **Carriers** | an aircraft parked on deck is carried as the carrier sails; helicopters take off from it under way, claim a deck spot and land on it moored or moving; jets launch from the deck and recover onto it |
| ✅ **Submarines** | a Type 209 submarine dives when it sees an enemy, keeps its course under water, comes up to look round and surfaces when nobody is there — aircraft and ships do not see it through deep water; on the surface it puts a squad ashore in rubber boats, which land and carry on with their platoon's next task, an attack on a guard post for one. ⏳ No submarine weapons yet ([Undersea Warfare §10](docs/designs/undersea/DESIGN_Undersea_Warfare.md)) |
| ✅ **Large worlds of land and sea** | a coarse open sea and outer land carrying high-resolution insets — a harbour, a town, a tropical island; a boat's single route runs from the harbour out to sea and round the islands; men walk and vehicles drive between the fine and the coarse ground on one route; past the map's sea edge the sea carries on to the horizon |
| ✅ **Tropical islands** | an archipelago of karst islands with sand beaches, villages and reefs: a beach landing, a village to fight in, a submarine that keeps off the reef, a speedboat weaving between the towers · 🚧 speedboat chases and duels between the islands, a helicopter hunting a boat, an air show over the bay |
| ✅ **Jet skis** | a soldier swims to a jet ski, takes the driver's seat and rides it fast, carving hard turns |
| 🚧 **Sea drones** | crewless boats sail where ordered, wait for one another, launch the FPVs from their bay, fire missiles and set off their charge on command; a harbour attack shown end to end |
| 🚧 **Ship to shore** | a platoon asks its ship for lift, the ship launches RHIBs with the stowed squads, and they land dry and hold offshore until called in; a small ship sends boats with one squad each, waves by time or on call, a gunboat covering the landing from the water and shifting its fire off the beach as the boats close; the same plan scales to a large landing |
| 🚧 **Gunboats** | a patrol boat's gunners each pick a target within their mount's arc and never fire on their own boat; riflemen fire from a fast deck; a duel between gunboats — hold the range, keep the guns bearing, never stop under fire, turn away when badly hurt; firing passes past a target hidden from stand-off range; a boat ambushed in a river returns fire and drives through |

### Fires, obstacles and effects
| | |
|---|---|
| ✅ **Indirect fire** | fire solutions with low and high arcs, observer adjustment, time on target, sheaf control, danger-close rules |
| ✅ **Minefields** | anti-personnel and anti-tank fields as one object; each side knows only what it has learned; strike, halt and back out; engineers trace and mark; a clearer cuts a lane · 🚧 the full strike-to-crossing chain |
| ✅ **Incendiary weapons** | man-portable and vehicle flamethrowers, napalm, burning buildings — all within the rules of engagement and switched off in a police scenario |
| ✅ **Fire and firefighting** | fire runs through a wood, faster downwind, and lights the timber houses in its path; any house burns room by room through its doors and up its stair; a hose or a fire engine's roof monitor throws water on a real arc and range, into a room through its window, and puts out only the room it reaches; a firefighter finds a stand his water can reach and puts a house out room by room; a fire engine drives up, puts its crew out and plays its monitor; a unit's call for the fire service sends the free engine |
| ✅ **Obscurants** | smoke and tear gas as clouds that block sight (and infrared where the munition does) |
| ✅ **Gap crossing** | an engineer ordered to a river lays an assault bridge (a short span in minutes) or a floating bridge (a long span over a wide river); men and vehicles cross it, it can be blown, and it can be recovered — the river is a barrier again; real-map bridges are crossed at deck height · 🚧 vehicles cross a narrow deck only from its axis |
| ✅ **Terrain shaping** | ditches, anti-tank ditches and foxholes that the AI uses as cover; craters whose rim becomes cover |

### The modern front and the underground
| | |
|---|---|
| ✅ **Trenches and foxholes** | V trenches and foxholes with board floors; soldiers move crouched along them, fight from their bays and survive where a man in the open does not; a real front-line terrain built from open data |
| ✅ **Dugouts, bunkers and cover** | branch-roofed dugouts that hide a man from a drone but stop nothing; side dugouts off the trench; log-and-earth bunkers; felled trunks as cover |
| ✅ **Underground** | buried rooms, two-storey underground posts and infantry tunnels under rivers — the earth hides and protects everyone inside, and the doorway is the way in for a rifle or a drone |
| ✅ **Life under drones** | soldiers hide, freeze and report; only the machine gunner and the shotgun man engage — and only a drone that attacks, within 100 m; anti-drone nets over roads; fibre-optic drones that a jammer cannot stop |
| ✅ **Drones in the fight** | a sky watcher in each fireteam, a hand jammer for a closing attack drone, a recon sighting turned into the HQ's strike, a drone team's hidden post, drones that fly into a house and look room by room |
| ✅ **Drawn for the image generator** | soil trench walls, board floors, roofs, nets, burnt woods and every buried room, sent through the gateway with DIS codes |
| 📋 **Next — designed and scheduled** | coordinated drone strikes (stop the vehicle by its tracks, finish it with the next drone, several drones converging at once), drones as a stock at a post or launch platform, future autonomous swarms on the same code, combat ground robots, trench clearing · 🚧 lifts and a tunnel train (moving buildings are built — see *Riding and fighting aboard*) |

### Civilians and the asymmetric fight
| | |
|---|---|
| ✅ **Pattern of life** | civilians with routines who take shelter, cower or flee when fighting starts; fear that spreads through a crowd; background road traffic and pedestrians; livestock and guard dogs that react to the fight |
| ✅ **Crowds and riots** | crowds that form, protest and, when provoked, riot — stones, melee, a gas canister thrown back |
| ✅ **Police** | force levels and the escalation ladder (warn, non-lethal, lethal), police lines and baton charges, self-defence |
| ✅ **Hostile intent** | "is he armed?" judged per observer; a man who aimed and hid his weapon is remembered; celebratory fire, suicide bombers, command-wire IEDs, vehicle-borne threats |
| ✅ **Regional dress** | people dressed from a catalogue of garments per region and role, with seeded variety |

### The Living City — a town that lives, and answers its incidents

**The town going about its day**

| | |
|---|---|
| ✅ **The town** | stations (police, fire, hospital, news), ambulances, fire engines, police cars and helicopters; single, double and garage doors; car parks and underground garages; population areas that fill a district with people |
| ✅ **Everyday life** | people going about their routines, stopping to talk and argue, sitting on park benches; a quarrel can grow into a street fight |
| ✅ **Traffic** | cars driven by SUMO, keeping the rules at every junction in dense traffic; emergency vehicles with beacon and siren that traffic gives way to |
| ✅ **Doors** | people get in and out of vehicles through the right door, timed as Unreal's boarding clips; the player boards by the door he stands at |
| 🚧 **Taxis** | a passer-by phones a taxi; the nearest free one comes, picks him up by the rear door, drives him across town in the traffic and drops him at a café or a front door, its roof sign lit while free |
| 📐 **Household cars** | cars leave their house garages for work and the shops at rush hour, drive in the traffic, park in the car parks — a reserved bay in an open lot — and come home; made and removed only behind a shut garage door |

**Incidents — from the street, the instructor, the player**

| | |
|---|---|
| ✅ **Street crime** | shoplifting, a street robbery at gunpoint, a carjacking, a car theft, a man with a rifle in view, an armed gang — answered only when somebody saw it and phoned it in, the suspect found by his description |
| ✅ **Background crimes** | now and then a mugging or a car theft starts among the people already there, at a rate the scenario sets |
| ✅ **Accidents and attacks** | a traffic accident in live traffic; a car ram, a bomb or a car bomb; people drop, freeze or run and take shelter; the walking wounded make for the casualty collection point |
| ✅ **Animals and rescue** | a dog or an escaped buffalo attacking people; a man fetched from a burning upstairs window by ladder; a crowd in panic at a gate |
| ✅ **The instructor's hand** | any incident dropped into the running exercise from the UI — a fight, an accident, a bomb, a car bomb |
| 📐 **A city director** | starts incidents on its own from a menu the scenario author sets — how often, by hour, small or major, one major at a time per district, then a rest — and records why it picked each one or stayed quiet |
| 📐 **The player's own acts** | a player on the other side plants a bomb, sets its timer or drives a car bomb |

**The response**

| | |
|---|---|
| ✅ **The dispatch** | one HQ takes the town's stations under it, answers the call and sends the nearest vehicles, beacon and siren on; they wait at the rendezvous until called in · 🚧 several incidents at once, each closed when its scene is done |
| ✅ **Police** | a cordon with a post on every road into the scene; patrol cars working their district; an officer challenges, cuffs, searches and drives a suspect to the station; the armed response team when shots are phoned in |
| ✅ **Medics** | triage — the most urgent first; treatment on the spot; a stretcher to the waiting ambulance; the air ambulance; the hospital admits him, and the dead are brought in after the living |
| ✅ **Firefighters** | the engine at its stand, its monitor and crews putting the house out; rescue first — no water while a man is trapped, and a firefighter goes in and carries him out |
| ✅ **In the air** | police and news helicopters circle the scene, the police searchlight on it by night |
| ✅ **Showcased on the nice city** | every incident and the everyday life have their showcase on `demo-city-green` |

### Sensors and the environment
| | |
|---|---|
| ✅ **Real terrain** | from OpenStreetMap (search a place, draw the area, preview, import with elevation and a road network) or from another simulator's terrain; on the UTM grid; a large coarse terrain, land and sea, with high-resolution insets such as cities or islands |
| ✅ **Built-up areas** | buildings with storeys, doors that open, lock and are breached, glass windows that crack and break; terrain editing (remove an imported building, make one enterable) |
| ✅ **Weather and light** | weather regions, wind, clouds, fog and rain, a real sun and moon from date and position; they change what units sense |
| ✅ **Thermal data** | engines, barrels, bodies, fires and the warm patch a vehicle leaves — all simulation state a physics-based thermal renderer can use |
| ✅ **Sensor views** | night vision and thermal views on the instructor's map, from the same thermal model the AI sensors use |

---

## Running an exercise — the instructor's view

| | |
|---|---|
| ✅ **Run modes** | Preview (a dry run), Live (recorded) and Review, armed once for the whole cluster and shown on every station |
| ✅ **Control** | play, pause, step and time scale, with every node in step; give orders from the map; take direct control of any unit in first person |
| ✅ **Injects and rules** | triggers (when … then …), objectives and measures, injects fired by hand, the exercise result |
| ✅ **Review during the action** | pause a live exercise, rewind to show what happened, and resume live where it paused — one continuous record |
| ✅ **After-action review** | replay any recorded exercise, from any point of view (the instructor's free camera, any trainee's or unit's own view), see the event timeline (every shot, hit, order and report), mark moments, compare what each station saw |
| ✅ **Go live from replay** | branch a new live exercise from any recorded moment ("what if he had turned left?"); the original record stays untouched |
| ✅ **Game master** | change the AI's skill per side, fire triggers, disarm or re-arm a unit, or run any action by hand while the exercise runs |
| ✅ **Trainees and players** | briefed before a run, a summary at its end |

---

## Serious gaming — trainees in the loop

HROT is a serious-gaming engine as well as a CGF: the same simulation that runs the computer-generated forces lets people fight in it.

| | |
|---|---|
| ✅ **Play any unit** | take direct control of a soldier, a crew position or a vehicle, in first person or over the shoulder; the AI hands the unit over and takes it back when the trainee releases it |
| ✅ **Join, deploy, rejoin** | a trainee joins a running exercise, picks a side and a unit and deploys; leaving and rejoining is supported |
| ✅ **Client-server multiplayer** | one HROT server — the editor, running simulation, AI and deployment in one process — and several external presentation clients (a game engine such as Unreal) connected to it, each trainee with a seat of his own |
| ✅ **Peer multiplayer** | HROT's own player stations as full nodes of a distributed exercise: a server and two players play one scenario live — late join after a crash, a second player refused a held unit, a pause that reaches everyone (CE-4080) |
| ✅ **Operate simulated equipment** | a trainee's devices are entities with their own logic and HUD — a laser rangefinder, binoculars, a laser target designator, a drone ground station that flies a drone (with a radio link, jamming and a failsafe); he works them from a clickable HUD, the keyboard, a gamepad, or a physical replica panel, even while the exercise is paused; devices can be linked and stacked, and the laser is seen by others under night vision ([CAPABILITIES §12a](docs/CAPABILITIES.md)) |
| ✅ **Crew the weapons** | man a vehicle's heavy machine gun or an anti-aircraft gun; the rounds are the simulation's own ballistics and damage |
| ✅ **Drive the vehicles** | a trainee's tank breaks through fences, hedges, garden walls and sandbags and fells lone trees — and the change is seen by everyone |
| ✅ **Set up the game** | playable units, deploy roles and kits, spawn areas and respawn delay per scenario — kits and spawn facing are still edited as raw fields |
| ✅ **Mixed teams** | a trainee who takes over a squad leader commands his AI squad from an order wheel; trainees fight AI opponents who see, hear and react to them exactly as to any other unit |
| ✅ **One record for all** | a trainee's actions are recorded with everyone else's — every shot, hit and order — for the review and the score, and replayed from any point of view — the instructor's free camera or the trainee's own view; any moment can be played again live |

---

## Individual training and self-training

A trainee trains on his own at a station: he logs in, ticks the replicas he holds, and the station takes him through his plan. Every step is judged by
the same objectives and standards as an exercise, and every attempt is recorded. ([Capabilities §12a–§12d](docs/CAPABILITIES.md))

| | |
|---|---|
| ✅ **Plans, levels and earned rehearsals** | steps unlock by level, by a step passed, by proficiency or by an instructor's release; after a NO-GO the rehearsal waits for a cool-down and re-training runs |
| ✅ **Proficiency and the next step** | a proficiency per skill that fades with time; the weakest skill recommended next, or the plan's order; a guided plan imposes it |
| ✅ **The trainee station** | log in, choose, briefing, the run with its HUD bars, the debrief with the change in proficiency and a replay of any shot, his progress over the weeks — started from the editor's Start screen, or from a CGF brain node with its UI while the simulation runs on other machines |
| ✅ **Check-in with real equipment** | a trainee checks in with his physical replicas: he is spawned on his lane with the matching device and his weapon in hand, the replica's input drives the simulated device, and a busy, unseen or unsuitable replica is refused with the reason |
| ✅ **Courses as episodes** | a course starts and stops on a training site while the exercise runs; each trainee is judged on his own — a late joiner over his own time, a fallen trainee by the course's rule |
| ✅ **Marksmanship** | paper targets with real scoring faces, pop-up targets, every shot recorded with its aim trace; score, group size, bias and reaction time; courses from grouping to qualification, and a debrief that shows the holes on the target's face |
| ✅ **Observation and target designation** | find and range targets with binoculars and a laser rangefinder, hand a target to the designator, and lase it on the right code for a laser-guided bomb — a wrong code or a missed lase and the bomb falls wide; also from a vehicle's gunner station |
| ✅ **Land navigation** | checkpoints in order, forbidden areas, generous or tight time limits |
| ✅ **Drone operator** | flies a drone from a ground station — sticks, hover, landing, return home — with a radio link that fades and can be jammed, a failsafe and a battery |
| ✅ **Emergency procedures** | the instructor or the scenario breaks the trainee's equipment (power, display, video, a drone's link, GPS or motor); his reaction is judged against its standard and shown in the debrief |
| ✅ **Crew cabins** | a driver and a gunner each work their own station device in one vehicle, sharing the view from it |
| ✅ **The instructor's web app** | trainees, plans and progress in a browser; put a trainee on a plan, release a step |
| 🚧 **Drone flying course** | a graded course for drone operators: route flying, landing accuracy, battery management, flying in wind, with its own debrief |
| 🚧 **Remote weapon station** | gunnery training from a vehicle's remote weapon station: stationary and moving vehicle targets and fleeting targets, tracking and burst discipline measured, a debrief per target |
| 🚧 **Guided missile firing** | from manually steered to fire-and-forget missiles, from a vehicle mount or a ground tripod, with missile-specific measures and debrief (designed, build starting) |
| 🚧 **Forward observer and JTAC** | observers request and adjust indirect fire and control close air support from a trainee terminal, with measures and a debrief (designed, build starting) |

**Off duty, on the same system.** The [Fun Pack](docs/FUN_PACK.md) — a dragon, a western war party, an archery contest, a hunt — runs on the same stations,
controls and engine as the training, so soldiers spend time on the system because they want to.

---

## A thinking opposing force — LLM commanders 🧪

Scripted opponents get learned: by the third run, trainees know where the enemy will be. HROT lets a **language model take a commander's
seat**, so the opposing force reads the situation, makes a plan, changes it when the plan meets the trainees, and never fights the same battle
twice — while HROT's own soldiers carry out its orders with their drills, cover and fire discipline.

| | |
|---|---|
| 🧪 **A commander, not a puppeteer** | the model commands a platoon: it chooses the play (attack, defend, bound, support by fire) and the orders for its squads; HROT's squads and soldiers execute, react and report |
| 🧪 **Fog of war by construction** | the model knows only what its radio has reported — the enemy's size, activity, equipment, how old the report is and how sure — never the simulation's ground truth |
| 🧪 **Real tactical reasoning** | each decision states its assessment, the enemy's likely course of action, the main risk and the commander's intent, then the orders — with conditions, abort triggers and pre-authorised contingencies that HROT carries out on its own between decisions |
| 🧪 **Terrain the way a commander sees it** | named places, each with what can see it, its cover, whether vehicles can reach it and how long it takes to get there — the model chooses between options, it never does geometry |
| 🧪 **Explained for the debrief** | every prompt, every decision and every order applied is recorded beside the exercise: the after-action review can show *why* the enemy did what it did |
| 🧪 **Your model, your hardware** | the model runs locally (an Ollama-compatible server; a 7–8 B model on a single laptop GPU is the target) — no exercise data leaves the site |
| 🧪 **From platoon to company — over aggregated units** | the model can command a company whose platoons run as aggregated units — fought as numbers, cheap enough for a large enemy force — that split into squads and soldiers with full drills on contact; the commander keeps commanding them through the split |
| 🧪 **Side against side** | two commanders can fight each other — an LLM-commanded Blue against an LLM-commanded Red — for wargaming and course-of-action analysis |
| 🧪 **A tester that never runs out of ideas** | an LLM commander gives plausible orders nobody scripted — the fastest way we have found to expose where the forces' AI breaks |

> Status: a platoon commander against a defended house, a two-sided duel and a company over aggregated platoons are proven with a small,
> fast model; a local model on a laptop GPU is the next step. Design: [docs/designs/llm-commander/DESIGN_LLM_Commander.md](docs/designs/llm-commander/DESIGN_LLM_Commander.md).

---

## Mission planning

| | |
|---|---|
| ✅ **Missions per unit** | a mission is a list of tasks — each a behaviour with its parameters and the trigger that starts it — for any unit or echelon |
| ✅ **Orders through the chain** | a commander's orders flow down to his subordinates, who carry them out by their own drills and SOPs; reports flow back up |
| ✅ **Control measures in the plan** | objectives taken in turn, a base of fire and an assault, phase lines with deadlines, a reserve committed when the plan stalls — shown in a company attack that runs three ways: it works, it stalls, the defence collapses |
| ✅ **Rehearse the plan** | Preview runs the plan dry — nothing recorded — and *Run to* jumps to any time in it |
| ✅ **Compare courses of action** | branch the same exercise from one moment into alternatives and replay each |
| ✅ **Orders on the map** | move, engage and stop orders, designated targets and areas, a command mode for many units at once |
| 🚧 **A graphical plan editor** | phases and phase lines drawn on the map and edited in the plan (today the plan is a task list) |

---

## Objective evaluation and scoring

The exercise is judged by **measurable conditions**, not by an observer's impression — the same machinery that verifies the engine's own
scenarios.

| | |
|---|---|
| ✅ **Objectives and measures** | take, hold, keep a minimum of men, by a deadline — tracked live, and the **exercise result** computed from them |
| ✅ **Rules that react** | triggers (*when* … with hold, delay, cooldown and repeat, *then* … orders, messages, objectives, end of exercise) drive the exercise and its scoring |
| ✅ **The instructor's rules view** | every objective, measure and rule with its live state, the same data each trainee's display reads |
| 🚧 **Per-trainee standards** | each training standard GO / NO-GO for each trainee against his group's mean, what went well and what to work on, and his own moments with a jump into the recording — built (the trainee debrief), no scenario judges it yet |
| ✅ **Evidence for every judgement** | the event timeline indexes every shot, hit, casualty, order, report and decision with its time — each score traces back to the moment that earned it |
| ✅ **Repeatable** | deterministic runs mean the same plan scores the same, so a difference in result is a difference in decisions |

---

## Authoring

| | |
|---|---|
| ✅ **Scenario editor** | place units from a gallery, build the order of battle, draw routes, areas and zones, set weather and start time, save and run in one tool |
| ✅ **Missions and orders** | tasks with parameters and triggers, SOPs and rules of engagement per unit, compositions reused across scenarios |
| ✅ **Behaviour authoring** | behaviour trees, state machines and visual blueprint scripts, with breakpoints, stepping and live variable watch — and **changed in a running exercise without a restart** |
| ✅ **Equip trainees** | give a unit a device from its details or the map's right-click, place a device loose on the ground to be picked up, link, stack and pair devices from the device's form ([CAPABILITIES §12a](docs/CAPABILITIES.md)) |
| ✅ **Data-driven** | every entity type — weapons, vehicles, ammunition, sensors, signatures, dress — is data in a type catalogue, not code |
| ✅ **See why** | for any unit: what it is doing, why, what it knows, its squad, its orders and reports |

---

## Integration

| | |
|---|---|
| ✅ **A separable brain** | decision (the brain) and execution (the muscle) are split: the brain issues intents and reads back status, and perception, motion and navigation are reached through interfaces — so the behaviours can run against another simulation's sensors, physics and pathfinding, with HROT's own as the reference |
| ✅ **Distributed by design** | simulation, AI, instructor, image generator and player stations as separate nodes over a publish/subscribe network (DDS), or all in one process; ownership hand-over and dead reckoning |
| ✅ **Image-generator ready** | everything a renderer needs is simulation state: poses, turret angles, damage per part and kill kind, hatches and lights, rotors and engines, effects with their causes, fire and thermal drivers — read alike by every renderer through one shared rule library |
| ✅ **Your image generator, connected** | the **SimNetGateway** — a node extension of HROT — publishes the world over DDS to an outside image generator (a game engine such as Unreal is the first) and takes the trainee's controls back: each client a seat that joins, deploys, possesses, drives, aims and works its devices; HROT's thermal model as data; marksmanship targets and holes. A [client guide](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md), the IDL and a reference client make another engine a client ([CAPABILITIES §1e](docs/CAPABILITIES.md)) |
| ✅ **Films rendered by your image generator** | the built-in director's films and stills are rendered by the linked image generator, pictures and sound, frame-exact — from a live run or from a recording |
| ✅ **DIS and HLA** | the same gateway speaks DIS 7 and HLA RPR: entities, appearance, damage, fire, lights and detonation results ([the gateway's designs](https://github.com/pjanec/SimNetGateway/blob/main/docs/design)) |
| ✅ **A clean wire** | network messages carry only their own types, checked by an automated test — the simulation's internals can evolve without breaking the interface |
| ✅ **Automation** | every node answers an HTTP API — load, run, step, inspect any entity — so test harnesses and AI agents can drive the real product |

---

## Scale and determinism

| | |
|---|---|
| ✅ **Large areas, large forces** | large coarse terrains, land and sea, with high-resolution insets such as cities or islands, and battalion-size forces, with aggregated units for the higher echelons; the limits depend on the hardware and on the perception and navigation implementation in use |
| ✅ **Multithreaded** | the simulation runs in parallel per entity, with machine checks that keep it safe |
| ✅ **Deterministic** | the same scenario, the same result, at any thread count — the basis for repeatable training and analysis |

---

## Quality you can trust

| | |
|---|---|
| ✅ **Scenarios are tests** | each scenario states what must happen as machine-checked conditions and a recorded golden; a nightly run verifies them all |
| ✅ **Recordings as evidence** | a misbehaving run is a recording anyone can open, replay and inspect — no cluster needed |
| ✅ **See the wire** | a network capture shows exactly what crossed between nodes |
| ✅ **Automated UI testing** | a test or an AI agent drives the real user interface — keys, mouse, device buttons and menus by name — even with the window hidden; a UI bug becomes a regression scenario |
| ✅ **Bug replication** | an always-on input flight recorder: the last minutes of a user's input saved to a file the bug report carries, and replayed into the same application |

---

## Built for development with AI agents

HROT was built from the ground up for automated testing and for development by AI agents. Adding a new feature or a new behaviour is fast and
safe: the unit tests and the feature-test scenarios catch any change that would break something that already works, so nothing breaks unnoticed.

| | |
|---|---|
| ✅ **Every feature proves itself** | each feature ships its own unit tests and a set of feature-test scenarios (over 1 000 today, catalogued feature by feature in [docs/CAPABILITY_CATALOGUE.md](docs/CAPABILITY_CATALOGUE.md)) whose expected outcome is stated as machine-checked conditions — a feature is done only when its scenarios pass |
| ✅ **Regressions cannot slip through** | the scenarios stay in the suite as regression tests, so a new feature that breaks an old one turns its scenarios red at once |
| ✅ **Judged by machine, not by eye** | a scenario's verdict comes from its checks and its recording, never from a person or an agent reading a log — the same answer every run |
| ✅ **Safe in parallel** | automatic checks catch the mistakes that would break the deterministic parallel simulation the moment the code is written |
| ✅ **Agents drive the whole product** | an AI agent can author scenarios, run the editor headless, drive the real user interface and read back the running simulation over its debug API |
| ✅ **New features, almost on their own** | a person says what they want; the coordinating agent splits it into tasks for free lanes; each lane designs, builds and proves its part with scenarios, and the coordinator merges them — people decide only the real forks |
| ✅ **Built by a team of agents** | about ten AI-agent lanes build in parallel, each on its own task; a coordinating agent assigns the work, merges every lane every hour and keeps them from duplicating each other — people watch, decide and correct |
| ✅ **Bugs found from the recording** | every live run records every unit's state at every frame; an agent opens the recording and finds *when*, *where* and *why* something went wrong — no re-run, no added logging |
| ✅ **From a live look to a fix** | a person watches a showcase and says what looks wrong; an agent measures it from that run's recording, the fix goes to a free lane, and a new realism check keeps it fixed |

⇒ Extending the engine is easy and safe, maintenance is cheap, and new features and behaviours are integrated very quickly.

📌 **One night and morning, `2027-01-01`:** at 00:30 the user asked for vehicle doors that use Unreal's new boarding animations; by morning four lanes
had built them — the measured door points and timings in the type database, drivers and crews leaving by their doors, the player boarding by
the door he stands at, an APC's rear ramp — and Unreal played them from the wire. The same morning the user watched the Living City's market-square showcase live through the Unreal image generator and named
seven things that looked wrong. Within the hour an agent had measured them from that run's recording — the rammed car was only half
destroyed, the medics were running the civilians' fear reaction — and four lanes had the fixes, each with a check so the machine sees it
next time. *([docs/CAPABILITIES.md §1f](docs/CAPABILITIES.md))*

---

## Under the hood

.NET 8 on Windows and Linux · a cache-friendly entity-component core with no allocation on the frame path · CycloneDDS
publish/subscribe · deterministic parallel simulation.

## Learn more

- [**Capabilities**](docs/CAPABILITIES.md) — every capability, its status and the scenario that proves it
- [**The Fun Pack**](docs/FUN_PACK.md) — off-duty scenarios that make soldiers want to come back to the simulator
- [**Technical overview**](docs/TECHNICAL_OVERVIEW.md) — the engine's architecture for integrators and developers

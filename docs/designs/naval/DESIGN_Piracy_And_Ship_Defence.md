<!--STATUS
state: LIVE
updated: 2026-12-27
build-state: DESIGN — nothing built, nothing dispatched; §4's three questions are UNMEASURED and gate everything
current-answer: §1 what really happens · §2 what decides it · §3 what the engine already has (measured) · §4 the three things to measure first
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the SEA-DRONE and anti-ship-MISSILE raid and a ship's automatic defence; ⛔ a different threat entirely: this one is men with rifles and a ladder
  - DESIGN_Fighting_Aboard.md — OWNS the gunboat duel, gunners on deck, man overboard
  - DESIGN_Small_Boat_Raids.md — OWNS the raid by MEN in boats, waves and beach lanes
  - ../motion-models/DESIGN_Link_Traversal.md — OWNS ladders as crossings (§5d, the placed ladder CE-3723)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the ladder crossing kept in a MOVING hull's own coordinates; its §48/§105 are the measurement this design waits on
  - DESIGN_Vehicles_With_Decks.md — OWNS riding aboard; its C-1 / CE-3766 made a BOARDING ENEMY hittable by the defenders
-->
# DESIGN — PIRACY: poor men with rifles against a badly-armed merchant

🔒 **User, `2026-12-27`:** *"pirates around a bigger ship, trying to get close and climb up and secure the ship, while the ship crew is defending themselves"* ·
*"Lets first think what that might look like in reality, poor pirates with ak47 and some badly armed commercial ship"*.

## 1. ⭐⭐ What really happens — **and it is not a firefight**

| | |
|---|---|
| **the pirates** | a **mothership** (a dhow, or a hijacked fishing boat) loitering on the lane, launching **one or two open skiffs** — 5–8 men each, outboards, **20–25 kn**. **AK-47s, usually one RPG.** ⭐ The decisive kit is not a weapon: it is **a hooked aluminium ladder or a grapnel on a line** |
| **the ship** | a merchant — bulker, tanker, container feeder — **12–18 kn flat out**, crew **20–25**, **almost always unarmed** |
| ⭐⭐⭐ **the one number that decides it** | **FREEBOARD**, the drop from rail to water. A laden bulker sits **4–6 m**; an empty container ship **15 m+**. 🔒 **Under about 8 m you can be boarded; above it you effectively cannot** |
| **the approach** | up the **stern quarter** — the blind spot, the lowest point, out of the bridge wing's view. They match speed, run alongside for minutes, and fire AKs **at the bridge to SUPPRESS, not to kill**: ⛔ a dead master is worthless, they want the ship and the crew intact |
| **the ship's defence** | ⭐ **speed and helm first** — 18 kn with hard-over rudder throws a wake a skiff cannot hold station in; then fire hoses over the side, razor wire on the rail; and the **CITADEL** — the crew locks itself in a strongpoint, kills the engines and waits for a warship |
| **the boarding** | one or two men up the ladder while the rest cover from the skiff |
| ⭐ **"securing" the ship** | ⛔ **not** clearing compartment by compartment — **they go straight for the BRIDGE**, take the master, stop the engines |

## 2. ⭐⭐⭐ So the drama is a RACE, not a battle — three clocks

| clock | |
|---|---|
| **①** | can the skiff **hold alongside** long enough to hook on? ⭐ **Most real attacks fail here** |
| **②** | can one man **get up the ladder** before the hoses or the helm shake him off? |
| **③** | can the crew **reach the citadel** before the bridge falls? |

⛔⛔ **An even gunfight would be the UNREALISTIC version.** Eight men with AKs against an unarmed crew is not a battle — it is a boarding attempt against **speed,
freeboard and a locked door.** ⇒ ⭐ a scenario that turns into a shoot-out has modelled it wrongly.

## 3. ⭐ What the engine already has — **measured `2026-12-27`**

| need | state |
|---|---|
| small boats closing fast, fighting | ✅ `BoatDuel` closes from outside its 600–900 m band; `gb-duel` ✅ |
| men carried in boats, a covering boat | ✅ the small-boat raid set |
| ⭐ **the climb over a boat's side, retargeted each tick** | ✅ **`CE-3737`** — named in `DESIGN_Undersea_Warfare` §48 |
| ladders bake into a **frame's own mesh** | ✅ same §48: *"`LadderLinks` go into every bake, so into a frame's own mesh as well"* |
| ⭐ **a boarding enemy on deck is hittable by the crew** | ✅ **`CE-3766`** — the decks design built it for exactly this: *"else an enemy boarding party … is untouchable and invisible to the defenders"* |
| crew firing over the side, ducking | ✅ `gb-deck-rifles` |
| a placed ladder (an entity, laid in the scenario) | ✅ **`Obstacle_Ladder` TKB 8827**, `CE-3723` — it snaps to the wall line nearest the click, facing the wall |
| a bigger ship to take | ✅ the Cinderella, the Damen LSV, the small ship |

## 4. ⛔⛔⛔ The three things to MEASURE before anything is designed further

| # | question | why it decides the design |
|---|---|---|
| **M1** | ⭐⭐⭐ **can a placed ladder be laid against a MOVING hull and climbed?** | 🔒 `DESIGN_Undersea_Warfare` §48 says the crossing otherwise **holds fixed WORLD points** and *"**No moving template has a ladder, so this is unproven**"*; §105 names the cure (*Decks §7.2: a crossing toward a moving target, retargeted each tick*). ⇒ ⛔ **unproven, not missing** — one measurement settles it |
| **M2** | ⭐⭐ **is FREEBOARD expressible?** — can a boarding be refused because the rail is too high? | 🔒 §1 says this is the realism dial the whole scene turns on. ⛔ If every ship is boardable the scenario is a lie |
| **M3** | ⭐ **can men fire to SUPPRESS rather than to kill?** | ⭐ the police force ladder (Warn / NonLethal / Lethal) exists; ⚠ whether it applies to a pirate pinning a bridge is unverified |

⚠ **Not measured, not designed further, nothing dispatched.** ⭐ **M1 first** — it is the one that decides whether this scenario is an afternoon or a programme.

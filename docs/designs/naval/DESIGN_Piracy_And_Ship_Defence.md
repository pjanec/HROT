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

## 5. ⛔ M1 MEASURED — **a placed ladder against a hull gave no way aboard** *(aero, `2026-12-27`)*

⭐ Probe `zz-ladder-on-a-hull` + its CONTROL `zz-ladder-control` (both committed; diagnostics, not feature tests). The Damen LSV lies at (250, 991.94) on
`harbour-yard` as in `gw-gangway-boards`; a placed ladder (TKB 8827) stands at **(250, 984)** against her SEAWARD side; one boarder is ordered to `Embark`.

| run | boarder starts | **L1 a `LinkTraversal.Kind == "Ladder"` crossing** | **L2 aboard at the end** |
|---|---|---|---|
| the probe | **seaward side** (250, 980), beside the ladder | ⛔ **never** | ⛔ **no** |
| ⭐ **the control** | the quay side (246, 1016), as the green scenario has him | ⛔ never | ✅ **yes — by her gangway** |

🔒 **The control is what makes this mean anything**: the same file, the same ship, the same order — he boards from the quay and does not board from the water side.
⇒ ⭐⭐ **the ladder gave him nothing.**

| ⭐ what this does and does not establish | |
|---|---|
| ✅ **the setup is sound** | the control boards, so the probe is not simply broken — the failure is about the ladder, not the scenario |
| ⛔ **M1's answer is NEGATIVE for the moored case** | ⇒ the moving case is **moot for now**: ⛔ a ladder that gives no way aboard a ship lying still will not give one aboard a ship under way |
| ⚠⚠ **ONE PLACEMENT, and that is the real limit of this measurement** | 🔒 I put the ladder at **(250, 984)** — a GUESS at her half-beam, since I never measured her hull line. ⛔ A ladder a few metres off her side would bake against nothing, and that is indistinguishable from "ladders do not serve hulls" in these rows |
| ⭐ **the obvious next step, NOT taken** | sweep the ladder's offset (her centre ± 4, 6, 8, 10 m) and see whether any lands on the hull. ⚠ Until that is done, the honest claim is **"no crossing formed at the offset I chose"**, not *"a ladder cannot serve a hull"* |

⇒ 🔒 **M1 stands open with a strong negative lean.** ⭐ The design's expectation (§4) that this is *"unproven, not missing"* is unchanged — ⛔ but the first
measurement went against it, and a placement sweep is what would settle it.

### 5.1 ✅ THE SWEEP — **not a placement miss: five offsets, all the same**

📐 The caveat in §5 run down. The ladder placed at **3 · 5 · 7.94 · 10 · 13 m** seaward of her centre line, the boarder 4 m beyond it each time:

```
zz-ladder-off3   L1 ⛔  L2 ⛔
zz-ladder-off5   L1 ⛔  L2 ⛔
(the original)   L1 ⛔  L2 ⛔     7.94 m
zz-ladder-off10  L1 ⛔  L2 ⛔
zz-ladder-off13  L1 ⛔  L2 ⛔
zz-ladder-control  — L2 ✅        the quay side, by her gangway
```

🔒 **No crossing at any offset, and never aboard.** ⇒ ⭐⭐ **M1 is CLOSED: a world-placed ladder beside a hull gives no way aboard a ship, and my "maybe I just missed
her side" caveat is dead.**

### 5.2 ⭐ What is still open, stated exactly

⚠ **What was tested is a ladder at a WORLD POSITION beside her.** ⛔ What was NOT tested is a ladder **parented to the vessel** — placed in her own coordinates and
carried with her. 🔒 **That is precisely what `DESIGN_Undersea_Warfare` §48 means by *"a ladder crossing kept in a moving hull's own coordinates"***, and it is a
different mechanism from anything these five runs touched.

| ⇒ so, for the piracy design | |
|---|---|
| ⛔ **a scenario cannot today lay a ladder against a ship and have men climb it** | the obvious authoring route is closed, at any offset |
| ⭐ **the remaining candidate is a FRAME-PARENTED ladder** | ⚠ whether a scenario can even express one is unmeasured; ⭐ the undersea design names the shape and the Decks design names the retarget rule it would need |
| ⭐ **M2 (freeboard) and M3 (suppressing fire) are untouched** | ⛔ and are now the cheaper questions |

## 6. ✅ M2 AND M3 MEASURED — **one is a near miss, one is already built** *(aero, `2026-12-27`)*

### 6.1 ⚠ M2 — **freeboard EXISTS as a number and plays NO part in boarding**

| 📐 measured | |
|---|---|
| ✅ **`FreeboardM` is a real hull parameter** | `HullParamsDto.FreeboardM`, **default 0.8 m** |
| ⛔ **but it is used ONLY for FLOODING** | `NavalMotion.cs:459-460` — how a holed hull settles. ⛔ **Nothing reads it when a man boards** |
| ⭐ **and boarding IS refused — on a DIFFERENT rule** | `CE-3875` (`EmbarkNodes.cs:165`): *"a vessel IN THE WATER that has no seat for him (and no deck) cannot take him — the embark is REFUSED at the order … ⛔ Never a swim to a hull he cannot board"* ⇒ 🔒 **the refusal is about SEATS AND DECK, never about HEIGHT** |

⇒ ⭐⭐ **M2's answer is "nearly": the hook exists on BOTH sides and they are not joined.** A man boards a 15 m-sided container ship exactly as he boards a launch,
if it has a seat. ⛔ **So the realism dial the pirate scene turns on does not exist today** — ⭐ but adding it is small and obvious: **`CE-3875`'s refusal is where a
freeboard check belongs**, and `FreeboardM` is already the number to check.

### 6.2 ✅ M3 — **suppressing fire is BUILT, and richly**

| ✅ | |
|---|---|
| **the behaviour** | `SuppressAndManeuverBehavior` (`CE-2123`): the members who SEE the contact are the **base of fire** and hold; the rest flank |
| **the fire itself** | *"a **suppressing burst of 3–5** at a **remembered spot**"* (`CE-11033`) — ⭐ **fire at a POSITION, not at a man**, which is exactly what a pirate does to a bridge |
| **the pattern** | *"one half suppresses while the other rushes"*; **suppress** is one of the postures chosen by utility |

⇒ ✅ **M3 needs nothing built.** ⭐ Pirates pinning a wheelhouse is suppressive fire at a remembered spot, which already runs.

### 6.3 ⭐ A bonus the sweep turned up — **intercepting a MOVING ship is already modelled**

🔒 `EmbarkNodes.cs` / `CE-3866`: *"a swimmer meets a **moving vessel at the intercept**; a faster one is not chased"* (`Embarkation.TryInterceptAim`).
⇒ ⭐ **the approach half of a pirate attack — closing on a ship that is under way — is built**, and it even refuses the unrealistic case (a swimmer chasing a ship
he cannot catch).

### 6.4 🔒 Where piracy now stands

| | |
|---|---|
| ⛔ **M1 — getting UP the side** | **CLOSED NEGATIVE** (§5.1, `CE-14039`): a world-placed ladder gives no way aboard at any offset. ⭐ A **frame-parented** ladder is untested (§5.2) |
| ⚠ **M2 — freeboard** | **a near miss**: the number exists, the refusal path exists, they are not joined. ⭐ Small to add |
| ✅ **M3 — suppressing fire** | **built** |
| ✅ **the approach** | **built** — including the intercept of a moving ship |
| ✅ **the fight aboard** | **built** — `CE-3766` makes a boarding enemy hittable; deck riflemen fire over the side |

⇒ 🔒 **ONE thing stands between this scenario and existing parts: a way up the side.** ⛔ Everything else is built, nearly built, or authoring.

### 5.3 ⛔ The FRAME-PARENTED ladder also gave nothing — ⚠ **with one caveat I could not close**

📐 `zz-ladder-aboard`: the same probe with the ladder carrying an **`Aboard { Frame = her guid, Local = (0, −8, 0), LocalYaw = 0 }`** component — the
frame-parented shape `DESIGN_Undersea_Warfare` §48 points at. ⭐ A scenario CAN name another entity in a component (measured: `dt-mf-motor` sets
`"Vehicle": "<guid>"`), so this was authorable.

```
L1 a LADDER crossing   ⛔ never
L2 aboard at the end    ⛔ no
```

⚠⚠ **The caveat: I did not verify the `Aboard` was APPLIED.** The scenario loaded and ran (not VOID), so the JSON parsed — ⛔ but whether the loader turned that
component into a real carriage, or silently ignored a component scenarios never normally set, **is unmeasured**. ⇒ 🔒 **so this is "no crossing when authored this
way", NOT "a frame-parented ladder cannot work".**

⭐ **What would close it**: assert the ladder's own position tracks her once she moves (if it does, the carriage took; if it does not, the component was ignored and
the probe says nothing). ⛔ Not run.

### 5.4 ✅ **THE CAVEAT IS CLOSED — the `Aboard` was DROPPED AT LOAD, by design** *(ship, `2026-12-27`)*

⭐ **It did not need the run.** The answer is in the component's own declaration and in the loader, and it is **conclusive**:

| 📐 measured, `file:line` | |
|---|---|
| `Aboard` is **`[DataPolicy(NoScenario)]`** | `FDP/Toolkits/Fdp.Toolkits/Terrain/FramedBuildings.cs:35` |
| the loader **drops every non-saveable component**, by name | `ScenarioSerializer.cs` — `if (NotScenarioState(typeId)) { Dropped(compKvp.Key); continue; }` (CE-168), where `NotScenarioState(id) => !ComponentTypeRegistry.IsSaveable(id)` (`:698`) |
| `IsSaveable` is exactly `!NoScenario` | `ComponentType.cs:214` — `_isSaveable[id] = !policy.HasFlag(DataPolicy.NoScenario)` |
| aero's probe really did author it | `scenarios/demos/naval/zz-ladder-aboard/scenario.json` carries `Aboard` |
| ⭐ **and the load WARNED about it** | `EndDrops` logs one `Warn` per dropped type (**CE-3887**: *"the load NAMES what CE-168 drops"*) — ⚠ the evidence was in the log the whole time |

⇒ 🔒 **§5.3 says nothing about frame-parented ladders.** The component never reached the world; the probe measured an unparented ladder for the second time.
⚠ **aero's own caveat was right, and their instinct to doubt the run was the correct one.**

#### ⭐⭐⭐ And it closes more than the caveat — **a scenario can NEVER author `Aboard`**

⛔ This is **not a gap to fill**: the component's own doc gives the reason (`CE-3611`, Decks §7.7) — ⭐ *"it is DERIVED — the walk sets it from the floor under him
on every step — and its frame link is a **NETWORK id, which a load reallocates** (a saved link could name another entity)"*. ⇒ ⭐⭐ **authoring it would be unsound,
not merely unsupported.** ⛔ **So the "lay a parented ladder in the scenario" route is CLOSED — permanently, and for a good reason.** ⚠ Do not retry it.

| ⇒ what that leaves for **P1** | |
|---|---|
| ⭐⭐⭐ **the crossing, retargeted each tick** — the design's own lean, and now the ONLY candidate left | ⭐ `CarrySystem.cs:143-162` is the working precedent (**`CE-3737`**): when a man is seated in a boat but still in the water, `Embarkation.StartOverSide` begins a `LinkTraversal`, and **each tick `c.To = pos` retargets it** before `LinkTraversals.Advance` — *"retargeted each tick — the boat may move"* in its own comment |
| ⚠ **but that precedent ends at a SEAT, and a pirate wants a DECK** | ⛔ `CE-3875` (`EmbarkNodes.cs:165`) refuses a boarding to a vessel with **no seat and no deck**, decided once at the order — so the deck case is where P1 has to join, and it is the same place **P2's freeboard check** belongs |
| ⭐ **the ladder ENTITY may be a red herring** | 📌 Both of aero's routes tried to make a placed ladder serve. ⭐ The precedent needs **no ladder entity at all** — it is a crossing from where he is to where he is going. ⚠ A hooked ladder may be **presentation plus a reach limit**, not a navigation link |

### 5.5 ⭐⭐⭐ **P1's MECHANISM IS BUILT — `TryBeginRampClimb` (CE-3801) — and the "ladder" was the wrong question** *(ship, `2026-12-27`)*

🔒 **User, `2026-12-27`:** *"climbing up a ladder that requires a seat is weird anyway, isnt it? not just pirate wants a deck, everyone climbing up
needs to roof of deck or something"* · *"..or a window of a building"*. ⭐ **That reframing is what found this**, and the code agrees with it twice over.

#### ⛔ Two things this design (and ship's own first reading) had WRONG

| claimed | 📐 measured |
|---|---|
| ⛔ *"the over-the-side precedent ends at a SEAT; a pirate wants a deck"* | 🔴 **FALSE.** `CarKinematicsSystem.TryBeginRampClimb` (`:1194-1228`, **CE-3801**) puts a man **in the water** onto a craft's **lowered ramp** — *"the one water-to-craft climb … his own step then walks up"*. ⭐ **No seat anywhere in it** |
| ⛔ *"the deck destination is only in the enum's doc, not built"* | 🔴 **FALSE.** It is built — in `CarKinematicsSystem`, not `Embarkation`, which is why three greps for `StartOverSide` missed it. ⚠ **A fourth creator existed** |

#### ⭐⭐⭐ What `TryBeginRampClimb` already does — **it is P1's shape, minus the ladder**

| ⭐ | `file:line` |
|---|---|
| a man **in the water** (or out of his depth) who **cannot just step up** — the lip is over `TerrainWorld.StepHeight` | `:1203`, `:1216` |
| gets an **`OverSide` crossing** from where he is **to a point on the frame's ramp** | `:1224` — `Begin(OverSide, at, f.ToWorld(onto), …)` |
| the destination is built in the **FRAME'S OWN COORDINATES** and converted out — `f.ToLocal` / `f.ToWorld` | `:1209`, `:1221-1224` |
| it walks the **per-tick frame poses**, so the craft may be MOVING | `:1205` `_frames`, and `:1526` retargets the crossing |
| ⇒ he ends up **WALKING on the vessel**, not seated | `:1197` *"his own step then walks up"* |

⇒ 🔒 **"a crossing to a walkable surface on a moving hull" is NOT unproven — it ships, and it is how a man boards a landing craft.**
⚠ This **supersedes** `DESIGN_Undersea_Warfare` §48's *"no moving template has a ladder, so this is unproven"* **as far as the CROSSING is concerned**
*(a baked LADDER LINK is still a different thing — see below)*.

#### ⛔⛔ And why a LADDER can never serve a moving hull — **structural, not an oversight**

| 📐 | |
|---|---|
| a ladder link's top is *"the **HIGHEST SURFACE** within the ladder's reach"*, via `TerrainWorld.SurfaceZ` | `LadderLinks.TryPlaced`, `:51-52` |
| ⭐ `LadderLinks` calls the **3-argument** `SurfaceZ` at every site ⇒ `doors: null` ⇒ **`ConsiderFrames` never runs** | `LadderLinks.cs:27,28,51,52`; `TerrainWorld.cs:751`, `:883` |
| ⚠ **and passing `doors` would NOT fix it**: `DoorStates.Frames` is `FramePoses.Of(view, …)` — *"the moving buildings, as this view sees them **this tick**"* | `TerrainObjects.cs:159`, `FramedBuildings.cs:441` |
| ⇒ **a ladder link is a STATIC NAVMESH EDGE baked once; a hull's deck exists only per-tick** | `RecastNavmeshFactory.cs:65` — `LadderLinks.For(world)` at bake |
| ⇒ beside a hull the bake's `SurfaceZ` finds only sea/ground, **below** the foot ⇒ under `MinRiseM` (1 m) ⇒ **no link, at ANY offset** | `LadderLinks.MinRiseM` |

🔒 **That explains aero's five-offset sweep completely, and predicts its futility by construction** — ⛔ no placement can help when the surface up there
is not in the world the bake reads. ⇒ ⭐⭐ **§5.1's result is CORRECT and its reason is now known.**

#### ⇒ ⭐⭐⭐ P1 restated: **generalise the climb's DESTINATION, do not invent a mechanism**

| ⭐ | |
|---|---|
| ⭐⭐⭐ **the seam** | `TryBeginRampClimb` gates on a **lowered ramp** (`f.RampDown`, `RampSin`, `RampAlong/Side/Hinge/Width`). ⭐ P1 wants the same crossing to a **boarding point on the rail**, gated on **reach** instead of ramp plan |
| ⭐⭐ **that is exactly where P2 (freeboard) belongs** | ⭐ the climb already asks *"is the lip more than a step above his feet?"* — **freeboard is the same question with a bigger number**, and a hooked ladder's 6–9 m is the reach that answers it |
| ⭐ **the ladder ENTITY is presentation + a reach number** | ⛔ not a navmesh link. 📌 Both of aero's routes tried to make a baked ladder serve; the built mechanism needs none |
| ⚠ **still unmeasured** | whether a merchant hull is a **frame** with the ramp/deck machinery at all (the Damen LSV has a ramp; a bulker has none), and what a `FramedBuilding`-less vessel offers to stand on |

## 6a. ⭐⭐⭐ THE FOUR ROUTES UP A HULL — **measured, with the user's ruling** *(ship, `2026-12-27`)*

🔒 **User, `2026-12-27`:** *"we can add inner building to whatever ship we will need"* · *"agreed with your lean"* ⇒ ⭐ **route ② for pirates, route ① for
ships that should carry a ladder**, and authoring a ship's inner building is sanctioned.

### ⭐ What ALREADY gets a man from the water aboard — ⛔ none of it was missing

| mechanism | he ends up | gate | proof |
|---|---|---|---|
| `Embarkation.StartOverSide` (`CE-3737`) | **in a SEAT** (embarked) | `IsBoat` | ✅ **`tut-50-boarding-by-sea`, 22 / 22 + golden** — `A2 LinkTraversal.Kind == "OverSide"`, `A3 embark is true` |
| `CarKinematicsSystem.TryBeginRampClimb` (`CE-3801`) | **WALKING**, via a lowered ramp | `f.RampDown`, ramp plan | shipping — how men board a landing craft |
| `LadderLinks` (`CE-3721` / `CE-3723`) | a **roof, or through a window** | a baked navmesh link | ✅ `LadderTests.CE3721_…FromTheGroundInFrontToTheRoof` |
| ship interiors | **stairs** between decks | — | `small-ship-decks` carries `stairs: 1`; 6 ship templates are inner buildings |

### ⭐⭐ The four routes, and what each costs

| # | route | ⭐ gives | ⛔ costs |
|---|---|---|---|
| **①** | **a ladder authored into the ship's INNER BUILDING** *(the user's)* | ⭐⭐ a real `NavPolyFlags.Ladder` link **carried with her**, and **PATH-PLANNABLE** — a man can route up it | baked **once per template, cached for the process** ⇒ models *"this ship type has a pilot ladder"*, ⛔ not *"a pirate hooks one on now"* |
| **②** | **extend `TryBeginRampClimb`'s DESTINATION** — same crossing, same frame-local retarget, a rail point instead of a ramp plan, gated on **REACH** | ⭐⭐⭐ the dynamic hook-on, **no re-bake**; ⭐ and it is exactly where **P2 (freeboard)** belongs — the code already asks *"is the lip more than a step above his feet?"*, and freeboard is that question with a bigger number | steered, not planned (behaviour must bring him to the boarding point) |
| **③** | the `IsBoat` **seat** path | proven, cheapest | ⛔ wrong: a boarder should **walk the deck**, not take a seat; and it is gated to boats |
| **④** | a **world-placed** ladder beside the hull | — | ⛔⛔ **DEAD, and explained** (§5.5): a ladder link is a static navmesh edge baked from `TerrainWorld`; beside a hull the bake finds only sea, below the foot, under `MinRiseM` ⇒ **no link at any offset** |

### ✅ ROUTE ① IS MEASURED — **it works, and it has ONE authoring requirement**

📐 **`LadderTests.CE16031_ALaddersLink_BakesIntoAMovingFramesOwnMesh`** (new; the ladder feature's own suite, 13 / 13 green). It measures the whole chain —
`FramePieces.Of(assets, template)` → `.NavWorld` → `LadderLinks.For(...)`, **the same call the world bake makes**:

```
links = 1      foot = (8.60, -50.00, 3.00)      top = (7.40, 6.00, 3.00)
```

| ✅ the capability | ⛔ the constraint |
|---|---|
| ⭐⭐⭐ **the TOP lands on the template's own roof** — `7.4 / 6.0 / 3.0`, **the identical coordinates `CE3721` asserts for the WORLD bake of the same ladder** ⇒ a ladder authored into a ship's inner building gives a real, carried ladder link in her own mesh. ⭐ Control: `house-2f` (no ladder) bakes **none** | ⛔⛔ **the FOOT binds to the SCRATCH WORLD'S GROUND** (`-GroundDepth`, measured **−50**), which `Expand()` sets far below so the template's own floors are the only walkable surfaces. ⚠ **It is NOT the frame's base plane** ⇒ **a ladder's foot has nothing to stand on unless the TEMPLATE provides a floor there** |

⇒ 🔒 **THE AUTHORING RULE THIS SETTLES:** 📌 `damen-lsv-deck` is `frameZ 3.7`, **one** storey, `roof: "none"` — it begins **at the deck**, so a boarding ladder
down her side would foot at **−50**. ⭐⭐ **A ship that is to be boarded by ladder needs her inner building to reach DOWN TO THE WATERLINE**, so the foot has a
level. ⭐ The user has sanctioned exactly that (*"we can add inner building to whatever ship we will need"*).

⚠ **Still not measured:** whether a man in the water can ENTER that frame-local foot — he is not on the frame's mesh until something carries him there, which is
route ②'s job. ⇒ ⭐ **① and ② compose: ② carries him to the foot, ① carries him up.** ⛔ Neither alone is the whole boarding.

## 6b. ⭐⭐⭐ ROUTE ② — **the SIDE CLIMB: `TryBeginSideClimb`** *(ship, `2026-12-27`; `build-state: BUILDING`)*

🔒 **User:** *"build the dynamic one"*. ⭐ The design's own lean, and now the only route that serves an opportunistic boarding.

### The classes — ⭐ **everything but one method already exists**

```mermaid
classDiagram
    class CarKinematicsSystem {
        +TryBeginRampClimb(repo, entity, at, target) bool
        +TryBeginSideClimb(repo, entity, at, target) bool
        -BoardingReachM float
    }
    class FramePose {
        +ToLocal(world) Vector3
        +ToWorld(local) Vector3
        +BoxHolds(world, margin) bool
        +RampFloorAt(local, out z) bool
        +Pieces FramePieces
    }
    class FramePieces {
        +Local
        +ConsiderPieces(x, y, z, hull, doors, ref floor, ref low, ref solid)
    }
    class LinkTraversals {
        +Begin(kind, from, to, flags, t) LinkTraversal?
        +Advance(ref c, dt, out on, out facing) bool
    }
    CarKinematicsSystem --> FramePose : walks _frames each step
    FramePose --> FramePieces : its template
    CarKinematicsSystem --> LinkTraversals : OverSide crossing
    note for CarKinematicsSystem "TryBeginSideClimb is the ONLY new member.
    Everything else is the ramp climb's own machinery (CE-3801)."
```

⭐ **What the picture shows that prose hid:** the new capability is **one method on an existing class** — ⛔ no new component, no new system, no new crossing kind, no bake. ⭐ `FramePieces.ConsiderPieces` is the general *"what is the deck z at this local point"* query (`TerrainWorld.FloorFrameAt` already uses it); the ramp climb only ever asked the **ramp-specific** `RampFloorAt`.

### The sequence

```mermaid
sequenceDiagram
    participant W as walker step
    participant S as CarKinematicsSystem
    participant F as FramePose
    participant L as LinkTraversals
    W->>S: TryBeginRampClimb(at, target)
    S-->>W: false (no lowered ramp)
    W->>S: TryBeginSideClimb(at, target)
    S->>S: in water? not already Aboard? in the fight?
    loop each frame near him
        S->>F: BoxHolds(at)
        S->>F: me = ToLocal(at)
        S->>F: deck z at the point just INBOARD of him
        S->>S: rise = deckZ - me.Z
        alt rise <= StepHeight
            S-->>W: false (he wades/walks up)
        else rise > BoardingReachM
            S-->>W: false (FREEBOARD refuses him)
        else
            S->>L: Begin(OverSide, at, ToWorld(onto))
            L-->>S: crossing
            S-->>W: true
        end
    end
```

⭐ **Caption:** the **two refusals are the design**, and they are the same question asked twice — *"is the rise more than a step?"* (else he just walks) and *"is it more than his reach?"* (else the freeboard beats him). ⇒ **P2 is not a separate feature; it is this method's upper bound.**

### ⚠ What this slice does NOT do — stated so nobody reads more into it

| | |
|---|---|
| ⛔ **the reach is a CONSTANT**, a man's own haul-over-the-gunwale | ⭐ a hooked ladder's 6–9 m (§1) is the **next slice**, sourcing the reach from the boarder's kit — ⚠ until then a laden bulker still refuses him, which is CORRECT but not yet the pirate scenario |
| ⛔ steered, not planned | ⭐ no navmesh link ⇒ behaviour must bring him alongside; that is route ①'s advantage and why they compose |

### ⛔⛔⛔ THE NODE-ROLE SPLIT — **the climb is MUSCLE; the intent to board is BRAIN** *(user, `2026-12-27`)*

🔒 **User, verbatim:** *"keep on mind: all movements are on muscle , decision logic and intents are on brain"*.

⭐⭐ **`CarKinematicsSystem` IS the muscle**, and the ramp climb already states the rule in its own comment — *"the MUSCLE sees it (this node owns his
position — checked above — and reads the water, `R-2037`: **never the boarding node**)"*.

| ⭐ so `TryBeginSideClimb` obeys it BY CONSTRUCTION | |
|---|---|
| ⭐⭐⭐ **it never decides to board** | ⛔ it starts no climb on its own initiative. ⭐ It fires only when the man's **own movement target** (`target`, set by the brain) already lies **inboard** of the side — exactly as the ramp climb tests *"his way is over the ramp"* |
| ⭐⭐ **it owns only the MOVEMENT** — the crossing and the step up | ⭐ the decision *"board that ship"* stays a brain intent (an `Embark` order, a behaviour), and reaches the muscle only as a target |
| ⭐ **it reads the water and his position**, which this node owns | ⛔ never another node's state (`R-2037`) |

⇒ ⚠ **A reviewer's checkable test:** if the method can be made to start a climb for a man whose target is NOT aboard, it has taken a decision and is wrong.

### ✅ §6b AS BUILT — `CE-16032` *(ship, `2026-12-27`; `build-state: BUILT`)*

⭐ **One new method, as the class diagram said** — `CarKinematicsSystem.TryBeginSideClimb`, beside `TryBeginRampClimb`, tried after it at the same call site.
⛔ No new component, no new system, no new crossing kind, no bake. ⭐ Rails: `FrameReaderTests.CE16032_…ClimbsOverHerSide_OrHerFreeboardRefusesHim`
(3 rows, **51 / 51** in that suite).

#### ⛔⛔ TWO DEVIATIONS FROM §6b's PICTURE — **both found by the RED-PROOF, and both were real defects**

| # | what the first build did | 📐 what the red-proof measured |
|---|---|---|
| **①** | the frame search used the ramp climb's `BoxHolds(at, 2f)` | ⛔ **the 2 m box margin pre-empted the reach**: a deck further above him than the margin was skipped before the freeboard rule was ever asked ⇒ **the reach could never be the binding constraint.** ⭐ Fixed: `BoxHolds(at, BoardingReachM + 1f)` — the search must be WIDER than the reach it gates on |
| **②** | the deck was probed as `SurfaceZ(goal, me.Z + BoardingReachM)` | ⛔⛔ **the hint WAS the gate**: a deck above his reach is simply **not found** (`SurfaceZ` answers the scratch ground −50), so the *"no deck here"* branch refused him and **`if (rise > BoardingReachM)` was DEAD CODE** — deleting it changed nothing and the rail still passed. ⭐ Fixed: probe at `FreeboardProbeM` (25 m, over any hull §1 names) and let the REACH decide |

🔒 **Neither was visible from a green rail.** ⚠ The first mutation ran against ① and the suite stayed green; it was the SECOND mutation, after ① was fixed, that
still stayed green and forced the instrumented read which found ②. ⇒ ⭐⭐ **a refusal rail that passes is worth nothing until the thing it refuses is removed and
it goes red** — here it took two rounds to earn it. 📌 With the guard removed the row now reads *"climbed True, expected False"*.

⇒ ⭐ **The design's own claim — *"the two refusals ARE the design"* — was right, and the first build had only ONE of them actually wired.**

#### ⚠ What is built, and what is NOT

| ✅ built | ⛔ not yet |
|---|---|
| the crossing to a point on her **own floor** (frame-local, retargeted by the existing step) — he ends up **walking** aboard | ⛔ the **ladder-sourced reach**: `BoardingReachM` is **1.8 m**, a man's own haul-over. ⚠ A real merchant (4–15 m, §1) is refused — **correct, and not yet the pirate scenario** |
| **freeboard refuses him** above the reach, now genuinely (red-proved) | ⛔ a scenario (`R-4277`): this slice ships rails, not a feature test |
| the **MUSCLE/BRAIN** split: the climb fires only where his own target already lies aboard | — |

### ✅ §6b's SCENARIO — `pc-side-climb` *(ship, `2026-12-27`; R-4277)*

⭐ `scripts/scenario-regression.sh pc-side-climb` → **PASS 4 / 4**, 90 s sim. A man in the water beside a landing craft with **no lowered ramp** climbs
**over her side** and ends up **walking her deck**.

```
PASS (C) he starts in the water — swimming, not standing on her      (t 0.25 s)
PASS (F) he climbs over her side by the one water-to-craft crossing  (t 6 s)
PASS (F) and ends up ABOARD her, walking her deck                    (t 90 s)
PASS (R) he is never aboard her before he has climbed
```

#### ⛔⛔ THE FREEBOARD REFUSAL IS **NOT** PROVEN BY A SCENARIO — **two measured reasons, and the rows that found them**

⚠ It is **rail-proved and red-proved** (`FrameReaderTests.CE16032`), ⛔ **but no scenario can stage it today**, and both reasons were found by rows that FAILED:

| 📐 measured `2026-12-27` | |
|---|---|
| ⛔ **a floating vessel SETTLES to her water line** ⇒ her freeboard cannot be staged by authoring her z | 📌 a craft authored **1.5 m up** ended at her line — the `(DIAG)` row *"still riding 1.5 m up at the end"* **failed**, and with it both men were on identical craft and both climbed, **correctly** |
| ⛔ **the catalogue's genuinely high-sided ships are refused EARLIER, by a BRAIN-level rule** | 📌 the cruise ferry (deck 2.13 m): `EmbarkNodes` logged *"not at a quay (its ramp's foot is over water) — refused, he holds"* ⇒ he never swam, so the muscle's gate was never reached |

⭐⭐⭐ **AND THE FIRST VERSION OF THIS SCENARIO PASSED 5 / 5 WHILE PROVING NEITHER.** Its companion row — *"the high man really does reach her side"* — read
`close … within 12 m` of a point he **spawned** 8 m from, so it passed at **`t 0 s`**: §3a's once-row trap exactly, in a row written the day after §3a was written.
⇒ ⭐ **tightening that ONE row to a point at her hull turned a green scenario red and exposed both facts above.** 🔒 **A refusal row is worth nothing without a
companion that proves the subject actually tried** — and the companion must be checkable against `t`.

⇒ ⭐ **What would prove it:** a vessel whose freeboard is high **by her own hull** (not by staging) and whose embark is not refused at the order — i.e. the
ladder-reach slice, where the reach comes from the boarder's kit and a real merchant is the subject.

### ⚠ §6b's GATE, done the way the house rule says *(ship, `2026-12-28`)*

⛔ **I spent several runs counting the WHOLE `Fdp.Toolkits.Tests` suite, and the count was never evidence**: **23 → 44 → 28 → 50** across four runs of the
same tree (the 44 was measured while scenario runs were booting editors on the same machine — ~16 of it was contention).
🔒 **`CLAUDE.md` already rules on exactly this**: *"`Fdp.Toolkits.Tests` needs no coordinator run at all — `DEBT-AIB-030`: seven distinct tests, the identity
ROTATES between runs. **Neither a red nor a green is evidence**; the implementation session confirms by `--filter`/namespace and says so."*

⇒ ⭐ **The confirmation that counts**, every class `TryBeginSideClimb` can reach (a man in water meeting a frame):

| filter | |
|---|---|
| `FrameReaderTests` | ✅ **51 / 51** (it holds CE-3801's ramp climb and CE-16032's own rows) |
| `CarrySystemTests` | ✅ **30 / 30** (CE-3737, aboard from the water) |
| `EmbarkationTests` | ✅ **25 / 25** |
| `VehicleOpeningsTests` | ✅ **16 / 16** (CE-3801's ramp-closing guard) |
| `LadderTests` | ✅ **13 / 13** (incl. CE-16031, the frame-ladder bake) |

⭐ **135 / 135.** ⚠ And the reason the narrow set is sufficient is itself measured: the method only runs for a **pedestrian in water within a frame's reach
box**, and it is called **after** the ramp climb declines — so no test outside those classes can reach it.

### ✅ `CE-16037` AS BUILT — **the brain no longer refuses a man in the water** *(ship, `2026-12-28`; user approved)*

⭐ **One guard, and it was an EXISTING ruling that the sibling branch never got.** `EmbarkNodes`' berth branch now reads
`p.Role == Passenger && !InTheWater(world, self) && DeckNodes.OverTheRamp(…)`.

🔒 **The basis is not new policy:** `CE-19039` / `DESIGN_Gangway` **G-6** already rules — *"a MAN ashore goes aboard a ship over her gangway first; ⛔ **not one in
the water (he climbs over the side)**"* — and `CgfNodes.cs:329` already applies it to the **gangway** branch. ⇒ ⭐ the **ramp/berth** branch was simply missed, so a
swimmer beside a ship whose ramp's foot is over water was **refused and held, with no water-side route tried at all**.
⚠ `InTheWater` reads the muscle's own `StanceStatus.Swimming` — ⛔ **never the water** (`R-2037`: the brain reads no terrain), the same test `CgfNodes` makes.
⚠ A man **WADING** is not swimming, so he still takes the ramp route — which is right: he can walk up it.

#### ⭐⭐⭐ And landing it immediately exposed a DEFECT IN `CE-16032` — **`CE-16038`**

📐 With the refusal gone, a swimmer ordered aboard the **cruise ferry** (`cinderella-garage`, `frameZ` **2.13 m**) reaches her and **climbs aboard at t 6 s**,
though `BoardingReachM` is **1.8 m**.

| ✅ it was the SIDE climb that ran, not the ramp climb — proved, not assumed | |
|---|---|
| the discriminating row *"(DIAG) her stern ramp is DOWN"* **FAILED** | ⇒ her ramp is UP, and `TryBeginSideClimb` skips any frame whose ramp is down ⇒ **mine fired** |
| ⇒ ⛔ `if (rise > BoardingReachM) continue;` **did not refuse a 2.13 m deck** | 🔴 a real defect, filed as `CE-16038` |

⚠ **Leading hypothesis, NOT measured:** the gate probes the deck **at his own target**, and the Cinderella carries an **8.86 m garage** — a target mapping into her
interior may find a **low surface** honestly within reach. ⇒ ⭐ the gate may be reading **the wrong surface**, not computing the wrong number.

🔒 **And this is the shape `R-4277` exists for:** `FrameReaderTests.CE16032` is **green and red-proved** on a simple craft. ⇒ ⭐⭐ **the rails prove the guard WORKS;
the scenario proves it does not SUFFICE** — a real ship's interior is the case no rail staged. ⛔ `pc-side-climb` therefore keeps its four proven rows and does
**not** carry the freeboard claim.

#### ⭐ `CE-16037`'s GATE — the cross-lane edit's own rails *(ship, `2026-12-28`)*

| | |
|---|---|
| `Hrot.SimHost.Tests` `--filter EmbarkNodesTests` — **the feature's own suite** (`T-1`) | ✅ **37 / 37** |
| the whole `Hrot.SimHost.Tests` project | ⏳ running at the time of writing; its result goes in the next commit, **not claimed here** |

⚠ **Why the narrow one is the meaningful row:** the guard changes exactly one branch of `EmbarkNodes`, and `EmbarkNodesTests` is that file's own suite — ⛔ a
green there is the evidence `T-1` asks for, and the project-wide run is corroboration, not the proof.

### ⛔⛔⛔ `pc-side-climb` WAS PROVING THE WRONG MECHANISM — **and instrumenting it found a user-visible defect** *(ship, `2026-12-28`)*

📌 The user watched the Unreal render and said the men *"started their climb visually at least 1 meter far from the side … floating in the air."* Chasing it
instrumented **every** creator of an `OverSide` crossing in a live run. The result overturns this design's own scenario claim:

| creator | fired in `pc-side-climb` |
|---|---|
| `CE-16032` `TryBeginSideClimb` — **what §6b claims the scenario proves** | ⛔ **ZERO** |
| `CE-3801` `TryBeginRampClimb` | ⛔ **ZERO** |
| `CE-3737` `Embarkation.StartOverSide` (the SEAT climb) | ✅ **both men** |

⇒ 🔒 **`pc-side-climb`'s `(F)` rows never exercised the side climb.** ⭐ The cause is a weakness in the ROW, not in the run: `LinkTraversal.Kind == "OverSide"`
is shared by **at least four** mechanisms — the seat climb, the ramp climb, the side climb, and a **shore link** (`DotRecastNavmeshProvider:629`). ⛔ A cue on the
KIND cannot tell them apart. ⚠ **This is the same shape as the `t 0 s` companion row**: a green row that measured something other than what it claimed.

⭐ **What the instrumentation found on the way** — `CE-16039`: `BoardFromWaterM` is a **minimum** with no maximum, so a man **16 m** and another **80 m** from his
seat were each handed a crossing they fly. ⇒ **the user's "way too far" is real and bigger than the camera showed.**

| ⇒ what this design must now say | |
|---|---|
| ⛔ **§6b's scenario line is WITHDRAWN**: `CE-16032` is **rail-proved only** (`FrameReaderTests`, red-proved) | ⭐ the rails were always the real evidence; the scenario added confidence it had not earned |
| ⭐ **a scenario that means to prove the SIDE climb must distinguish the mechanism** — the kind alone cannot | ⚠ unsolved: the grammar has no cue for *which* code began a crossing. ⭐ The cheapest honest route is a vessel with **no ramp and no seat**, so only the side climb can serve |
| ⭐ `CE-16032`'s proximity fix (`CE-16039`'s shape, applied to the side climb) is kept | it prevents the same defect in the new path, whatever is decided for `CE-3737` |

### ✅ `CE-16040` — **the climb is STEEP now; the "ramp at 45 degrees" is gone** *(user, `2026-12-28`)*

🔒 **User, verbatim, watching the Unreal render:** *"i saw this 'ramp walk to the seat' also if man was on board and walked to the gunner seat which was higher
than the ship board, so it seems to be same; man was float-walking. much steeper climb would be apreaciated in both cases as there is no visual ramp."*

⭐⭐ **The second sighting is what identified the bug**: the same float-walk **aboard**, with no water anywhere, proved it was the CROSSING'S PATH and not
anything about boarding from the sea. ⇒ one shape, in `LinkTraversals.At`, serving both.

| 📐 the defect, measured by the red-proof | he moves this far across **while rising 2 m** |
|---|---|
| 1 m span (at the hull) | 0.25 m — ⚠ **fine, and this is why it went unnoticed for so long** |
| **4 m span — the GUNNER SEAT the user saw** | 🔴 **1.00 m** |
| 16 m span (from the water) | 🔴 **4.00 m** — the *"45 degree ramp"* |

⛔ **The cause: the rise was a SHARE of the span** (`0.25f * (t / Rise)`), so **the longer the crossing the shallower the ramp.**
⭐ **The fix: a fixed short distance in metres** — `LinkTraversals.ClimbSpanM` (0.35 m): he goes up **where he is**, then walks. ⭐ Steep at any span, and it is
the shape the **LADDER** arm already had (mount, straight up the rungs, dismount) — ⛔ the `OverSide` arm was the odd one out.

⚠ **`CE-16039` (the 16 m and 80 m crossings themselves) is NOT fixed by this** — a steep climb followed by an 80 m glide is still wrong. ⭐ But the two are now
separable: this one is the LOOK, that one is the DISTANCE, and the distance one cannot be fixed by a bound alone (see its row).

### ✅ `CE-16042` — **the climb starts AT HER SIDE** *(user, `2026-12-29`)*

🔒 **User:** *"they need to start climbing when at the side of the boat."*

📐 **The log and the camera agreed to the centimetre:** instrumenting the moment the crossing begins gave **`to-hull-side 0.98 m`** — exactly the *"at least 1 meter"* the user had reported from the Unreal render a day earlier.

| | |
|---|---|
| ⛔ **cause** | he is seated when within boarding range of her **ORIGIN** (`4.98 m` there), so he stops swimming ~1 m short and climbs from open water |
| ⚠ **and `CE-16040` sharpened it** | a steep rise starts **where he is** ⇒ a start in open water now shows plainly, where the old shallow ramp hid it. ⭐ **A fix can make the next defect visible — that is the system working, not a regression** |
| ⭐ **fix** | the crossing starts from her **boarding point**, within `CarrySystem.StartSnapM` (2.0 m) and only when it is nearer. ⛔ It corrects a START, never a carry across unswum water |
| ✅ **measured after** | `0.98 m → 0.00 m`, and he still boards (`pc-side-climb` 4/4) |

⚠ **Two defects looked like one on camera** — ⭐ **where the climb STARTS** (`CE-16042`, fixed) and **where it ENDS** (`CE-16039`, the 16 m / 80 m run to a seat far along a hull, **still open**).

### 🔵 `CE-16039` — **the climb ENDS at the seat, which is why a man flies 80 m up a long hull** *(ship, `2026-12-30`; `build-state: READY-TO-BUILD`)*

⭐ `CE-16042` fixed where the climb STARTS. ⛔ This is where it ENDS, and it is the other half of the same thing the user saw.

#### ⭐⭐ The cause, measured

📐 `CarrySystem.cs:161` — `StartOverSide(repo, p, start, pos)` — and **`pos` is the SEAT POSE** (`EmbarkedStateSystem.SeatPose`, `CarrySystem.cs:137`).
⇒ 🔒 **the crossing is a straight line from the water to the seat.** ⭐ On a speedboat the seat is at her side, so it looks right; ⛔ on a **130 m hull
whose seat is 80 m along**, the man climbs out of the water and **flies the length of the ship** — the *"16 m / 80 m flight"* of the tracker row.
⚠ The crossing is deliberately retargeted each tick (the boat moves), so this is by design, not a slip.

```mermaid
graph LR
  W["man in the water"] -->|"OverSide crossing — TODAY: straight to the seat"| S["his seat, 80 m along the hull"]
  W -->|"⭐ PROPOSED: climb to the rail beside him"| R["the rail / boarding point, at deck height"]
  R -->|"then WALK, by the existing aboard machinery"| S
```

#### ⭐⭐⭐ The lean — **split it by whether men can WALK ABOUT aboard her, a test that already exists**

| her kind | the test | the climb ends at |
|---|---|---|
| ⭐ a walkable ship (a framed deck) | `VehicleCabins.Of(repo, vehicle) != null` — ⭐ it already means *"a vehicle men walk about in"* (`VehicleCabins.cs:27`, `PathsAboard`) | ⭐⭐ **the RAIL beside him** (`Embarkation.BoardingPointForSeat`, built and unwired for exactly this — `CE-16039`'s own seam), then the EXISTING aboard-walking takes him to his seat |
| ⭐ a small boat (no walkable deck) | the same test, null | ⛔ **unchanged** — the seat, as today. 📐 All three points coincide there, so there is nothing to fix |

| why this shape | |
|---|---|
| ⭐⭐ **it changes nothing where nothing is wrong** | a speedboat keeps today's behaviour exactly ⇒ `pc-side-climb` 4/4 must stay 4/4 |
| ⭐⭐ **it reuses two existing seams** | the walk-about test, and `BoardingPointForSeat`, which was built, railed and KEPT UNWIRED awaiting this decision |
| ⚠ **the risk it carries** | he becomes a walking passenger mid-crossing: the handover from `LinkTraversal` to aboard-walking is the part to design carefully, and `StandUpAboard` (`CE-3759`) is the precedent to copy |
| ✅⭐⭐ **MEASURED `2026-12-30`, and the split is REAL** | `assets/buildings/damen-lsv-deck.building.json` and `cvn65-flight-deck.building.json` both carry **`pathsAboard: true`** ⇒ a big vessel HAS a walkable deck. ⛔ `pc-side-climb` holds only a **Low Craft (TKB 158)**, which has no such deck ⇒ the small-boat arm is the one that scenario exercises, and it is UNCHANGED. ⇒ 🔒 **the lean's test discriminates exactly as intended** |
| ⚠ **the correction that came with it** | ⛔ I had written *"the 130 m hull in `pc-side-climb`"* — **she is not in that scenario at all.** The 80 m flight was seen on a different vessel; ⇒ **the build needs a scenario with a WALKABLE-DECK ship**, and `pc-side-climb` cannot prove this row either way |

#### ⛔⛔⛔ `2026-12-30` — **THE FIXTURE FOUND A BIGGER DEFECT: a swimmer CANNOT BOARD a walkable-deck ship AT ALL**

⭐ `scenarios/tests/pc-deck-climb` is `pc-side-climb` with a **Damen LSV (163)** in place of the Low Craft — the first fixture that can exercise this row.
📐 **Measured: *"he gets aboard her at all"* FAILS.** ⇒ 🔒 **the 80 m flight does not even reproduce here, because boarding never happens.**

| ⇒ what this changes | |
|---|---|
| ⛔ **my design's premise above is INCOMPLETE** | it assumed the climb happens and only ENDS in the wrong place. ⭐ On the one vessel class the fix targets, **there is no climb to re-aim** |
| ⭐⭐ **and it likely JOINS `CE-16038`** — *"the freeboard gate let a man onto a 2.13 m deck"* | 📐 the LSV's main deck is **z +3.7** (`NedTkbCatalog.cs:2891`). ⇒ **the freeboard gate is the common mechanism**: too low and a man boards what he should not (`CE-16038`), too high and he cannot board what he should (here). ⛔ **One gate, two rows, opposite symptoms** |
| ⚠ **so where was the user's 80 m flight?** | ⛔ **not measured.** It was on a vessel he COULD board — ⇒ **find that vessel before building either fix**, because the two rows may be one |
| ⚠ **the fixture's second row is VACUOUS** | *"he ends near where he started"* passes **because he never moves.** ⭐ Labelled so in the file — ⛔ it proves nothing until the first row is green |

#### ⛔⛔⛔ `2026-12-30`, ONE HOUR LATER — **I WAS WRONG TWICE ABOVE. `pc-deck-climb`'s refusal is CORRECT, and the walking-aboard climb ALREADY EXISTS**

⚠ **Withdrawing the section above**, and the design before it, on measurement.

| what I claimed | what the code says |
|---|---|
| ⛔ *"a swimmer CANNOT BOARD a walkable-deck ship — a bigger defect"* | ✅ **CORRECT BEHAVIOUR.** `CarKinematicsSystem.TryBeginSideClimb` (`CE-16032`): *"**the two refusals ARE the design**: under a step he wades up; over his reach (his own, or his LADDER's) **her freeboard beats him**"*. 📐 `OwnReachM` **1.8 m** vs the LSV's deck at **z +3.7** ⇒ ⭐ **a man cannot haul himself 3.7 m unaided, and should not.** ⛔ My fixture simply gave him no ladder |
| ⛔ *"the fix: make the climb end at the rail, then WALK — a new build"* | ⭐⭐⭐ **IT ALREADY EXISTS.** The same `TryBeginSideClimb` lands him *"to a point on the frame's own floor … so he ends up **WALKING aboard, never seated**"* ⇒ 🔒 **the seam law again: the thing I proposed building is built, and under-adopted** |
| ⛔ *"the freeboard gate is the common mechanism with `CE-16038`"* | ⚠ **unproven** — plausible, but I inferred it from a failure that was not a failure |

#### ⭐⭐ So what `CE-16039` actually is, restated

⭐ **Two routes to a deck exist**: `TryBeginSideClimb` (`CE-16032`, muscle, ends WALKING, reach-gated) and `CarrySystem:161` → `StartOverSide` (`CE-3737`,
ends SEATED at the seat pose, **not** reach-gated). ⇒ ⭐⭐ **the 80 m flight is the SEATED route firing where the WALKING one belongs.**
⇒ 🔒 **the question is no longer "build a walk-aboard climb" but "why is the seated route chosen here?"** — ⛔ and `ruling 9` says the answer is not a third
implementation.

⭐ **Next measurement:** in a run where the flight happens, which of the two fires, and why the other does not *(reach? `Aboard`? the man's target not being
on her deck — the muscle's own precondition?)*. ⛔ **Not another fixture until that is known.**

#### ⭐⭐⭐ `2026-12-30` — **THE PICTURE, after three of my own claims were withdrawn.** Measured vs read, kept apart

⚠ **A third correction first:** I wrote that `pc-side-climb` holds *"only a Low Craft, which has no walkable deck"*. ⛔ **Both halves are wrong.**
📐 TKB **158 is `Ship_CarFerryLct`** — a car ferry — and its `lct-cardeck` carries **`pathsAboard: true`**. ⇒ ⭐ **that scenario DOES have a walkable-deck
vessel, and it DOES exercise this row** (the tracker's own *"to-seat 16.17 m"*).

| # | fact | how I know it |
|---|---|---|
| ① | **two routes to a deck exist** — `TryBeginSideClimb` (`CE-16032`: muscle, reach-gated, ends **WALKING**) and `CarrySystem:161 → StartOverSide` (`CE-3737`: ends **SEATED** at the seat pose, not reach-gated) | ⭐ **read**, both files |
| ② | in `pc-side-climb` the **SEATED** route fires | ⭐⭐ **MEASURED** `2026-12-28` by instrumenting every `OverSide` creator in a live run |
| ③ | her deck is walkable, so ① is available to her | ⭐⭐ **MEASURED** today: `lct-cardeck` `pathsAboard: true` |
| ④ | ⭐ **the likely selector: the walking climb fires *"only where the man's OWN TARGET — set by the brain — already lies on her deck"*.** A man boarding AS A PASSENGER has a **SEAT** for a target, not a spot on deck ⇒ the muscle excludes him and the seated route takes him | ⛔⛔ **READ, NOT MEASURED** — this is the one load-bearing claim still unproven, and it is exactly the kind I have been wrong about three times tonight |

⇒ ⭐⭐ **If ④ holds, `CE-16039` is not a bug in either route**: it is that *"board her"* is expressed as *"sit in seat N"*, and a seat 16 m away is then flown to.
⇒ 🔒 **The fix would be about what the ORDER asks for, not about the crossing** — and that is a design question for the user, ⛔ not a thing to build tonight.

⭐ **The one measurement that settles ④:** log the man's target at the tick `StartOverSide` fires in `pc-side-climb`. ⛔ Until then, ④ stays marked READ.

#### ⭐⭐⭐ `2026-12-30` — **④ SETTLED FROM THE CODE, and it is NOT what its doc comment says: the two routes RACE, and the seated one has a far looser gate**

⚠ I had taken ④ from `TryBeginSideClimb`'s **prose** (*"only where the man's OWN TARGET already lies on her deck"*). ⭐ Reading the **conditions** gives a
sharper and different answer.

| the walking climb — `TryBeginSideClimb` | the seated climb — `CarrySystem:161` |
|---|---|
| ⛔ `dx² + dy² > `**`StartReachM² (0.6 m)`**` ⇒ continue` — ⭐⭐ **he must be within 0.6 m of the deck sample** | ⭐ `Distance(here, pos) > `**`BoardFromWaterM (1.0 m)`** ⇒ **fires** — ⛔ **no proximity gate at all; the FURTHER he is, the more it applies** |
| ⛔ `deck < NoDeck ⇒ continue` — *"the BRAIN did not send him aboard"* | ⛔ none |
| ⛔ `rise > reach ⇒ continue` — the freeboard refusal (`CE-16032`) | ⛔ **not reach-gated**: it flies him up whatever her side |

⇒ 🔒 **The seated route's gate is the OPPOSITE of the walking route's**: one needs him almost touching her, the other needs him at least a metre off.
⇒ ⭐⭐ **A man swimming in from 16 m is outside the walking climb's 0.6 m and inside the seated route's condition — so the seated route takes him, every
time, and flies him to his seat.** ⛔ That is `CE-16039`, and it is a RACE between two gates, not a bug inside either crossing.

| ⭐ what this makes the fix | |
|---|---|
| ⛔ **not** a new crossing, ⛔ **not** re-aiming `StartOverSide` blindly | both were tried and reverted (`2026-12-28`) — now it is clear why: they treated the symptom |
| ⭐ the question is **which gate should own a man who is 16 m out** | ⭐ he should SWIM to her side first *(entering the walking climb's 0.6 m)*, and only then climb — ⇒ the seated route's job shrinks to vessels with **no** walkable deck |
| ⚠ **still not measured in a live run** | ⭐ ② already measured that the SEATED route fires; this section says WHY from the two conditions. ⛔ A live log of both gates at the deciding tick would close it completely |

#### ⭐⭐⭐ HOW THE THREE-SEGMENT BOARD IS CONTROLLED — **nothing owns the sequence** *(user asked, `2026-12-30`)*

> 🔒 **User:** *"Which part of the simulation system is planning those three movements … Is there any state machine for that? Is it implemented by muscle, everything, or is the brain included somehow?"*

| segment | driver | where its state lives |
|---|---|---|
| ① **swim to her side** | ⭐ **BRAIN** — `EmbarkNodes.Embark` (a BTree node): picks `BoardingPoint`, runs `TryInterceptAim` for a moving vessel, issues `LocomotionMoveTo` with `BoardingWaterMask` so the walk may SWIM | the node's own params: `Walking`, `WalkTo`, `Walks`, `MaxWalks` — a small retry machine |
| ② **climb her side** | ⭐ **MUSCLE** — `CarKinematicsSystem.TryBeginSideClimb`, whose own header says *"MUSCLE, NOT BRAIN … this takes NO decision to board"* | a **`LinkTraversal` component on the man** |
| ③ **hop to the seat** | ⭐ **MUSCLE** — `CarrySystem:161` → `Embarkation.StartOverSide` | the SAME `LinkTraversal` component |

⭐ **The crossing is a COMPONENT, not a plan**: `LinkTraversal { Kind, Phase, From, To, seconds }`. `LinkTraversals.Advance` moves him along it each tick;
at its end the component is removed and `OffMeshTraversalEndedEvent` fires. ⚠ **Two** systems call that one `Advance` — `OffMeshLinkDetectionSystem` (the
ordinary walker and crowd) and `CarrySystem`, which also **retargets `To` every tick** because the boat moves.

| ⛔⛔ **the structural fact behind `CE-16039`** | |
|---|---|
| ⭐ **a man holds at most ONE `LinkTraversal`** — both creators guard on `HasComponent<LinkTraversal>` | ⇒ the segments are sequential **by OCCUPANCY, not by design**: whichever system's condition fires first claims the slot, and the two conditions know nothing of each other |
| ⛔ **there is NO leg/stage machine for boarding** | ⚠ the codebase DOES use them elsewhere — `FirefightBehavior.s.Stage` (0→3) and `EmergencyRunBehavior`'s `Leg` enum — ⇒ boarding is the exception, not the rule |
| ⭐⭐ **why the decided fix needs no new machine** | side-distance makes segment ① END inside segment ②'s 0.6 m gate ⇒ the order happens **by construction** instead of by race. ⛔ Both `2026-12-28` attempts re-aimed the CROSSING instead, which is why they failed |

#### ⭐⭐⭐ `CE-16038` RESOLVED BY THE SAME FINDING — **the freeboard gate did not refuse him because IT WAS NEVER CONSULTED** *(ship, `2026-12-30`)*

⭐ `CE-16038` has read *"cause unknown"* since `2026-12-28`: a swimmer climbs aboard the cruise ferry (`cinderella-garage`, `frameZ` **2.13 m**) although
`OwnReachM` is **1.8 m**. ⇒ ⭐⭐ **It is `CE-16039`'s two-route race, seen from the other side.**

| the two routes, measured | the freeboard |
|---|---|
| `TryBeginSideClimb` (`CE-16032`) | ✅ **gated**: `if (rise > reach) continue;` — *"the two refusals ARE the design"* |
| `CarrySystem:161` → `StartOverSide` | ⛔⛔ **NO reach or height test ANYWHERE.** 📐 Its whole condition is `Distance(here, pos) > BoardFromWaterM` + he is in water + a water-level check ⇒ **it lifts him up any side, of any height** |

⇒ 🔒 **The gate did not fail. The man never went through it** — the un-gated seated route claimed him first (the `LinkTraversal` slot is single-occupancy),
exactly as it does for the 16 m flight.

| ⭐ what this means for the two rows | |
|---|---|
| ⭐⭐ **`CE-16038` and `CE-16039` are ONE defect with two symptoms** | the seated route ignores **where** he ends (`CE-16039`) and **how high** he climbs (`CE-16038`) |
| ⭐⭐ **the user's decided fix covers BOTH** | side-distance routes him into the reach-gated climb ⇒ the freeboard is consulted again by construction. ⛔ No second gate to add |
| ⚠ **evidence class** | ⭐ the two conditions are **READ** from the code; ⭐ *"the seated route is the one that fires"* was **MEASURED** `2026-12-28` by instrumenting every `OverSide` creator. ⛔ I have NOT re-measured it on the ferry specifically |

#### ⭐⭐⭐ `2026-12-30` — **THE FIX WORKS ON THE APPROACH. MEASURED, with the remaining half named exactly**

📐 Live probe of `pc-side-climb` (the current binary), sampling every 2 s from t 0:

| t | where he is | what is happening |
|---|---|---|
| 0 | `[250, 984, 0]`, in the water | 16 m off her |
| 2–4 | `984.9` → `986.3` → **`988.0`** | ⭐⭐ **HE SWIMS TO HER SIDE FIRST** — this is the user's clause ① and it is the side-distance change working |
| ~6 | `EMBARKED`, crossing begins | `From [250, 988]` → `To [234, 989.2, 0.85]` |
| after | `[234, 989.2]` | he is AT the seat |

| ⭐ what this settles | |
|---|---|
| ✅ **clause ① — "first go to the side of the ship"** | **DONE and measured.** Before the change the brain judged him arrived at 4.98 m from her CENTRE and he never swam in |
| ⛔ **clauses ② and ③ — "then climb up to the board, and only then … fly him to his seat"** | ⚠ **STILL ONE HOP.** The crossing runs straight from her side to seat 2 — ⭐ and the seat is genuinely **≈16 m from her origin** (she is a long car ferry, identity rotation, vessel at `[250, 992]`) ⇒ 🔒 **the crossing is not aiming WRONG; it is doing in ONE move what should be TWO** |
| ⭐⭐ **so the remaining work is exactly the user's clause ②→③** | on a vessel with a **walkable deck** (`pathsAboard`, which this ferry has) the climb should land him **on the board** and he should then **WALK** to his seat — ⭐ the seam already exists: **`EmbarkNodes.TakeSeatFromDeck`** (`:159`), used today when a man is already aboard. ⛔ The seated flight stays only for a vessel with NO walkable deck, which is what the user said |

⚠ **And a separate finding about the fixture:** `pc-side-climb`'s *"ends up ABOARD her, walking her deck"* row is satisfied by `IsEmbarkedTag`, not by position — the man finishes in a seat 16 m from her hull and the row still passes. ⇒ ⭐ it cannot prove clause ②/③ either way; a row on the crossing's own `To` would.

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

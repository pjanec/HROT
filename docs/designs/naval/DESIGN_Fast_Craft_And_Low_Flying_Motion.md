<!--STATUS
state: LIVE
updated: 2026-12-27 (§5.0 CE-3905: the jet ski runs its 30 m/s; §5's rows were vacuous)
known-rot: §5 / §5.1–5.3 ("never above 10 m/s", "1.07 g at 9.5 m") — SUPERSEDED by §5.0: the rows held at t 0 and measured nothing
build-state: DESIGN
current-answer: §1 the stack as it IS (what exists, measured) · §2 the four gaps · §3 the jet ski's numbers · §4 what to build, in order
stale-below: §5 / §5.1–5.3 (aero's first readings — see §5.0)
known-conflict: none
related-designs:
  - ../terrain/PROPOSAL_Archipelago_Scenario_Showcase.md — the scenarios this motion work serves; its §8 holds the routing measurement
  - DESIGN_Water_And_Boats.md — OWNS boat motion, beaching and the draught classes
  - ../air-attack/DESIGN_Air_Operations.md — OWNS the helicopter's route and the air show
  - DESIGN_Fighting_Aboard.md — OWNS BoatDuel, the behaviour a chase is built from
-->
# DESIGN — fast craft and low flying: **what the motion and navigation stack ALREADY does** *(aero, `2026-12-27`)*

🔒 **User, `2026-12-27`:** *"we can continue designing the jet ski and boat and heli motions and navigation — how, do we have the motion models, the behaviors etc?"*

## 1. ⭐⭐⭐ The stack as it IS — measured, not assumed

### 1.1 Motion models — **six exist; all three craft are covered, none is new**

| craft | model | what it does | new work |
|---|---|---|---|
| ⭐ **jet ski** | **`NavalMotionModel`** *(it registers as a `SmallBoat`, `CE-3899`)* | turns at its rudder's rate, ⭐ **the rate falls below `FullRudderMps = 2` m/s** (no turning on the spot), gathers way and brakes at its acceleration, the hull is floated every tick, ⛔ grounds in water shallower than its draught | ⛔ **NONE** |
| **boats** | the same | — | ⛔ none |
| ⭐ **helicopter** | **`RotorcraftModel`** | a **point mass**: hovers, climbs, yaws toward the intent's 3-D point; or flies an **`AirPath` route EXACTLY**, eased for the curves, nose pitching and rolling into the turn; owns its Z, never clamped to ground | ⛔ none for the FLYING |
| *(plane)* | `FixedWingModel` + **Auto-GCAS** | ⭐ pulls off a ridge, inverted or not | — |
| *(also)* | `BirdFlightModel` · `ParachuteModel` · `RopeSlideModel` | — | — |

### 1.2 Navigation — ⭐⭐ **this is where the real difference is**

| craft | how it finds its way | ⛔ the limit |
|---|---|---|
| ⭐ **boats / jet ski** | an **open-water grid** over the terrain + the water network; a route only where the water is deeper than the hull | ⛔⛔ **50 m cells** (`CE-5092`) ⇒ **a channel under ~100–150 m does not exist for routing** — 📐 measured: a speedboat routes AROUND a 51 m gap and a 6.7 m one (`CE-14038`) |
| ⭐ **helicopter** | ⛔⛔ **NOTHING PLANS FOR IT.** It flies to the point it is given, or the route it is given, **exactly** | ⛔ **no terrain obstacle avoidance at all**: ⚠ **Auto-GCAS is `FixedWingModel` ONLY** — a helicopter has no ground-collision recovery; ⚠ `IndoorFlight` plans room to room through a building's portal graph *(it threads a 0.9 m door)* but is **buildings only, never terrain** |

🔒 **The consequence, stated plainly:** ⭐ **a helicopter flies between towers today — if the ROUTE IS DRAWN THROUGH THEM.** ⛔ And a route drawn through rock
flies into rock. ⇒ **the capability is "author it correctly", not "it avoids things".**

### 1.3 Behaviours — **a boat has five; a chase is already one of them**

| | |
|---|---|
| ⭐ **a boat (class `SurfacePlatform`) has exactly five** | `BoatDuel` · `BoatSupportByFire` · `DroneLaunchSwarm` · `FollowRoute` · `MoveToLocation` |
| ⭐⭐ **`BoatDuel` already CLOSES** | *"outside the band it closes with him 50° off … in the band it runs with him on the beam … inside it opens the range"* (band 600–900 m), jinks every 20–40 s, breaks off under 40 % health ⇒ 🔒 **a chase is authorable TODAY**: `BoatDuel` on the pursuer, `FollowRoute` on the quarry |
| ⛔ **`Hunt` is NOT available** | `Classes = { Infantry, SecurityForce, Civilian }` — people only |
| ⛔ **missing** | a pursuit that wants to **intercept or board** rather than fight; ⛔ no boarding-at-sea behaviour |

## 2. ⭐⭐ The four gaps — everything else is authoring

| # | gap | who owns it | blocks |
|---|---|---|---|
| **G1** | ⛔⛔ **boat routing cannot thread a narrow channel** (50 m grid) | `CE-14038` → the owner of `CE-5092` | every "through the gaps" scene, **whatever the craft** |
| **G2** | ⛔ **a helicopter has no terrain obstacle avoidance** | aero *(unbuilt)* | ⚠ only the SAFETY of a low run — ⭐ the run itself works if authored |
| **G3** | ⛔ a boat pursuit that **intercepts / boards** | behaviors / aero | a non-shooting chase (police, smugglers) |
| **G4** | ⚠ no **race / lap** notion | — | a timed race is expressible as time-to-waypoints; ⛔ no lap counting |

## 3. ⭐ The jet ski's numbers — **registered, and one is worth a second look**

⭐ Backend's `CE-3899`: `MaxSpeedMps = 30, TurnRateDeg = 60, AccelMps2 = 4, DraughtM = 0.27` *(their own marker: "⚠ DESIGN values")*.
⭐ The size, water line and seats are unreal's measurements — ✅ nothing to question there.

📐 **What 60 °/s implies, since the model turns at a fixed rate and radius = v / ω:**

| at | radius | **lateral g** | lane it needs |
|---|---|---|---|
| **30 m/s** (flat out) | 28.6 m | ⚠⚠ **3.20 g** | 57 m |
| 20 m/s | 19.1 m | ⚠ 2.13 g | 38 m |
| 15 m/s | 14.3 m | 1.60 g | 29 m |
| ⭐ **10 m/s** *(their stated cruise)* | 9.5 m | ⭐ **1.07 g** | 19 m |

⭐ **The fleet for comparison, each at its own top speed:** speedboat **0.96 g** · RHIB **1.06 g** · CB90 **0.89 g** · Swift 0.28 g.

| ⭐ the observation — ⛔ not a correction | |
|---|---|
| ⭐ **at their stated cruise of 10 m/s it is 1.07 g — exactly the fleet's figure, and right** | ⇒ the choice is coherent with how they expect it to be driven |
| ⚠ **but flat out it is 3.2 g**, three times anything else afloat | ⇒ ⛔ a jet ski ordered across open water at full speed will carve turns no real craft could. ⚠ Whether that matters depends on whether anything ever drives it flat out — **a race would** |
| ⭐ **if it should be capped**, the physical figure is ~**25 °/s** at 30 m/s (1.3 g) | ⛔ **their call, not mine** — and the cost of being wrong is cosmetic, not structural |

## 4. ⭐⭐ What to build, in order

| # | | why here |
|---|---|---|
| **1** | ⭐⭐⭐ **nothing — author first.** The chase (`BoatDuel` + `FollowRoute`), the ski race as time-to-waypoints, the heli run on a drawn route | 🔒 **all three work today**, on open water, with no engineering at all |
| **2** | ⭐ **G2, the helicopter's obstacle sense** — the smallest useful form is a **look-ahead along the flown route** that refuses or climbs over a drawn line that enters rock | ⭐ it makes a low run SAFE to author; ⛔ full air routing is not needed for any scene we have |
| **3** | **G3, an intercept/board pursuit** | only when a non-shooting chase is actually wanted |
| ⛔ | **G1 is not ours** and gates nothing else | ⭐ the open-water scenes do not need it |

## 5.0 ⛔⛔ CE-3905 (backend, `2026-12-27`) — **§5 below is SUPERSEDED: the jet ski is NOT held to 10 m/s, and §5's rows measured nothing**

| measured | |
|---|---|
| ⭐ **live** (headless editor over HTTP, `nv-jet-ski-carves`, ordered 600 m at `speed: 30`) | `NavigationIntent.TargetSpeed` **30**, `SimVelocity` **29.98 m/s** after 10 s. `NavalMotionModel`'s direct move takes `min(TargetSpeed, MaxSpeedMps)` and nothing else binds on a straight leg |
| ⭐ **the verify run**, with a correct row | `SimVelocity.y < −25` holds at **8.5 s**, `< −29` at **9.5 s** (4 m/s² ⇒ 30 m/s in 7.5 s, as the hull says) |
| ⛔⛔ **why §5 read "never above 10 m/s"** | its S rows were ONCE rows `SimVelocity.y > −10`, which are TRUE at t 0 (standing still), so they passed whatever the speed. ⛔ **The W rows have the same shape** (`x < 10000 + W` holds at the start, `t 0 s` in the report), so ⛔ **the swing / 1.07 g reading in §5.1 is unmeasured too**, and the 3.2 g question of §3 is OPEN again |
| ⭐ the `DefaultMoveToSpeed = 15` default (`CgfNodes.cs:169`) | real: a `MoveToLocation` with no `speed` asks 15 m/s whatever the hull can do. It is the order's own default (a craft ordered with no speed cruises at 15), not a cap on an asked speed, so it is left as it is |

⭐ Fixed in the scenario: the four S rows are replaced by **F2** (it exceeds 25 m/s on the run south) and **R1 / R2** (never above its top). The W rows stay aero's, flagged in its `$doc`. ⛔ No motion code changed: there was no cap. Rail `NavalMotionTests.CE3905_OnALongStraightLeg_ABoatReachesItsTopSpeed_OrWhatItWasAsked` (red-proved by capping the direct move at 10). ⚠ The lesson for any measuring row: a "never exceeds" row is a `never` cue, ⛔ never a once row of the opposite sense.

## 5. ⭐⭐ THE JET SKI MEASURED — **its carve is RIGHT at the speed it actually travels; the worst case is still untested** *(aero, `2026-12-27`)*

⭐ `nv-jet-ski-carves` (new, PASSES): on `sparse-sea-mini` a jet ski (TKB 168) is ordered 600 m south, then reversed north at 30 s. ⭐ Backend's
`nv-jet-ski-ride` covers boarding and a straight run — ⛔ nothing covered TURNING, which is what §3's 3.2 g question needed.

```
✅ W140 · W80 · W60 · W40 · W20   it never swings more than 20 m off the line
✅ S29 · S25 · S18 · S10          it NEVER exceeds 10 m/s
```

### 5.1 ⭐ What the two rows say together

| 📐 | |
|---|---|
| ⭐⭐ **it never exceeded 10 m/s** — ⛔ **it never reached its registered 30 m/s top speed**, in a 600 m leg that is long enough for it (4 m/s² ⇒ ~7.5 s, ~110 m) | |
| ⭐ **the swing was under 20 m ⇒ radius under 10 m** | 📐 and at **10 m/s with 60 °/s the radius is 9.5 m** — ✅ **the two agree exactly** |
| ⇒ 🔒 **the carve it actually performed was 10 m/s at 9.5 m = 1.07 g** | ⭐ **the physical figure, and the same as the rest of the fleet** |

### 5.2 ⛔ So the 3.2 g question is NOT answered — ⭐ and the reason is itself a finding

| ⭐ | |
|---|---|
| ✅ **at operational speed the registered 60 °/s is RIGHT** | ⇒ ⛔ **no reason for backend to change `CE-3899`** on anything measured so far. ⭐ My §3 concern does not bite in practice |
| ⛔ **the worst case remains untested** | ⚠ 3.2 g only happens AT 30 m/s, and **it never got there** ⇒ I measured a different manoeuvre from the one I set out to measure |
| ⭐⭐ **and THAT is the open question worth passing on** | 🔒 **why does a jet ski ordered 600 m never exceed a third of its top speed?** ⚠ Unknown: `MoveToLocation` may pace it, the basin may be small or shallow, or the arrival slowdown may dominate. ⛔ **Not chased** — ⭐ but if a race is ever authored, *this* is what would decide it, far more than the turn rate |

⚠ **Stated plainly: this measurement did not reach its own condition.** ⭐ It still earns its place — it shows the carve is physical where it matters and it found a
speed behaviour nobody had looked at — ⛔ but it must not be read as clearing 60 °/s at top speed.

### 5.3 ⛔ The speed cap is NOT explained — **my code finding did not predict the behaviour**

📐 Second run, asking for the craft's top speed explicitly (`params.speed = 30`):

```
✅ S29 · S25 · S18 · S10      it STILL never exceeds 10 m/s
✅ W200 … W20                 swing still under 20 m
```

| ⭐ what I found, and why it is not the answer | |
|---|---|
| ⭐ **`CgfNodes.cs:169`: `DefaultMoveToSpeed = 15f`** — applied at `:193` as `Speed = authored.Speed > 0 ? authored.Speed : DefaultMoveToSpeed` | ⇒ a plain `MoveToLocation` asks for **15 m/s whatever the hull can do**, which looked like the cause |
| ⛔⛔ **but asking for 30 changed NOTHING** — still ≤ 10 m/s | ⇒ 🔒 **the default is not (or not only) the cap.** ⚠ Either the `speed` param is not read for this behaviour under this spelling, or something downstream limits it |
| ⚠ **so this is a NEGATIVE result, reported as one** | ⛔ I will not keep digging: ⭐ the craft, the move node and its params are **backend's**, and they have the context I lack |

| 🔒 what stands after two runs | |
|---|---|
| ✅ **the carve is physical where it happens** — 10 m/s at ≤ 10 m radius ≈ **1.07 g**, the fleet's figure | ⇒ ⛔ no reason to change `CE-3899`'s `TurnRateDeg = 60` |
| ⛔ **the 3.2 g worst case is STILL untested** | ⚠ and now known to be **hard to reach** — ⛔ not merely unmeasured |
| ⭐⭐ **the open question for backend** | 🔒 **what holds a jet ski to ~10 m/s when its hull says 30 and the order asks for 30?** ⭐ `DefaultMoveToSpeed = 15` is a candidate but is NOT sufficient — ⚠ and **this, not the turn rate, is what would decide a race** |

## 6. ⛔⛔ §1.3's "a chase is authorable today" is WRONG — **`BoatDuel` is a DUEL, not a PURSUIT** *(aero, `2026-12-28`)*

🔒 **I claimed**: *"a chase is authorable TODAY: `BoatDuel` on the pursuer, `FollowRoute` on the quarry."* 📐 **Measured four times. It is false.**

| the run | quarry | pursuer starts | **did it close?** |
|---|---|---|---|
| ① | Swift, 13 m/s | 500 m astern | ⛔ no |
| ② | Swift, **9 m/s** | 500 m astern | ⛔ no |
| ③ | Swift, 9 m/s | **1.4 km** astern | ⛔ no |
| ④ | Swift, 9 m/s | **1.0 km** astern | ⛔ no |

⭐ In every run the quarry really ran (1.5 km east) and neither grounded — ⛔ **the pursuer simply never came.**

⇒ 🔒 **`BoatDuel` fights a boat that FIGHTS BACK.** Its *"outside the band it closes with him 50° off"* is about an **engagement**, not about running something down. ⇒
⭐⭐ **the pursuit gap named in `DESIGN_Fast_Craft_Racing_And_Pursuit` R2 is REAL**, and `ar-speedboat-chase` is committed **red as its proof**.

### 6.1 ✅ AND IT IS NOT PERCEPTION — **the pursuer SEES her and still does not come**

📐 `DX1` (`on: perceives`, Red → Blue): ✅ **PASSES at 4.75 s.** ⇒ ⛔ **contact acquisition is NOT the explanation** — the pursuer has her, from the first seconds,
for the whole run, and never pursues.

⇒ 🔒 **The gap is the BEHAVIOUR, confirmed.** ⭐ `BoatDuel` watches a boat run away and does nothing about it, because running something down is not what it
does. ⇒ **`DESIGN_Fast_Craft_Racing_And_Pursuit` R2 is not a nice-to-have: there is no pursuit in the engine at all**, and `ar-speedboat-chase` now proves it with
the obvious alternative explanation ruled out.

## 7. ✅ The helicopter hunt WORKS — **5 → 6 of 6**, and it needed a route, not orders

⭐ `ar-heli-hunts-the-boat` **passes**: it passes within 120 m of her, gets ahead (x > 2100 at 40 s), comes **back astern** (x < 1200 at 60 s), is **ahead again**
(x > 2800 at 93 s), she keeps running, and it never touches the water.

| ⛔ two of my own errors on the way | |
|---|---|
| `ForceId: "Enemy"` | ⛔ not a value — it is **`Hostile`**; the loader threw and the run went VOID |
| ⛔⛔ **`MoveToLocation` on a rotorcraft** | 🔒 **it flew into the sea.** A helicopter takes a **ROUTE ENTITY under a `FollowRoute` Behavior** — measured from `ua-air-assault` and the air show, ⛔ not guessed |

⇒ ⭐ **this is the asymmetric hunt §5.3 predicted**, now real: it cannot tail her, so it passes, overshoots and comes back.

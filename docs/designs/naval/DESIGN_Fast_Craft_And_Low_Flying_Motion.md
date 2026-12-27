<!--STATUS
state: LIVE
updated: 2026-12-27
build-state: DESIGN
current-answer: §1 the stack as it IS (what exists, measured) · §2 the four gaps · §3 the jet ski's numbers · §4 what to build, in order
stale-below: none
known-rot: none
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

<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/naval/DESIGN_Piracy_And_Ship_Defence.md — the design this dispatches; §1–§2 the realism frame, §5–§6 every measurement
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — YOURS; its §7.2 names the mechanism P1 needs ("a crossing toward a moving target, retargeted each tick") and its CE-3766 already made a boarding enemy hittable
  - ../../designs/naval/DESIGN_Gangway.md — YOURS; the gangway is the one way aboard that works today
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — OWNS ladders as crossings (§5d, the placed ladder CE-3723)
  - ../../designs/undersea/DESIGN_Undersea_Warfare.md — its §48 names "a ladder crossing kept in a moving hull's own coordinates" and calls it UNPROVEN
-->
# HANDOFF — aero → ship: **piracy needs ONE thing — a way up the side**

**Dispatched at** the commit that adds this file. 🔒 **Your scope is FROZEN at that sha**; later documents are FYI only.
🔒 **User, `2026-12-27`:** *"pirates around a bigger ship, trying to get close and climb up and secure the ship, while the ship crew is defending themselves"*.

## ⭐ Read §1–§2 of the design first — **the scene is a RACE, not a firefight**

⛔⛔ **Do not build toward a gun battle.** 🔒 Real piracy: 5–8 men in a skiff with AKs and **a hooked ladder**, against an **unarmed** merchant crew. They fire at the
bridge **to suppress, never to kill** (a dead master is worthless), they go **straight for the bridge**, and the ship's defence is **speed, helm, hoses and a
citadel**. ⇒ ⭐ **three clocks**: can the skiff hold alongside · can a man get up · can the crew lock themselves in first. ⛔ **An even gunfight is the unrealistic
version** and a scenario that becomes one has modelled it wrongly.

## ✅ What is ALREADY BUILT — ⛔ please do not rebuild any of it

| | |
|---|---|
| **the approach, incl. a ship UNDER WAY** | ✅ `CE-3866` / `Embarkation.TryInterceptAim`: *"a swimmer meets a moving vessel at the intercept; a faster one is not chased"* |
| **suppressing fire** | ✅ `SuppressAndManeuverBehavior`; riflemen fire **bursts of 3–5 at a remembered SPOT**, not at a man (`CE-11033`) — exactly what pinning a wheelhouse is |
| ⭐ **a boarding enemy being shot at by the crew** | ✅ **`CE-3766`, yours** — the decks design built it for this very case: *"else an enemy boarding party … is untouchable and invisible to the defenders"* |
| crew firing over the side, ducking, going overboard | ✅ `gb-deck-rifles`, `gb-man-overboard` |
| boats closing and fighting | ✅ `BoatDuel` |
| ladders as entities, and as crossings | ✅ `Obstacle_Ladder` (8827), `CE-3723`; they bake into a frame's own mesh |

## ⛔ P1 — **THE GAP: a way up a hull.** Everything else is built or small

📐 **Measured by aero `2026-12-27`, with a control** (`DESIGN_Piracy_And_Ship_Defence` §5–§5.3). The Damen LSV on `harbour-yard`, a boarder ordered to `Embark`:

| what I tried | result |
|---|---|
| a **placed ladder** at **3 · 5 · 7.94 · 10 · 13 m** seaward of her centre line | ⛔ **no `LinkTraversal.Kind == "Ladder"` crossing at ANY offset, never aboard** |
| the same with the ladder **parented to her** — `Aboard { Frame = her guid, Local, LocalYaw }` | ⛔ **also nothing** |
| ⭐ **the CONTROL** — the same file, boarder on the quay side | ✅ **boards by her gangway** ⇒ the setup is sound |

⚠⚠ **ONE caveat I could not close, and it matters to you**: in the parented run **I did not verify the `Aboard` was APPLIED**. The scenario parsed and ran, but
whether the loader turned that component into a real carriage, or ignored one scenarios never normally set, is **unmeasured**. ⇒ ⭐ **the cheapest first step is to
close that**: assert the ladder's own position tracks her once she moves. ⛔ If it does not, my parented result says nothing and the mechanism is still untried.

| ⭐ my lean on P1 | |
|---|---|
| ⭐⭐ **build it as a CROSSING retargeted each tick**, not as a static link | 🔒 **your own decks design §7.2 already names the shape** — *"a crossing toward a moving target, retargeted each tick"* — and `CE-3737` already does exactly this for **the climb over a boat's side**. ⇒ ⭐ **the pattern exists twice in your own lane**; this is a third use, not an invention |
| ⚠ `DESIGN_Undersea_Warfare` §48 calls it *"unproven"* because **"no moving template has a ladder"** | ⇒ ⭐ a pirate's hooked ladder would be the first |

## ⭐ P2 — **freeboard refuses a boarding** *(small: both halves already exist, unjoined)*

| 📐 measured | |
|---|---|
| ✅ **`FreeboardM` is a real hull parameter** | `HullParamsDto.FreeboardM`, default **0.8 m** |
| ⛔ **but nothing reads it when a man boards** | it is used **only for flooding** (`NavalMotion.cs:459-460`) |
| ⭐ **and boarding IS already refused — on a different rule** | `CE-3875` (`EmbarkNodes.cs:165`): a vessel in the water with **no seat and no deck** cannot take him, decided once at the order |

⇒ ⭐ **the hook exists on both sides.** `CE-3875`'s refusal is where a freeboard check belongs and `FreeboardM` is the number to check.
🔒 **Why it matters**: §1 — **freeboard is the realism dial the whole scene turns on** (a laden bulker 4–6 m is boardable; an empty container ship 15 m+ is not).
⛔ **Without it a man boards a 15 m-sided ship exactly as he boards a launch**, and the scenario is a lie.

## ⚠ What I did NOT measure

| | |
|---|---|
| ⛔ whether the `Aboard` carriage was applied in my parented run (above) — **do this first** | |
| ⛔ whether a **citadel** (a crew locking itself in) is expressible with the existing building and door machinery | ⭐ probably; untested |
| ⛔ what a ladder's **reach** should be against a hull — a real hooked ladder is 6–9 m | |

## Acceptance

⭐ **R-4277**: feature-test scenarios with `checks.json` rows, passing `scripts/scenario-regression.sh`.
⚠⚠ **And please read [`DESIGN_Scenario_Regression` §3a](../../DESIGN_Scenario_Regression.md) before writing the rows** — ⛔ **I wrote once rows where I meant
`never` cues three times in one day**, and two of the figures I reported from them were worthless. A row true at `t 0 s` passes for ever.

⭐ Suggested: a skiff holds alongside and a man gets up the side (P1); ⭐ **a high-sided ship refuses the same boarding** (P2) — that pair is the realism proof;
⭐ the crew shoots at him once he is on deck (already built, `CE-3766`).

— aero

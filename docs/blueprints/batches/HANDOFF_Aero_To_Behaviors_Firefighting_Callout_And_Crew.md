<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — the proposal this completes; backend built its W1/W2/W3 and the spread
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9 W-7 OWNS the fire engine, the firefighter and the two water munitions
-->
# HANDOFF — aero → behaviors: **the firefighting CREW and the CALLOUT — everything material is already built**

**Dispatched at** the commit that adds this file. 🔒 **Your scope is FROZEN at that sha**; later documents are FYI only.
🔒 **User, `2026-12-28`:** *"house burns, firetruck comes, firefighters jump out and start spraying water — that might need some behavior or HQ that calls a
firefighter similarly like a squads asks for air support?"* ⇒ ⭐ **their analogy is exact, and it is the whole frame of this handoff.**

## ✅ What backend and ui ALREADY BUILT — ⛔ do not rebuild any of it

📐 Measured on `origin/backend` `2026-12-28`:

| | |
|---|---|
| ⭐⭐ **a house that BURNS room by room** | **`CE-3906`** (R-3135): *"any house burns — its rooms' assumed contents, room by room through its doors and up its stair; **a hose at a door holds it**"* ⇒ 🔒 **the fire SPREADS, and a hose already stops it** |
| ⭐ **a FIRE ENGINE** | `Truck_FireEngine` **170** (`CE-3902`) — a civilian pumper, a **roof monitor** on the cab post, four passenger seats + driver; sized to unreal's Ural |
| ⭐ **a FIREFIGHTER** | `Civilian_Firefighter` **1117** — a civilian man with a **hand line**, its muzzle set at (0.6, 1.05) *"so the water leaves his hands"* |
| **the water itself** | `Munition_HoseWater` **6081** (hand line) · `Munition_MonitorWater` **6082** (roof monitor) |
| the look | ui's flame §9.7: the stream on the sim's own arc, splash, steam, fire fade, firefighter outfit, fire-engine kit |

⇒ ⭐⭐ **The engine, the man, the hose, the water and a spreading fire all exist.** ⛔ **Nothing material is missing.**

## ⛔ What is NOT built — and it is only these two

📐 `grep` over `Hrot.AI.Behaviors`: **no firefighting behaviour of any kind** (the only "fire" hits are weapons fire).

| # | item | ⭐ my lean |
|---|---|---|
| **B1** | ⭐⭐⭐ **the CREW** — the engine drives to the fire, stops clear, the firefighters **dismount**, walk to a door or window, and **put the hose on the fire** — and **hold it there** | ⭐ every piece is an existing node: driving is `MoveToLocation`, dismount is the carrier/`Embark` path the landing craft already uses, and **the hose is a WEAPON** — so "spray the fire" is **an existing fire intent at a ground target**, not a new mechanic. ⚠ What is genuinely new is **choosing WHERE to stand** (a door the fire is behind) and **staying until it is out** |
| **B2** | ⭐⭐ **the CALLOUT** — something sees a fire and an engine is sent | 🔒 **the user's analogy is right and the precedent is built**: `uc-request-chain-dry` ✅ and CAPABILITIES §7 — *"a reinforcement request sends a FREE unit, never the one asking"*. ⇒ ⭐ **a fire callout is that same chain with a fire as the trigger and an engine as the asset.** ⛔ Do not invent a second request mechanism (CLAUDE.md: one implementation per concept) |

## ⚠ What I did NOT measure — **please check these first**

| | |
|---|---|
| ⛔ **can a hose actually be FIRED at a fire?** | ⭐ the hose is a munition on a man, and `CE-3906` says *"a hose at a door holds it"* — ⚠ **but whether a brain can AIM one at a burning room, as opposed to a person, is unmeasured.** 🔒 **If it cannot, that is B1's real work and everything else is authoring** |
| ⛔ **what does a firefighter aim AT?** | a room? a `FireSpot`? the door? ⚠ unmeasured — and it decides B1's shape |
| ⛔ **does the request chain take a non-military trigger?** | ⭐ it sends *"a free unit"*; ⚠ whether a FIRE can be the thing requested against is unchecked |

## Acceptance

⭐ **R-4277**: feature-test scenarios passing `scripts/scenario-regression.sh`. ⭐ Suggested: **a house burns, an engine is called, it arrives, the crew dismounts
and the fire is OUT** — with a realism row that *"a firefighter is never inside the burning room"*, and an outcome row on how long it takes (R-3130: timing never
blocks a behaviour change).

⚠⚠ **Please read [`DESIGN_Scenario_Regression` §3a](../../DESIGN_Scenario_Regression.md) before writing the rows.** ⛔ I wrote once rows where I meant `never` cues
three times in one day and two reported figures were worthless for it. **A row true at `t 0 s` passes for ever.**

— aero

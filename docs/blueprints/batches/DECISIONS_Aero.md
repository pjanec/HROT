<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: §1 (newest first)
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — §3: a row needing a decision is SKIPPED here, never guessed
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §10 the runway EQS on a moving deck; the rows below are its slice B
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — §13 / R-4431 OWNS the runway as a terrain feature and its EQS
-->
# DECISIONS — aero lane (newest first)

## 3. `CE-13391` — two gangs hostile to each other AND to the police: the engine has three sides *(`2026-12-31`)*

**Status: 💡 PARKED `2026-12-31` (user, R-4473: *"Gang wars are deferred"*); ⛔ do not ask again. ⛔ Not built. The rest of CE-13391 goes on meanwhile: defence of others, the armed response unit.**

| measured | |
|---|---|
| `ForceId` | Neutral, Friend, Hostile. Equal means *friend*: his eyes skip a man of his own side, nobody fires at him |
| where one side is compared with another | 16 comparisons in 14 files |
| where the three values are named | about 200 production files, the wire (`eForceIdentifier`), the map symbols, Unreal |

| option | |
|---|---|
| ⭐⭐ **A (aero's lean) — a PARTY inside a side**: one small number on a man, 0 = none. Two men of one side with DIFFERENT parties are enemies; everything else as today | the 16 comparisons ask one shared rule. With no party set (every scenario there is) nothing changes. The map still draws both gangs red. ⚠ Costs one replicated byte and its attribute, and an entity must be told its party |
| B — a fourth side (`Hostile2`) | every list of sides, the wire's vocabulary, the symbols, the colours and Unreal learn a new value; a third gang needs a fifth |
| C — no engine change: one gang Hostile, the other Friend, the police Neutral | ⛔ nobody ever fires at a Neutral, so neither gang would fight the police, and the police would see one gang as friends |

What would change the lean: a wish to see the two gangs in different colours on the map (B gives that by itself; A needs the colour to look at the party too).

## 2. `CE-14040` — the EQS solver's view carries NO ROAD GRAPH, so a road-aware template answers nothing *(`2026-12-29`)*

**Status: SKIPPED — the seam is backend's (PROTOCOL §3). Measured in a live `ir-police-cordon` run; [NOTE sent](NOTE_Aero_To_Backend_Eqs_View_Has_No_Road_Graph.md).**

⭐ **The measurement** is in the note and in [§22.1e](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md): the terrain publishes the graph, the graph
is correct, the template is discovered, the ask round-trips — and the generator is told there is no graph on every tick, while COVER answers from the same view.

| option | |
|---|---|
| ⭐⭐ **A (aero's lean) — the solver's world carries `ZoneEnvironmentData`**, the way `ICoverProvider` already reaches it | one more singleton on a path that exists; `ZoneEnvironmentData` is already THE source every in-world reader uses (`CarKinematicsSystem`, `PathfindingSolverSystem`, `GroundSurfaces`); no new mechanism, and every future road-aware template works by construction |
| B — a road-graph PROVIDER singleton for the EQS, like `ICoverProvider` | a second way to reach one piece of state (ruling 9) unless the provider replaces the others too |
| C — the generator takes the graph by injection | ⛔ an `IEqsGenerator` is constructed by the template, not by the node: there is nowhere to inject from |

⚠ **What aero built anyway, so the fix is visible the moment it lands:** the generator distinguishes *"this node has NO road graph"* (one answer carrying
`FlagNoRoadGraph`) from *"no road crosses the ring"* (open ground), and `SecureScene` treats the first as IGNORANCE — it plans nothing and asks again, rather
than ringing the circle. `ir-police-cordon` is committed RED on exactly the rows this blocks.

## 1. `CE-14014` / `CE-14015` — a runway EQS answer cannot say WHICH runway it is, and `EqsResult` is full. Overload a field, widen the struct, or fix it on the asker's side?  — ✅ **DECIDED `2026-12-24` (user): *"Leave as built"*** (option A)

**Status: SKIPPED — needs a decision (PROTOCOL §3). Measured `2026-12-24`. ⚠ AMENDED the same day — see "What later measurement changed" below: CE-14014 turned out to be LATENT, so this decision is now really about CE-14015 alone.**

### The defects (both real, both pre-existing in the terrain code — a deck merely exposes them)

| | measured |
|---|---|
| **CE-14014** | `RunwayUsableTest.IsEndOf` identifies a runway by **exact float equality** on a world position (`p == EqsRunway.Flat(r.A)`). It matches nothing the moment the threshold is computed twice from a pose — silently, so a **CLOSED runway reads as usable** |
| **CE-14015** | `ParkingSpotsGenerator` finds the named runway by **distance from a context point** (`TerrainRunway.MatchDistance`, metres). The brain asks `FindRunways`, keeps a threshold, then asks `FindParkingSpots` with it — a sailing deck has moved **16 m** in a 2 s gap at 8 m/s. ⚠ It can also match the WRONG runway today when two thresholds are within `MatchDistance` |

### 🔴 Why the fix I wrote into the design is WRONG

Shipboard Aviation §10.4 says *"`EqsRunway.Result` sets `EntityId = 0` … that field is free, and it is exactly where the carrier's id goes."*
📐 **Measured, it is not free:** `AliveFilterTest.cs:29` does `new Entity((ulong)candidate.EntityId)` and `FactionFilterTest.cs:32` the same.
**0 is the documented "positional candidate, not an entity" value** (`EqsResult`'s own comment) and the runway templates depend on it. A non-zero
ordinal there would make any template that composes those filters resolve a bogus entity. ⇒ **do not put a runway id in `EntityId`.**

📐 **And there is no spare field.** `EqsResult` is pinned at **32 bytes** and its last two padding bytes are already spent:
`Stance` (CE-3135) and `Kind` (CE-3158) took one each, and `SignatureToken` (CE-3283) took *"the struct's LAST two padding bytes, so it stays
32 bytes (**the layout rails pin it**)"*.

### The three options

| # | option | cost | risk |
|---|---|---|---|
| **A** | ⭐ **Tolerant match + fix CE-14015 on the ASKER's side.** `IsEndOf` compares within `TerrainRunway.MatchDistance` instead of exact equality; the brain re-asks both queries **in one solve**, or keeps the frame id in its own blackboard rather than in the answer | ⭐ **smallest** — no struct change, no wire change, no new field | ⚠ two askers with thresholds closer than `MatchDistance` still confuse; the asker must be disciplined about re-asking |
| **B** | **Overload `SignatureToken` for runway templates only** (a runway answer never carries an acoustic signature) — a runway ordinal, 0 = none | small, uses an existing field, and CE-3283 is the precedent for exactly this trick | ⛔ a NAMED field meaning two things by template — the kind of thing that reads as right and rots. Needs a ruling, not a quiet reuse |
| **C** | **Widen `EqsResult` past 32 bytes** with a proper `byte Runway` | honest and readable | ⛔ it is an `[InlineArray(16)]` in a hot per-brain cognitive buffer, **and the layout rails pin the size** — a performance decision (R-2084), not bookkeeping |

### ⭐ Lean: **A**, and B/C only if A is measured insufficient

A fixes CE-14014 outright (the exact-equality bug is indefensible on its own merits, carrier or no carrier) and costs nothing. CE-14015 is
genuinely an **asker** problem: a world-position handle to a thing that moves is wrong however it is carried, and the answer-side id only hides it
for one solve. ⛔ I will not take B silently — overloading a named field is precisely the sort of thing this ledger exists to stop.

**What would change the lean:** if slice B's framed runway turns out to need the frame identity in the ANSWER for something other than re-asking
(the editor's warnings, a cross-node read), then C — not B, because by then the field would be load-bearing and deserves its own name.

**Not blocked by this:** `CE-14016` (the usable test blind on a deck) and `CE-14017` (`SpotClearTest.Steep` measuring the seabed under a deck) are
independent and are being built.

---

## ⚠ What later measurement changed *(`2026-12-24`, after the framed runway was built)*

📐 **CE-14014 is LATENT, not live.** `RunwayEndsGenerator` emits `table[i].A` and `RunwayUsableTest` now reads `table[k].A` — **the same posed
object in the same solve**, so the exact-equality match holds by construction; `FramePoses` refills only when a stamp moved, which does not happen
between a generator and its filters. ⇒ the "fragile" framing in Shipboard Aviation §10.3 ① overstated it (now corrected there, §22.2).

⇒ 🔒 **This decision is now about CE-14015 alone** — a world-position handle to a thing that MOVES, held **across** solves. ⭐ That strengthens the
lean for **A**: the fix belongs on the asker's side, and no answer-side id would cure a handle held across a tick anyway. ⛔ It also removes most of
the argument for **B** and **C**, since the cost they were buying (a reliable in-answer identity) now has only one claimant.

---

## ⭐⭐ `2026-12-24` — a FEATURE now depends on this decision

📐 **CE-14011 (wind over deck) is half-blocked by it.** `Airfields.IntoWind`'s four call sites split: the motion node has the `TerrainRunway` and
could read `r.Frame`, but **the brain** (`ReturnToBaseBehavior.cs:234`, `AirfieldUse.cs:152`) has only the thresholds **from an EQS answer** — and an
answer does not say which frame a threshold belongs to. ⛔ The brain NAMES the end through the claim, so the motion node's half alone would change
nothing for a carrier.

⇒ 🔒 **This is no longer only about correctness in the abstract: a carrier cannot launch into her own deck wind until an EQS answer can say whose
deck a threshold is.** ⭐ The lean is unchanged (**A** — the asker's side), and A covers it: the brain can re-ask in one solve, or hold the frame id
in its own blackboard, since it is the brain that keeps the handle across ticks in the first place.


## ✅ DECIDED `2026-12-24` — §1, by the user

> 🔒 **User, verbatim:** *"Leave as built"*

⇒ **Option A stands: a saved `HomeRunway` may name a ship, and nothing special is done about it.** ⭐ What that means in practice, measured:

| | |
|---|---|
| ⭐ an aircraft **born on her deck** keeps her as its home | ⇒ it launches from her and **returns to her unprompted** once its move completes — proven end to end by `nv-carrier-jet-round-trip` |
| ⭐ the home is **re-anchored every tick** against her live pose (`AirfieldUse.RunwayOf` → `Airfields.ReAnchor`, written back by `CE-14025`) | ⇒ the saved value is a HINT, never a stale truth; it found her across a full 7 km sortie |
| ⭐ nothing is added to make a ship's home "special" | ⛔ no new component, no save-time rewrite, no class check — the frame machinery already carries it |

⇒ ⭐ **`CE-14011` (wind over deck) is UNBLOCKED.**


## 2. `CE-14035` — **must the divert clock survive a go-around?** *(aero, `2026-12-25`; ui found it walking T15)*

### The situation, measured by ui

📐 An A-10 goes around again and again (`GoArounds` 2 → 3 → 5) and **never diverts**: at t 1374, `GateSince` 1246.4, `Diverting` 0, `Diverts` 0.
⭐ The mechanism: a go-around fails the landing move ⇒ `Land` returns `Failure` ⇒ **the SOP restarts `ReturnToBase` with FRESH state** ⇒ `GateSince` is reset on
the next pass ⇒ the 300 s clock never elapses while a circuit takes less than that.

### Why this is a decision and not just a fix

🔒 **The clock lives in the behaviour's own working state, which the SOP is entitled to discard.** ⇒ making it survive means **moving it somewhere a restart
does not clear** — a per-entity component — which is a real structural choice, not a one-line change.

| option | |
|---|---|
| ⭐ **A — the clock SURVIVES a restart** (move the gate time to a per-entity component) | the divert then fires after 5 minutes near the gate **however many go-arounds happen** |
| **B — a go-around does NOT count**: the clock is meant to measure *held at the gate*, and a plane flying circuits is not held | ⇒ ui's case is then **correct behaviour** and T15's expectation is wrong |
| **C — count go-arounds instead of time** (divert after N) | a different rule, and a new one |

### ⭐ My lean: **A**

| why | |
|---|---|
| 🔒 **the design's own words already say it** | §12b R-5: *"near the gate for **5 min and still not down**"* — ⭐ **a go-around is exactly "not down"** |
| ⭐ **realism (R-3130)** | a strike aircraft flying circuits indefinitely while a usable runway sits 1.3 km away is not what a pilot does; ⛔ "the scenario ends first" is not a defence |
| ⚠ what would change the lean | if the gate clock is deliberately per-approach somewhere I have not read — ⛔ **I have not found such a statement**, and I searched §12b and §15 |

⛔ **Blast radius**: wherever the clock moves, it is new per-entity state (recorded? `[DataPolicy]`?) — ⭐ small, but it is the kind of choice this file exists for.
⚠ **Not guessed, not waited on**: CE-14035 stays OPEN with this lean recorded; aero takes other rows meanwhile.


### ⭐⭐ `2026-12-25` — ui's MECHANISM IS CONFIRMED in the SOP tree, and it adds a FOURTH option

📐 `PlaneSop` (`ReturnToBaseBehavior.cs:350`), its second row:

```csharp
.Sequence(row => row
    .Condition(ReturnToBaseBehavior.InTheAirWithAHome, …)
    .DoWhenIdle(BehaviorNames.ReturnToBase, …)      // ⬅ "Idle: ReturnToBase"
    …)
    .Label("Its task done → home");
```

🔒 **`DoWhenIdle` is the restart.** A go-around fails the landing move ⇒ `Land` returns `Failure` ⇒ `ReturnToBase` ends ⇒ the aircraft is **IDLE** ⇒ this row
starts it **again, with fresh state** ⇒ `GateSince` resets. ⭐ **That is ui's journal line — *"started ReturnToBase (Sop)"* — exactly.**
⇒ ⭐⭐ **their account moves from analysis to CONFIRMED**, and it was confirmed by reading, not by guessing.

### ⭐ Option D — **don't FAIL on a go-around at all**

| | |
|---|---|
| ⭐ **D** | `ReturnToBase` returns **`Running`** through a go-around instead of `Failure`. ⇒ the behaviour never ends, `DoWhenIdle` never restarts it, and **the clock survives with no new state anywhere** |
| ⭐ why it may beat **A** | 🔒 **a go-around is part of landing, not a failure of the behaviour.** ⛔ A's component move adds per-entity state (recorded? replicated?) to work around an ending that arguably should not happen |
| ⛔ what I do NOT know | **why `Land` returns `Failure` on a go-around** — if it is deliberate (to re-pick a runway, or to let a higher row take over), D breaks that on purpose. ⚠ **Not measured; it is the question that decides A vs D** |

### ⭐ The lean, updated honestly

⭐ **Still A if the `Failure` is deliberate; D if it is not** — ⛔ and I am not guessing which. ⚠ **What settles it is one read**: why does `Land` return
`Failure` for a go-around rather than `Running`? ⭐ Whoever takes this row should answer that first; both options are small once it is known.


### ✅ `2026-12-25` — **the decisive question is ANSWERED: the `Failure` is GENERIC, not a go-around decision**

📐 `ReturnToBaseBehavior.Land`, line 213:

```csharp
var status = LocomotionMoveTo.Status(world, self);
…
if (status == NodeStatus.Failure) return NodeStatus.Failure;   // ⬅ the locomotion move's failure, propagated
```

🔒 **There is no go-around handling here at all** — no branch, no comment, no mention. ⭐ It is a **generic pass-through** of the landing move's status, which
reads as *"if the move to the spot fails, give up"*. ⇒ ⛔ **the behaviour ending on a go-around is a SIDE EFFECT, not a design choice** — which is what the A-vs-D
question hung on.

### ⭐ So the lean is now **D**, with a shape

| ⭐ D, refined | |
|---|---|
| **when the landing move fails AND the aircraft is airborne with a fresh go-around** (`GoArounds` just incremented), **re-enter the approach and return `Running`** — keeping `GateSince` | ⇒ the behaviour never ends, `DoWhenIdle` never restarts it, **the clock survives, and no new state is added anywhere** |
| ⛔ **every OTHER failure still fails** | ⚠ **D must not blanket-swallow `Failure`** — that would hide real ones (no route, a dead engine, a refused move). The go-around case is the only one to absorb |
| ⭐ why D over A | 🔒 A moves the clock into a per-entity component to survive an ending that **should not be happening**; D removes the spurious ending instead. ⭐ *One implementation per concept* — ⛔ A leaves the restart loop in place and works around it |

⚠ **Still a lean, not a decision** — ⭐ but the question I said would settle it is now answered, and it points one way. ⛔ What would still change it: a reason
the behaviour **should** end on a go-around (so a higher SOP row can take over) — ⚠ **I searched `PlaneSop` and found no such row**; its only other row is the
fuel/ordnance one, which would fire on its own condition anyway.

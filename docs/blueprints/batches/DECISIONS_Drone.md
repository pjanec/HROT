<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 (newest first)
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — §3: a row needing a decision is SKIPPED here, never guessed
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the sweep these came from
  - ../../DESIGN_Parallel_Simulation.md — §18.2 / §18.2a, the last-tick view and who declares
  - ../../DESIGN_Civilians_And_Crowd_Control.md — the CE-3559 row (Demeanour at birth, civilian class only)
-->
# DECISIONS — drone lane (newest first)

## 1. `CE-3559` / `CE-8340` — a component ADDED MID-RUN is absent from the last-tick world, so every cross-entity reader that frame THROWS. Who fixes it, and where?

**Status: SKIPPED — needs a decision (PROTOCOL §3). Measured `2026-12-23`, merged tree `7cf686778b`.**

### What I measured

`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, the ten civilian demos, `scripts/scenario-regression.sh`:
**8 of 10 abort.** Four distinct throws, each a *cross-entity read of a component the entity did not have at the last-tick capture*:

| scenario | throw | the call chain |
|---|---|---|
| `ua-armed-surrender` | `a read of Demeanour on entity 0 while processing 5` | `Gestures.Of` ← `ThreatDanger.ShowsHandsUp` ← **`AimAndFireExecutor.HoldOf`** (the WEAPON phase) |
| `ua-civ-police-line` · `ua-civ-provocation` | `a read of EffectState on entity 14 / 15` | `Effects.Read` ← `Effects.IsDown` ← `HoldTheLineBehavior.Nearest` |
| `ua-armed-gas-throwback` | `a read of AreaEffectCloud on entity 20` | `CloudTable.Unchanged` ← `CloudTable.Build` ← `AreaEffectClouds.Of` |
| `ua-civ-routine-alarm` · `ua-civ-contagion` | no abort — **verdict reds** (*at least four never hear anything*, *the far civilians stay in Routine*) | a separate, behavioural half of CE-8340 |

### The mechanism, pinned

⚠ **The error text lies about the cause.** `ParallelReadCheck.OtherUnmanagedRO` (`ParallelReadCheck.cs:194-203`) falls to the SAME `Undeclared` throw for two different conditions — the type is not declared, **and** the type is declared but `last.HasUnmanagedComponentUntraced<T>(e)` is false. 📐 `Demeanour` **IS** declared (`BrainReads.cs:138`), so this is the second case.

⭐ **And the guard cannot help**, which is the heart of it. `Gestures.Of` reads:
```csharp
view.IsAlive(unit) && view.HasComponent<Demeanour>(unit) ? view.GetComponentRO<Demeanour>(unit).Kind : GestureKind.None
```
`HasComponent` answers from the **LIVE** world; `GetComponentRO` on another entity answers from the **LAST-TICK** world. ⇒ **a check-then-read across two different worlds**: the guard says yes, the read throws. 📐 Proven by the throw itself — had `HasComponent` consulted the last-tick view it would have returned false and `GetComponentRO` would never have run.

### Why the existing fix does not cover it

`CE-3559` was already fixed once, and the design says exactly how far: [DESIGN_Civilians_And_Crowd_Control](../../DESIGN_Civilians_And_Crowd_Control.md) §CE-3559 — *"**a civilian-class man** is created WITH his `Demeanour` (calm, no gesture): `CivilianMind.Born`, called by `BehaviorTkbTranslator` for a template whose DIS is civilian class (`Armament.IsCivilianClass`)"*, against the very symptom *"a hostile's brain judged him that frame (`Gestures.Of` ← `ThreatDanger.ShowsHandsUp`) … and threw"*.
📐 One caller: `BehaviorTkbTranslator.cs:104`, inside `if (Armament.IsCivilianClass(template.DisType))`.
⇒ **a SOLDIER who first gets a `Demeanour` mid-run (`Gestures.Set`, `Gestures.cs:48`, the hands-up add) is not covered** — and that is precisely `ua-armed-surrender`, which CE-8340 itself distinguishes as *"the soldier's hands-up add, not CE-3559's civilian"*.

### The claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the throw is *declared-but-absent-from-last-tick*, not *undeclared* | ✅ `BrainReads.cs:138` declares `Demeanour`; `ParallelReadCheck.cs:199-202` merges both cases into one throw | ✅ `DESIGN_Parallel_Simulation` §18.2a |
| `HasComponent` is live, `GetComponentRO` (cross-entity) is last-tick | ✅ proven by the throw firing *after* the guard in `Gestures.Of` | ⛔ **searched `docs/` and `.dev/` by topic — no design states this asymmetry.** That is itself the finding |
| `Born` covers civilian-class only | ✅ `BehaviorTkbTranslator.cs:104` | ✅ the CE-3559 design row, verbatim |
| the soldier path needs the same guarantee | ✅ `ua-armed-surrender` throws on exactly that chain | ⛔ no design covers a soldier's `Demeanour` at birth |
| `EffectState` / `AreaEffectCloud` are the same shape, not three separate bugs | ⚠ **inferred from the three stacks, not isolated by a probe** — each is a cross-entity read of a component the entity gained mid-run | ⛔ not searched per type |

### The options, and my lean

| # | option | cost | risk |
|---|---|---|---|
| **A** ⭐ **my lean — widen `Born` to every man who can gesture** (drop the `IsCivilianClass` gate) | one line + its rail | every man carries a `Demeanour` (unmanaged: `Kind`/`Mode`/`Fear`/`Anger`). ⚠ **It changes every man's component set** — memory, the recording's chunks, and `EntityDemeanourTranslators` on the wire (sends on change, so a default should cost nothing — ⛔ *not measured*). It also only fixes the `Demeanour` third |
| **B** | **a `TryGetOther<T>` cross-entity read** that answers "absent last tick ⇒ default" instead of throwing | an engine API + every call site that guards with `HasComponent` | ⭐ fixes all three throws at once and removes the two-worlds trap for good; ⛔ biggest blast radius, and it must NOT become a tolerant reader that hides real undeclared reads — the *undeclared* case must still throw, which means splitting the one throw into two |
| **C** | make `HasComponent` view-consistent inside a phase (answer from the last-tick world for another entity) | engine | ⛔ silently changes the meaning of every `HasComponent` in a phase; I would not do this without the engine owner |
| **D** | declare nothing, fix each site | — | ⛔ rejected: the sites are a moving target; three found tonight is not the set |

🔒 **What I would do if it were mine alone: A now** (it is small, it matches the design's own intent one scope wider, and it clears `ua-armed-surrender`), **and file B as the real fix** — because A leaves `EffectState` and `AreaEffectCloud` throwing, and the next component added mid-run repeats this a fourth time.

⛔ **Why I am not just doing A**: it changes the component set of **every man in the simulation**, which is a design decision with recording and wire consequences (CLAUDE.md, *"NEW COMPONENTS"*), and the owning design deliberately scoped the fix to civilian class. That is the coordinator's or the user's call, not a bug-sweep lane's.

**What unblocks me**: a yes to A (I build it with its rail tonight), or a steer to B with an owner.

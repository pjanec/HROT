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

## 2. `CE-3554` — `bulldozer-armour` asks four riflemen to put 20 rounds into a dozer they cannot hurt. Is the CHECK wrong, or the behaviour?

**Status: SKIPPED — needs a decision (PROTOCOL §3). Measured `2026-12-23`, merged tree `532b5a3ea3`. The row's own open question is now ANSWERED; what is left is a judgement.**

### What I measured

The row says: *"Either the four riflemen do not fire at the dozer or the shot cue does not count their hits — not determined here."* **It is the first branch, and absolutely:**

| probe (temporary checks, run, file restored — `git status` clean) | result |
|---|---|
| **A** any rifleman fires at all (no target, no hit) | ❌ **never** |
| **B** a rifleman AIMS at the dozer | ❌ never |
| **C** a rifleman HITS it — `n: 1`, not 20 | ❌ never |
| **D** anyone at all hits the dozer | ❌ never |

⇒ zero rounds, at anything, in 90 s. Not a threshold, not aiming.

### Two explanations ruled out

| candidate | ruled out by |
|---|---|
| *the shot cue does not count their hits* | the **RPG rows use the identical cue shape** (`on: shot, by, at, hit`) in the same run and PASS — 3 hits at 14.47 s |
| *the `*Rifleman` wildcard does not match* | `ScenarioVerification.cs:1690` — `who.StartsWith('*') ? name.Contains(who[1..]) : …` ⇒ `*Rifleman` matches `Rifleman 1`…`4` |

### The cause — the scenario is a controlled experiment and the only variable is the weapon

`Rifleman 1` and `RPG Man` carry **identical** `Behavior` and `Roe`:
`CombatPosture` targeting their own dozer, `Roe { Fire: FireAtWill, Reactions: StayOnTask, SetBy: Superior }`.
They differ only in type — **2002 rifleman vs 2003 RPG man**. The RPG man engages; the riflemen never do.

`WeaponChoice` *"ranks the unit's MOUNTS … against the target — **effectiveness vs its armour**"* and returns no mount when `score <= MinUsableScore` (`0.01f`, `WeaponChoice.cs:70,80`). ⇒ a rifle against a 1000-HP TKB 112 dozer is not a usable weapon, so the man never shoots.

⚠ **Honest limit: I did not step the scorer.** The mechanism is read from the code plus the scenario's controlled difference, not traced live. If that matters to the decision, it is one debugger session.

### The claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the riflemen fire nothing | ✅ probes A–D | — |
| the cue works in this run | ✅ the RPG rows pass with the same shape | ✅ `DESIGN_Scenario_Regression` §3 |
| orders and ROE are identical between the firer and the non-firers | ✅ `scenario.json` | — |
| a rifle is not a usable mount vs armour | ⚠ **read, not stepped** — `WeaponChoice.cs:9,70,80` | ✅ *"the RPG goes to vehicles"* (Aggregate Squad R-3, quoted in `WeaponChoice.cs:23`) |
| the physics is already pinned WITHOUT a run | ✅ `BulldozerArmourTests.SmallArms_AndTheHeavyMachineGuns_DoNothing_OnAnyFace_SoAnyNumberOfHitsLeavesItAlive` | ✅ the checks file's own `$doc` says exactly this |

### The options, and my lean

| # | option | consequence |
|---|---|---|
| **A** ⭐ **my lean — the CHECK is wrong; reword it to the realism it stands for (R-3130)** | *"the squad hits the rifle dozer (20 rounds)"* asks for behaviour a real squad would not show — emptying magazines into armour that cannot be hurt — in order to re-prove physics `BulldozerArmourTests` already pins. R-3130: *an outcome row red after a realistic behaviour is reworded, never the behaviour bent.* Reword to the realism (e.g. **"no rifleman wastes rounds on the dozer"**, which is what the engine actually does) and let the unit rail own the bounce numbers |
| **B** | **the BEHAVIOUR is wrong** — a man under `FireAtWill` ordered onto a target should fire even if ineffective (suppression, no better option) | then `WeaponChoice`'s `MinUsableScore` gate needs an "ordered at it anyway" path. ⚠ Blast radius: every unit that currently declines a hopeless engagement would start firing |
| **C** | change the SCENARIO so the riflemen have a reason to fire (an infantry target beside the dozer) | keeps both the check and the behaviour, but it stops being an armour test |
| **D** | leave it red | ⛔ it is red today and `CAPABILITIES.md` marks the scenario ✅ — the worst of both |

🔒 **My lean is A**, and the strongest evidence for it is the checks file's own `$doc`: the bounce is already proven without a run, so this row buys nothing and costs realism.
⛔ **Why I am not doing it**: it edits a scenario's acceptance criteria, and R-4277 makes a scenario's rows the definition of the feature working. That is the owner's call.

**What unblocks me**: a yes to A (I reword the row and re-run), or a steer to B/C.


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

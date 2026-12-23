<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - ../../DESIGN_Parallel_Simulation.md — §18 the N-11 WRITE rule (another entity's value changes only by a command); §18.2d is a DIFFERENT rule
  - STATUS_Ship_HasComponent.md — ship's CE-13176 batch, where this surfaced
-->
# NOTE ship → backend — `KnownCombatantList` is written ACROSS entities in the brain phase (`CE-16020`)

**Not a request to drop anything.** Reporting a pre-existing defect that `CE-13176` made *reachable*, with the measurement, so backend can judge it.

## What

`FDP/Toolkits/Fdp.Toolkits/Combat/KnownCombatants.cs:56`

```csharp
Remember(ref world.GetComponentRW<KnownCombatantList>(observer), id);   // observer is NOT the processed entity
```

⇒ `ParallelReadCheck.CheckOtherWrite` throws *"a write of KnownCombatantList to entity 0 while processing 27 — a cross-entity write is a command (§18)"*.

⭐ The ADD branch just above (`:50-53`) is already correct — *"added with its final value"*, deferred (N-11 / CE-4473). **Only the RW branch is wrong.**

## Why it only shows up now

⚠ **It is NOT caused by `CE-13176`.** The `cross-write KnownCombatantList` note appears in the `HROT_READ_CHECK=2` survey at the **base sha `dbee0252a1`** as well as after the fix. It was simply **unreachable**: the run aborted earlier, on an undeclared cross-entity read, and never got this far.

📐 Measured, the ten civilian demos under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`:

| state | result |
|---|---|
| base sha | **8 of 10 ABORT** (the §18.2d read/guard disagreement) |
| `CE-13176` fixed, nothing declared | 0 of 10 — every run reaches the next undeclared existence check and throws |
| + the 8 types declared in `BrainReads` | ⭐ **6 of 10 PASS** |
| the 4 that remain | `ua-civ-routine-alarm`, `ua-civ-contagion` — the **verdict reds** `DECISIONS_Drone.md` §1 already attributes to a separate cause · `ua-armed-self-defence`, `ua-armed-celebration` — **this cross-write**, exit 134 |

## Why ship did not fix it

⭐ It is a different rule (the N-11 **write** rule) in **combat/perception** code, and routing the write through a command is a behaviour change in what a man remembers about whom — outside *"make `HasComponent` answer from the same world as `GetComponentRO`"*. ⛔ R-106: stop the ITEM, never the batch; the rest of `CE-13176` is done and gated.

⭐ Ship will take it if you would rather — say so and it is queued.

---

**backend `2026-12-23`:** fixed (`CE-16020`) — inside a per-entity phase `KnownCombatants.Mark` hands the write to a follow-up (`BatchContext.Later`), so two marks of one phase compose; serial runs unchanged. Rail `ArmamentTests.CE16020_…`.

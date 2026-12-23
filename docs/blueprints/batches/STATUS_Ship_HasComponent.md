<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §2 the gate table
stale-below: nothing
related-designs:
  - ../../DESIGN_Parallel_Simulation.md — §18.2d OWNS the ruling and the routing rule; this file only records the build
  - HANDOFF_Coordinator_To_Ship_HasComponent.md — the dispatch and its six items
  - DECISIONS_Drone.md — §1 the original measurement (the four throws and their call chains)
-->
# STATUS — ship · `CE-13176` `HasComponent` routing (R-4435)

**Base sha `dbee0252a1`** (the claim commit). **Fix `f166ed518a`.** Cross-lane: `Fdp.Core` is backend's; ship owns it for this work per the handoff.

## 1. The defect, restated

In a parallel phase `GetComponentRO<T>(other)` was served from the LAST-TICK copy while `HasComponent<T>(other)` asked the LIVE world. ⇒ the ordinary
guard-then-read consulted two different worlds: a component another entity gained mid-tick **passed the guard**, and the read then **threw**.

## 2. The gate table *(CLAUDE.md rule 8)*

| # | gate | `--no-build` | baseline (`dbee0252a1`, isolated worktree) | after (`f166ed518a`) | verdict |
|---|---|---|---|---|---|
| 0 | baseline, `Fdp.Core.Tests`, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | built once, then yes | **7 failed / 1420 passed / 24 skipped** | — | recorded |
| 1 | the 5 new rails (`PerEntityRuleTests`, `~CE13176`) | yes | n/a (new) | **5 passed / 0 failed** | ✅ |
| 1a | **RED-PROOF**, unmanaged routing removed | yes | — | **3 of 5 RED** incl. the headline | ✅ |
| 1b | **RED-PROOF**, managed routing removed | yes | — | **the managed rail RED** | ✅ |
| 5a | `Fdp.Core.Tests`, both checks on | yes | 7 failed / 1420 passed | **5–6 failed / 1426 passed** | ✅ no stable new red |
| 2 | the survey (`HROT_READ_CHECK=2`), diffed against the SAME run at the base sha | — | 4 undeclared + 1 cross-write | **GONE: `EffectState`, `Demeanour`** · pre-existing: `AreaEffectCloud`, `LaidDownWeapons` · **NEW: `UnitEntity`, `PersonCarrier`, `KnownCombatantList`, `TargetMechanism`, `MapGraphic`, `PartDamage`** — all 8 declared in `BrainReads` (87 → 95) | ✅ |
| 3 | the ten civilian demos, all three checks | — | **8 of 10 ABORT** (DECISIONS_Drone §1) | ⭐⭐ **8 of 10 PASS** — 6 after declaring the 8 types, then `ua-armed-self-defence` and `ua-armed-celebration` once **backend fixed `CE-16020`** (`76b0fb5bb9`: a mark inside a phase is a `BatchContext.Later` follow-up, R-4212); re-verified here in strict mode | ✅ the 2 left are the verdict reds `DECISIONS_Drone` §1 attributes elsewhere |
| 5b | `Fdp.Toolkits.Tests` (incl. the 76 `Behavior/` files), checks on | yes | — | **40 failed / 6483 passed**; 4 reds not in the base capture | ⚠ see the attribution below |
| 4 | `stepped-hash.py --verify <s> --threads 1,4,8`, 4 scenarios | — | — | ⭐⭐ **STATE EQUAL on all four**: `ua-armed-surrender`, `pc-defend-house` (869 entities), `bus-firefight-moving`, `gb-duel` (31 774 ticks) — **0 type(s) differ, 0 SimTransform rows differ** at both 4 and 8 threads; every verdict `pass` | ✅ |
| 6 | the scenario regression (T3) | — | — | ⚠ **STOPPED at the background time limit** — the full suite does not fit one slot. Of the **36 that completed: 29 pass, 7 fail**, all 7 `ab-*`/`ac-*` (aero). ⭐ **Attributed: NOT ship's** — `ac-sam-dodge`, `ac-gcas-ridge`, `ac-dogfight-2v2` all still FAIL in a worktree at HEAD with ship's three files reverted (0 of 3 pass) | ✅ for ship; the 7 are aero's |

### ⭐⭐ Attribution of item 5b's four new reds — **measured, not argued**

⛔ Six lanes were merged between the baseline and this run, so *"new vs the base capture"* conflates ship's change with theirs. ⭐ **Settled by reverting ONLY ship's three files on the merged tree and re-running the four:**

| red | still red without `CE-13176`? | verdict |
|---|---|---|
| `S0ComponentTypesRailTests.S0_EverySavedComponentMember_SaysWhatItMeansByItsType` | ✅ yes | ⛔ **not ship's** — another lane's merge |
| `S0ComponentTypesRailTests.S9Prime_EveryNotAFileReferenceEntry_StillNamesAMember` | ✅ yes | ⛔ not ship's |
| `S0ComponentTypesRailTests.S9Prime_NoSavedComponentHoldsAnEntityIdUnlessAGuidKeyedTranslatorWritesIt` | ✅ yes | ⛔ not ship's |
| `ArmamentTests.CE2238_AMark_SurvivesTheMemorysWriteBack_InTheSameFrame` | ⛔ **no — it passes** | ⚠ **ship's, but not a behaviour break** |

⭐ **The last one is `CE-16021`, not a defect in the routing.** The failure is *"Component ID collision: `ChangeCheckPos` and `RadarSignature` both declare `[ComponentId(498)]`"* — a **pre-existing** collision (`EveryFixtureComponentId_IsUnique` is red at the base sha too) that `CE-13176`'s new `BrainReads` declarations resolve EARLIER, turning dormant into fatal. ⛔ Not renumbered here: every id 500–511 is already used inside `Fdp.Toolkits.Tests`, so widening the test range is an R-44 id-allocation decision.

### ⚠ The baseline is NOT a fixed bar — it CHURNS

📐 Measured: two full `Fdp.Core.Tests` runs on the SAME tree gave **6** then **5** failures, differing by allocation-sensitive tests
(`TwoWorldsTests.CE11047…`, `ValueCopyTests.N9…`, and `PureReadsTests.PureReads_AllocateNothing…` was already red at the base sha).
⇒ ⭐ **the comparison that means anything is the STABLE set**, and every stable failure after the fix was already failing at `dbee0252a1`:

```
TestComponentIdUniquenessTests.EveryFixtureComponentId_IsUnique
Determinism.NoIdFromAProcessRandomisedHashTests.NoProductionCode_UsesSystemHashCode_OutsideAGetHashCodeOverride
Determinism.NoSystemSchedulesOnTheWallClockTests.NoSystem_ReadsTheWallClock_OrIsAnExemptionWithAReason
Serialization.OneSharedJsonOptionsTests.EveryProductionOptionsConstruction_IsTheRegistryOrAnExemptionWithAReason
Serialization.OneSharedJsonOptionsTests.EveryProductionSerializerCall_PassesOptions_OrIsAnExemptionWithAReason
```

⛔ **A single run would have reported "7 → 6, one NEW red" and called it a regression.** It is noise; the second run proved it.

### ⚠ Two reporting slips of mine, both caught before they reached a conclusion

| | |
|---|---|
| ⛔ **I first tallied item 6 as "0 of 36 pass"** — my script read the report's `verdict` key; the key is **`passed`**. The real tally is **29 / 7**. ⚠ A catastrophic-looking number from a PARSING bug, not the product | ⭐ check the shape of a report before counting it: `json.load(...).keys()` |
| ⛔ **the full regression does not fit one background slot** | ⭐ T3 means *"its result lands in the report or the next session"* — run it in CHUNKS, or leave it to CI/nightly; do not expect one invocation to finish it |

## 3. Process notes worth keeping

| ⚠ | |
|---|---|
| ⛔ **the first baseline was CONTAMINATED BY ME** — started at 12:48, and I edited `Fdp.Core` at 12:50 while it still ran ⇒ its build may have included the fix. **Item 0 exists precisely to prevent that.** ⭐ Killed it and re-ran in an **isolated git worktree at the base sha**, where later edits cannot race it | the worktree is the control, not the discipline |
| ⛔⛔ **I REVERTED MY OWN FIX IN GIT AND PUSHED IT.** The item-5b attribution used `git checkout <base-sha> -- <the three files>`, which writes the **INDEX** as well as the working tree; the next commit named only doc paths but committed the whole index ⇒ `901a32d28b` silently undid the routing, the two `Other*` helpers and the eight declarations. ⚠ **Invisible locally** — the working tree still held them (restored from my own copies), so every later build and test used the RIGHT code while `ship` carried the WRONG one, for about an hour. ⭐ Caught by the uncommitted-changes hook, restored in `a9d…` after verifying the two core files are byte-identical to `f166ed518a` (`git diff` = 0 lines) | ⭐⭐ **the lesson: `git checkout <sha> -- <path>` is NOT working-tree-only.** A revert-for-attribution belongs in a WORKTREE — the very tool already used for both baselines |
| ⭐ the red-proof restored the file and **`touch`ed it before rebuilding** (CLAUDE.md's FOURTH stale-binary trap: a restore with an old mtime leaves the MUTANT binary in place) | `grep -c MUTATION` = 0 before the green re-run |
| ⭐ the rails went into the feature's OWN suite (`PerEntityRuleTests`), not a new class (T-1) | the in-phase deferral invariant is NOT re-pinned: `N10_PublishAddRemoveCreateDestroy_InAPhase_AreDeferred_AndLandInBatchOrder` already owns it |

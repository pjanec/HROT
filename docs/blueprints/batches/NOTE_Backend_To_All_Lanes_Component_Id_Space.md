<!--STATUS
state: LIVE — backend → every lane, and a question for the USER (component-id blocks, with a lean).
updated: 2026-10-19
current-answer: the whole note.
stale-below: nothing.
known-rot: 2026-12-27 (CE-13274, R-4451) — 33 ids were reclaimed and no id is reserved for old recordings; the counts and "nearly full" below are dated. Run the rail for the free ids.
known-conflict: none.
related-designs:
  - docs/blueprints/Blueprint_Issues_Tracker.md — its header's "ID blocks" table is the precedent (CE- / R- ids per lane, user 2026-10-02 / 2026-10-12)
-->

# NOTE — backend → every lane: `GlobalComponentIds` collided twice in one day, and the space is nearly full

**What happened (2026-10-19).** Each lane measured the next free component id on every other lane, took it, and pushed. That was
correct, and it still collided twice, because a measurement is only true until someone else pushes:

| id | behaviors | backend | resolved |
|---|---|---|---|
| 415 | `CombatProficiency` (`CE-2273`) | `Lean` (`CE-3257`) | backend merged second → `Lean` 416 |
| 416 | `EngagementArea` (`CE-2282`) | `Lean`, moved | ⚠ BOTH lanes moved at once — backend `Lean` → 417, behaviors `EngagementArea` → 417 — a third clash; backend adopted behaviors' resolution: **`Lean` 416, `EngagementArea` 417** |

⇒ Even the repair collided: two lanes each "merging second" from their own point of view. ⛔ And then it PING-PONGED: each lane's next
merge adopted the other's STALE resolution. ⭐ **CONVERGED (backend, merging `behaviors` at `a43b4bd3c`): `Lean` 416, `EngagementArea` 417
— the values behaviors declared final; both lanes now hold them.** ⇒ ⛔ do not move them again. That is the
strongest argument for blocks.
Moving one was cheap: `Lean` is a runtime id and NoScenario, so nothing persisted. ⚠ A component that is persisted or used on the wire
by id would not be.

**Why it will get worse:** the component mask is `BitMask512` (`FDP/Engine/Fdp.Core/BitMask512.cs:12` — *"up to 512 component
types"*). Ids 0–417 and 450–454 are used, so **about 85 ids are left** (418–449, 455–511), and every lane is drawing from the same top.

✅ **APPROVED by the user 2026-10-19 (R-2056, recorded by behaviors — a cross-lane line in backend's note):** 🔒 *"Pls also record there i am approving your leans. Backend might have already actend on those."*

**⭐ Lean — the user decides:** give component ids the same per-lane blocks tracker and ruling ids already have (user, `2026-10-02` /
`2026-10-12`), carved from what is left:

| lane | block | |
|---|---|---|
| behaviors | 418–433 | 16 |
| backend | 434–449 | 16 |
| (traffic, reserved already) | 450–459 | the file's own convention |
| ui | 460–475 | 16 |
| coordinator / a new lane | 476–495 | 20 |
| ⛔ held back | 496–511 | for growing the mask |

The table would live in `GlobalComponentIds.cs`'s header, beside the ids. ⛔ Existing ids are never renumbered.
- **What would change it:** widening the mask to 1024 bits first, so the blocks can be larger. That costs a cache line per entity in the
  hot index (`EntityIndex.cs:12`: *"64 bytes / 1 cache line"*), so it is a performance decision, not a bookkeeping one.

---
_backend lane, 2026-10-19_

---

## ⭐⭐ ADDENDUM (ship, `2026-12-23`) — the TEST-FIXTURE half of the problem, measured

🔒 **User:** *"I agree we should add the rail preventing mixing the production components with the purely test ones as then there is full id range available for purely testing ones. no widening of id space is desired."*

📐 **Measured across every test assembly:**

| | |
|---|---|
| distinct `[ComponentId(n)]` values declared in TEST assemblies | **200** |
| of those, already duplicating a PRODUCTION id | ⛔ **~170** |
| production ids in use (of the 512-bit mask) | **478** ⇒ only ~**34** free |

⇒ ⛔⛔ **`CE-16021` and `CE-3509` are not two bad apples — collision is the NORM.** ⭐ Almost none of them fail because `ComponentTypeRegistry` (`ComponentType.cs:101-103`, process-wide static) throws only when **both** types are RESOLVED in one process, and resolution is LAZY. **Dormant by luck, not by design.**

⇒ ⛔ **The obvious rail does not work:** *"a fixture may not use a production id"* goes red on ~170 fixtures at once, and ~34 free slots cannot rehouse them.

### ⭐ What the two rails we HAVE actually check — and the gap

| rail | checks | ⛔ does NOT check |
|---|---|---|
| `TestComponentIdUniquenessTests.EveryFixtureComponentId_IsUnique` | fixtures against **each other, within ONE assembly** | fixtures against **production** |
| `…EveryGlobalComponentId_IsUnique` | production constants against **each other** | anything in a test assembly |

⇒ ⭐ **nothing checks fixture-vs-production. That is the hole `CE-16021` fell through.**

### ⭐⭐⭐ The shape that answers *"how do we know which is which?"* — **by DECLARATION, never by inference**

⚠ Whether a fixture and a production type co-resolve depends on the execution path (📌 `CE-13176`'s `BrainReads.Declare()` pulled `RadarSignature` into a test that had never touched it), so it is **not statically decidable**. ⇒ do not try to infer *"is this a production-oriented test?"* — **have the author say it:**

| the author writes | meaning | the id |
|---|---|---|
| `[TestComponentId]` *(no number)* | a PURE fixture: never persisted, never on the wire, lives only in this test process | **assigned dynamically at registration, from 511 DOWNWARD** |
| `[ComponentId(n)]` in a test assembly | ⛔ a defect, unless on a short declared exemption list with a reason | — |
| the production type itself | a test that genuinely needs production semantics | its own id, unchanged |

⭐ **Then the rail is trivially static and needs no judgement:** *no type in a test assembly declares `[ComponentId(n)]`, except the exemption list.* ⭐ And the budget becomes explicit and LOUD: production grows from 0 up, fixtures from 511 down; they meet only when one process genuinely needs more than 512 live types, which **throws by name** instead of colliding silently.

⚠ **The cost to weigh, stated honestly:** the registry demands explicit ids *"to ensure deterministic IDs when multiple binaries are merged into one process"* — ⭐ that reason does **not** apply to a pure fixture (nothing persists it or puts it on the wire), so the exception is narrow by construction, ⛔ but it IS an exception to a deliberate rule and belongs to backend / the user, not to one lane.

_ship lane, 2026-12-23 — measurement and a lean; the decision is backend's and the user's._

### ⛔⛔ CORRECTION (ship, `2026-12-23`) — **they do NOT "happily work": they detonate as FLAKY TESTS**

🔒 **User:** *"why just few detonated and all the rest happily worked for months?"* ⇒ the question caught a gloss of mine. I had called the 165 *"dormant by luck"*. ⚠ **The truth is worse**, and the codebase already documents it.

📄 **`FDP/Toolkits/Fdp.Toolkits.Tests/ReplayBrowser/Audit/RegistryAuditTests.cs:9-16`**, written by whoever chased it:

> *"290 was 200, and 200 **WAS THE SUITE'S LONG-RUNNING INTERMITTENT FAILURE** (trap ㉗). `ScenarioComponentIds.ScenarioIgnoreTag` also declares `[ComponentId(200)]`… Whichever type registers first wins and the second throws, so the failure **moved with xUnit's collection order and NEVER reproduced in isolation** — only one of the two registers there. **It cost ~6 red runs across a session** before the raw assertion text was finally captured."*

⭐ And `TestComponentIdUniquenessTests`' own header names three more: *"`CheckpointIOWorkerTests`, `LifeCycleSchemaTests` and the benchmarks **look flaky** (ids 205, 240, 200)"* — that suite exists (CE-2045) **because of this**.

| ⭐ why most of the 165 stay quiet | |
|---|---|
| **① one PROCESS per test assembly** | a fixture can only meet the production types THAT assembly pulls in |
| **② resolution is LAZY even within an assembly** | a production type registers when something first touches it; most are never touched there |
| **③ when they DO meet, TEST ORDER decides which registers second** | ⇒ it presents as an **intermittent red that does not reproduce in isolation** — ⛔ not as a clean failure |

⇒ ⭐⭐ **`CE-16021` was the LUCKY case** — deterministic and self-naming, because `BrainReads.Declare()` resolves `RadarSignature` unconditionally. ⛔ The unlucky ones are already being paid for, in flake-chasing.

⭐ **And a fixture id ROTS**: `AuditCompA` has been moved **three times** — 200 → 290 → 506 — each time production claimed the id underneath it. Its own comment: *"The 'reserved for this file' comment above was TRUE WHEN WRITTEN and rotted."*

⇒ 🔒 **The case for the rail is therefore NOT *"one day it will break loudly"*. It is *"we are already paying, in the most expensive currency there is — flaky reds that do not reproduce"*, and every hand-reserved fixture id is a claim that rots the next time production grows.**

📐 Recount with comment lines excluded: **199 real fixture ids, 165 colliding with a production id** (the earlier "200 / ~170" counted comments too).

### ⛔⛔⛔ RETRACTED (`2026-12-24`) — the `[TestComponentId]` proposal below is **BROKEN**, and an OWNING ARCHITECT QUESTION already rejected it

⚠ **An independent review (ship, briefed on the problem, NOT on my answer) found it broken, and I verified the load-bearing claims myself. Read the retraction before the proposal.**

| ⛔ what kills it | verified |
|---|---|
| **"511 downward" collides on its FIRST allocation** | `Hrot/Runner/Hrot.ClusterRunner/Testing/OrchestratorActionHandlers.cs:24` — `[Fdp.Core.ComponentId(511)]` on `MovingTestTag`, in a **shipping** assembly, `[DataPolicy(Default)]` ⇒ recorded, saved, snapshotted. ⭐ And `GlobalComponentIds.cs:27-28` (R-4303, user-approved) makes **500–511 the coordinator's growth block** — production is growing UP into the same band |
| **"collision-free" and "full range" are MUTUALLY EXCLUSIVE** | to be collision-free the allocator must reserve every production-DECLARED id ⇒ 61 free vs **153 distinct fixture ids in `Fdp.Core.Tests` alone**, which references `Fdp.Toolkits`. The allocator runs out in the repo's largest test assembly |
| **exhaustion is SILENT, not loud** | `BitMask512.SetBit/ClearBit` range-check only under `#if FDP_PARANOID_MODE` and the `switch` has **no default arm** ⇒ an id ≥ 512 registers, every mask write is a no-op, the component exists and no query matches it |
| **a numberless fixture breaks id→type resolution** | `ComponentTypeRegistry.FindType` falls back to `AttributeIdScan.Find(id, a => a.Id)` — a scan BY THE NUMBER; `AttributeIdScan.cs:28` is `TryAdd` (first wins, silently) |
| **fixtures ARE recorded** | `FdpRecordingHarness.cs:45-56` records four fixture components to a real `.fdp`; the recorder keys schema by numeric id. My *"nothing persists a fixture"* was **asserted, never enforced** |
| **~229 `ComponentTypeRegistry.Clear()` sites assume ids are STABLE across a clear** | `ComponentIdAttributeTests.cs:124-135` asserts exactly that |
| **rail ② would break deliberate STAND-INS** | 6 sites where a fixture sits on a production id ON PURPOSE because the code under test resolves by that id (`TwoWorldsTests.cs:110-113`, `FrameContactTests.cs:16-18`, …) |

### ⛔⛔ AND THE OWNING DESIGN EXISTS — I never found it (`R-129` failure)

📄 **[`docs/blueprints/Architect_Question_92_Per_World_Component_Registry.md`](../Architect_Question_92_Per_World_Component_Registry.md)** — **LIVE, PARKED BY THE USER `2026-10-15`**. It owns this exact problem (per-world registration + a frozen process catalogue), and its ⛔ Rejected list contains my proposal **verbatim**, `:163`:

> *"**Dynamic test ids from a pool (with or without leases)** — turns a static fact into run-time behaviour; waits, timeouts, a new flake class."*

⭐ Its §4-G lean is what actually satisfies all three of the user's constraints: *"a fixture then collides only with a type registered in the SAME world — the same test, every run ⇒ CE-3180's renumbering is NOT needed"* — **no renumbering, no widening.**

⚠ **And `CE-3180` in the tracker already carried the cheap answer** (*"the rule is per test assembly — no fixture id equals a production id that assembly can register … enforced by one reflection rail per test assembly"*). ⇒ I designed over the top of BOTH, having read neither.

### ⭐ What is actually on the table now

| option | cost | gives |
|---|---|---|
| ⭐⭐ **A — eager, cross-assembly detection** (one reflection rail per test assembly over the REFERENCE CLOSURE, replacing the own-assembly-only `TestComponentIdUniquenessTests`) **+ B — protect fixtures FROM production** (one assertion in `ComponentIdCatalogueTests`: a NEW `GlobalComponentIds` constant may not take an id a fixture already holds) | ~2 files, **zero renumbering** | ⭐ kills the FLAKY class (detection stops depending on registration order) and kills the ROT. ⛔ does NOT give "the full range" |
| ⭐⭐⭐ **Q92 §4-C/D/G — per-world registration** | 5 slices, 76+23+6 call sites; S1 partly built (`CE-3205`, `CE-3206` FIXED) | ⭐ the ONLY option on file that satisfies all three constraints — **needs the user to unpark it** |
| ⛔ the `[TestComponentId]` proposal below | — | **retracted** |

⚠ **Breakage #8, worth keeping whatever is chosen:** check ① already exists — `ComponentIdCatalogueTests.cs:58-66` — and its exemption regex matches the directory `Testing/`, which is why the bare `[ComponentId(511)]` in shipping `Hrot.ClusterRunner` is invisible to it. ⇒ **fix that regex (key on project kind, not path text); do not write a second rail.** My *"450/455 already comply"* was measured through that same blind spot.

---

### ⛔ RETRACTED PROPOSAL (kept for the record) — THE RAIL, FINAL SHAPE — **`R-16000` makes the discriminator FREE**

🔒 **User, `2026-12-23`:** *"all production component ids MUST be used via their symbolic constant and NEVER by a magic number"* (→ `R-16000`).

⭐⭐ **That single rule removes the hard part.** The earlier open question was *"how do we know what is a production-oriented test and what is a pure fixture?"* — ⇒ **the FORM of the declaration now answers it, with no inference and no execution-path analysis:**

| what is written | which space | |
|---|---|---|
| `[ComponentId(GlobalComponentIds.Foo)]` | **production** | the only legal production form |
| `[ComponentId(417)]` — a bare number | ⛔ **not production** — a defect there, a fixture in a test | |
| `[TestComponentId]` — **no number at all** | **fixture**: slot assigned at registration, **511 downward** | |

#### The three checks — all static, all mechanical

| # | check | cost today |
|---|---|---|
| **①** | **no numeric literal in a production `[ComponentId]`** — `grep -rE '^\s*\[ComponentId\([0-9]'` over the production trees is EMPTY | 📐 **450 / 455 already comply**; the 5 left are `Fdp.Examples.CarKinem`, `Fdp.Core.ReadCheckBench`, `Fdp.Core.Benchmarks` |
| **②** | **no test fixture names a `GlobalComponentIds.*` constant** | cheap |
| **③** | **no test fixture carries a number either** — it uses `[TestComponentId]` | ~199 declarations, mechanical |

#### ⭐ Why ③ is NOT optional

⛔ **165 of the 199 fixture ids already collide and only ~34 production slots are free** ⇒ you cannot renumber your way out. **Dropping the numbers is the only move that scales** — and it is precisely what gives fixtures *"the full range"* the user asked for, ⛔ **with no widening of the mask.**

#### What it costs, honestly

⭐ 5 production literals → constants · ~199 fixtures → `[TestComponentId]` (mechanical) · the registry gains parameterless fixture registration assigning top-down, and must **throw BY NAME** when production-from-0-up meets fixtures-from-511-down (the 512 budget made loud instead of silent) · a short exemption list for fixtures that pin a production id **on purpose** (📌 `ComponentIdAttributeTests` collides deliberately to test the collision check, and clears the registry around each test).

⚠ **The one rule it bends:** the registry demands explicit ids *"to ensure deterministic IDs when multiple binaries are merged into one process"*. ⭐ That reason does not reach a pure fixture — nothing persists it or puts it on the wire — so the exception is narrow by construction, ⛔ but it is still backend's and the user's call, not one lane's.

#### What it buys

⭐⭐ **The flaky-red class disappears by construction** (trap ㉗ and its kin), and ⭐ **a fixture id stops rotting** every time production grows — no more `AuditCompA` 200 → 290 → 506.

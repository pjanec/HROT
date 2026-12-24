<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §3 (the method — read this before touching anything) and §5 (the queue)
related-designs:
  - DESIGN_Tests_Use_Production_Components.md — the design: the rule, the exceptions, and the ELEVEN measured hazards
  - batches/STATUS_Ship_CE16024.md — the earlier per-project status (superseded by §4 here for counts)
-->

# RESUME — `CE-16024` · tests use PRODUCTION components

⭐ **Pick this up from ANY lane and ANY branch.** Nothing here is ship-specific except the ids already allocated.

## 1. ⭐ What the user asked for, and why

> 🔒 **User, `2026-12-23`, verbatim:** *"do we even need a test-only components? cant we use the production ones so the problems goes away completely?"*
> 🔒 *"We need to keep the rule that component id symbolic constants are kept in one single file."* · 🔒 *"no component id should ever be used as a magic number"*

📐 **The problem, measured:** a test that declares `[ComponentId(n)]` mints an id in the **same process-wide registry production uses** (`ComponentType.cs:101-103`). Two types on one id throw *"Component ID collision"* — but resolution is **LAZY**, so a fixture sits on a production id for months and detonates as a flaky red in an unrelated suite. 📐 **474 production constants, ~38 free, ~5/week ⇒ ~8 weeks to exhaustion.** ⛔ Widening `BitMask512` was ruled out by the user.

⇒ ⭐ **The fix is not more ids. It is that tests stop minting them.**

## 2. ⛔⛔⛔ READ THIS FIRST — **three of the eleven hazards are INVISIBLE to the build**

| # | hazard | caught by |
|---|---|---|
| §4b | a scenario round-trip **special-cases `SimTransform` BY NAME** ⇒ 3 entities became 0 | 🔴 the test |
| §4e | a converter substituting a FIXED ctor **drops field values** ⇒ reads back `0` | 🔴 the test |
| §4h | a **type-keyed registry** already claims the production component (production's own renderer came back, not the mock) | 🔴 the test |
| §4k | an **allocation rail** breaks because a converted type is now SHARED between classes | 🔴 a COMBINED run |
| §4g | ⛔ a **TEXT rename** of a short name (`A`, `B`, `C`) matched **43 files** | the compiler, by luck |
| §4f | the fixture is **shared across files** | the compiler |
| §4j | the **id's NUMERIC VALUE**, an **ATTRIBUTE**, or the **SIZE** is the subject | the test, or nothing |
| — | an orphaned `[StructLayout]`; a mangled initialiser; **field PATHS** (`.X` → `.Position.X`); locals bound by `ref var` | the compiler |

⇒ ⛔⛔ **A build-only gate ships silent wrongness.** ⭐ Every converted class runs **its own suite AND the whole project**, and any red is attributed against the base (`git stash` → rebuild → rerun).

## 3. ⭐⭐⭐ THE METHOD — six checks before any edit

| # | check | how |
|---|---|---|
| 1 | the fixture is **not used elsewhere** | `grep -rlw <Name>` **AND** `grep -rn "using .* = .*\.<Name>;"` — ⛔ an alias names the OUTER class, so grep misses it (§4k) |
| 2 | the test composes **no world with systems** | `new EntityRepository()` with nothing registered |
| 3 | nothing does **`Register(typeof(T))`** in a process-wide registry | §4h |
| 4 | not a **scenario save / load** round-trip | §4b |
| 5 | the name is **not in a string literal**, no `sizeof`, not a benchmark | ⚠ extract REAL string literals (comments stripped) — my first heuristic's false positives made the job look 3× smaller (§4i) |
| 6 | ⭐⭐ the **id value / attributes / size are not the subject** — **READ THE TEST NAMES** | ⛔ **cannot be scripted.** `Comp350` passed 1–5 and still had to keep its id |

⭐ **Then:** convert ALL files that use it together · **MAP the initialiser, never drop it** · build the **TEST** project · run its class · run the whole project · attribute any red against the base · commit with the gate in the message.

⛔⛔ **NEVER text-rename a C# symbol** (CLAUDE.md ②). ⭐ Use Roslyn to find the true scope — `roslyn_find_references` settled `A`/`B`/`C` as 5/5/4 refs in ONE file where grep claimed 43 files.

### ⭐ The production components that work

| for | use | why |
|---|---|---|
| a position / any unmanaged type | **`SimTransform`** (`Position` → `WorldPoint`) | ⛔ NOT in a save/load test (§4b) |
| a second distinct type | **`SimVelocity`** (`Linear` → `Vector3`) | |
| a third / a tag | **`EpisodeTag`** | presence only |
| a **managed** component | **`DeviceParams`** (`Json`, one init-only string) | ⭐ chosen on its POLICY: `[DataPolicy(NoScenario)]` ⇒ it IS recorded and replayed. ⛔ `SimLink` is `Transient|NodeLocal` (never recorded) and `PendingStrikeGroups` is `NoReplay` — both wrong for recording tests |
| a **time singleton** | **`GlobalTime`** | |
| **health** | **`Fdp.Toolkit.Combat.Components.Health`** (`Current`, `Max`) | |

## 4. 📐 Where it stands

| | |
|---|---|
| **converted and green** | **37 fixtures**, 25 commits |
| **ids returned to production** | **32** — `87, 98, 99, 101, 103, 107, 143, 145, 175, 176, 190, 191, 195, 207, 214, 215, 217, 218, 219, 225, 226, 237, 238, 244, 280, 310, 320, 321, 322, 390, 400, 477` *(against ~38 that were free)* |
| **declarations left** | **251** in 118 files |
| **projects at ZERO** | `Hrot.SimHost.Tests`, `Hrot.ClusterRunner.Tests` |
| **the rail** | ⭐ `scripts/test-component-ids-check.py` — **red-proved**, ratchets against a per-file baseline; re-baseline after each conversion |
| **the magic number** | ⭐ gone: `mask.SetBit(297)` → `ComponentTypeRegistry.GetId(typeof(HarnessVelocity))` (R-16000) |

📐 **The population** *(corrected measurement, §4i)*: **173 mechanical · 31 identity-dependent · 39 save/load · 1 registry.**
⚠ **I estimated this number wrong three times** (248 → 199 → 79 → 173). ⭐ The lesson: **a classifier is code, and untested classifier code errs in the direction that flatters the plan.** ⇒ red-proof the heuristic, not just the rail.

## 5. ⭐ THE QUEUE

| | what | note |
|---|---|---|
| ① | ⭐⭐ **`RecorderDeltaLogicTests` `Position`/`Velocity` (220, 221)** — **a batch of its own** | ⛔ the real hub: aliased by **FIVE** classes (`EntityCensusTests`, `QueryCandidateIndexTests`, `StagingWorldsTests`, `AccessTraceOffTests`, `PoolTickContextTests`), **two of them allocation rails**. §4k: convert all six together, run them COMBINED, and prove the result against the base |
| ② | the rest of `Fdp.Core.Tests` (~99 mechanical) | the six checks; most are small and class-scoped |
| ③ | `Fdp.ModuleHost.Tests` (~28 left) · `Hrot.Diagnostics.Breakpoints.Tests` (20) | ⚠ the breakpoint fixtures watch a FIELD PATH by name; production `Health.Current` matches `TestHealth.Current`, but `int`→`float` churns every assertion |
| ④ | `Fdp.Toolkits.Tests` (46) · `Hrot.Blueprints.Tests` (14) | ⚠ **only 7 of 49 pass vetting** — 40 are blocked by a watched string path. The thinnest seam in the repo |
| ⑤ | **`CE-16025`** — `ValueCopyTests+Frame` and `EntityCommandBufferTests+Block16384` BOTH claim id **501** | ⭐ pre-existing, found by this work. ⛔ Both are declared EXCEPTIONS, so neither can take a production component ⇒ **one simply moves to a free id** |

## 6. ⚠ THE EXCEPTIONS — **named, with the reason each is irreducible**

⭐ A fixture stays **only** when *"an arbitrary component"* IS the thing under test, and production has no arbitrary component.

| fixture(s) | why |
|---|---|
| `ComponentIdAttributeTests` (5, incl. a deliberate `IdJ_300_Collision`) · `ComponentTypeRegistry*Tests` (6) · `DataPolicyTests` (3) | they test the ID / POLICY MACHINERY |
| `PlaybackRegistersRecordedTypesTests.NeverTouchedBeforeThisTest` (511) | the point is a type **nothing has registered before** |
| `Comp350` · `HighIdSingletonA`/`B` (470, 480) | §4j — the id's NUMERIC VALUE is asserted (hot/cold mask; the 512-bit slot growth) |
| `TransientPos` · `TwoWorldsTests` Tw* (5) | §4j — the ATTRIBUTE (`DataPolicy`, sim-only / ui-only) is the subject |
| `Block4096`/`Block16384` · `Tiny6` · `SmallStore`/`LargeStore` · `Small`/`MediumComponent` · the perf tests | §4j — the SIZE is the subject |
| `ValueCopyTests.Frame` | tests `IValueCopy` / `SnapshotViaClone` |
| `MmcBag` | a mutable class whose test detects **in-place mutation**; an immutable record erases the subject |
| `EntityAwareRendererTests.SampleComponent` | §4h — production's own renderer claims the type |
| `TheReviewTimelineTracksTests` · `TheFileReviewTests` | watch `"ReplicaProbe.X"` **as a string** ⇒ conversion makes it a nested path |
| `EqSquad` · `GameConfig` · `GlobalSettings` | ⚠ **a structural limit**: production managed components are single-purpose records, so a test wanting *"a managed thing with two arbitrary fields"* has nothing to borrow |

## 7. ⭐ Continuing from ANOTHER LANE

| | |
|---|---|
| ⭐ **ids** | ⛔ `CE-16024` / `CE-16025` are **ship's** (`CE-16000`–`16999`). A new lane files its OWN rows from its own block and links back here — ⛔ never renumber these |
| ⭐ **the branch** | all of it is on **`ship`**. Merge `ship` first (`git merge origin/ship`), then work on your lane's branch |
| ⭐ **the rail travels with you** | `scripts/test-component-ids-check.py` + `docs/blueprints/batches/.test-component-ids-baseline.json`. ⭐ After each conversion: `python3 scripts/test-component-ids-check.py --baseline` and commit the baseline WITH the code |
| ⚠ **the hourly lane check** | ship runs one (`trig_016czDqP21uS54fEJBYwN1SJ`). ⛔ **R-4292: never delete it.** A new lane makes its own per `PROTOCOL_Autonomous_Lanes.md` §1a |
| ⭐ **the gates to report** | the touched class · the WHOLE project with reds attributed against the base · `tracker-counts.py --check` · `rulings-check.py` · `test-component-ids-check.py` |

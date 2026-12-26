<!--STATUS
state: LIVE
updated: 2026-12-24 (queue ① and CE-16025 done; the id-space payoff CORRECTED — design §6a)
current-answer: §3 (the method — read this before touching anything) and §5 (the queue)
related-designs:
  - DESIGN_Tests_Use_Production_Components.md — the design: the rule, the exceptions, and the ELEVEN measured hazards
  - batches/STATUS_Ship_CE16024.md — the earlier per-project status (superseded by §4 here for counts)
-->

# RESUME — `CE-16024` · tests use PRODUCTION components

⭐ **Pick this up from ANY lane and ANY branch.** Nothing here is ship-specific except the ids already allocated.

## 0. 🔴 THE DISEASE, CAUGHT IN THE ACT *(`2026-12-24`)*

⭐⭐⭐ **This programme's premise stopped being theoretical.** `Fdp.Toolkits.Tests`' `ChangeCheckPos` declared
`[ComponentId(498)]` — the id production gives **`RadarSignature`**. It threw, with the exact message §1 predicts:

```
InvalidOperationException: Component ID collision: ChangeCheckPos and RadarSignature both declare [ComponentId(498)]
  ComponentTypeRegistry.GetOrRegisterManaged -> ParallelReadCheck.DeclareUnmanaged -> BrainReads.Declare
```

⚠ **And it is INVISIBLE in the suite's usual order** — two clean full runs (6662 tests) never showed it. It surfaced
only when a memory-pressured run perturbed the order. ⇒ 🔒 **that is the "sits for months, detonates as a flaky red
in an unrelated suite" failure, observed.** ⭐ Fixed by converting the fixture (`SimTransform` / `GhostStateTracker`).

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
| §4l | a test selects census / trace rows **by TYPE NAME** with `EndsWith("+" + n)` — `+` is the NESTED-type separator, a production component is top-level ⇒ every count reads **0** | 🔴 **only with the rail's SWITCH ON** (`HROT_ENTITY_CENSUS=1`) — it is a `SkippableFact`, so a green default run proves nothing |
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
| 5a | ⭐⭐ a test that **selects a component by TYPE NAME at runtime** (census, access trace, schema dump, diff view) is run **WITH ITS SWITCH ON** before and after | §4l — a green default run is not evidence |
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

### ⭐⭐ THE BORROWABLE **MANAGED** RECORDS — enumerated `2026-12-24` over everything `Fdp.Core.Tests` can see

⛔ The old *"production managed components are single-purpose records"* line was wrong. 📐 Measured over `Fdp.Core` ·
`Fdp.ModuleHost` · `Fdp.Toolkits`:

| record | shape | policy | recorded? |
|---|---|---|---|
| ⭐ **`SopStartRecord`** / `BehaviorStartRecord` *(`Fdp.Toolkit.Behavior.Components`)* | `string BehaviorName, string JsonParams, uint InstanceId` | `NoPreview\|NoScenario` | ✅ |
| ⭐ **`SensorConfigPayload`** *(`Fdp.Toolkit.Perception.Components`)* | `string Kind, string Json` | `NoPreview\|NoScenario` | ✅ |
| **`PendingUnitCommand`** | `string, string, string, SimInstant` | `Default` | ✅ |
| **`RuleEdit`** | `string Json, int Seq, int Origin, int Done` | `NoScenario` | ✅ |
| **`MacroInstance`** | `string, Guid?, int?, string` | `Default` | ✅ |
| ⭐ **`DeviceParams`** *(`Fdp.Toolkit.Behavior.Devices`)* | `string Json` | `NoScenario` | ✅ |

⭐⭐ **And the reason a production record can stand in at all:** managed components are recorded by **`FdpAutoSerializer`**
*(expression trees over public members, `FdpAutoSerializer.cs:32`)* — ⛔ **NOT by MessagePack.** The
`[MessagePackObject]`/`[Key]` on the old fixtures was decoration, so an `init`-only record substitutes cleanly.
⚠ **Removing such a fixture leaves its `[MessagePackObject]` ORPHANED onto the next declaration** — the compiler catches
it, but it has now happened twice.

⛔ **What is still NOT borrowable:** a managed thing that is **MUTATED IN PLACE** *(production records are `init`-only)*,
and one needing a **collection AND a number** *(`string[] Items` + `int Gold`)*.

## 4. 📐 Where it stands

| | |
|---|---|
| **converted and green** | **141 fixtures**, 54 commits |
| **ids returned to production** | **34** — the 32 before, plus `220, 221`. ⛔⛔ **But see the correction below: returning one usually frees NOTHING** |
| 🔴 **the id space** | **FULL.** Measured `2026-12-24` (multi-declarator-aware scan): **484** production constants, **ONE** free id in `0..511` — `280`, and `CE-16025` has spent it. ⚠ The header's *"~38 free, ~5/week ⇒ ~8 weeks"* is VOID |
| 🔴 **what a fixture usually is** | **squatting on a LIVE production id** — **188 sites across 135 ids** — dormant only because that assembly never loads the one declaring the production type. 📌 `220`/`221` were `AnimationChannel`/`LookAtChannel`. ⇒ the payoff is **removing a latent collision**, not headroom (design §6a) |
| **declarations left** | **147** in 69 files |
| **projects at ZERO** | `Hrot.SimHost.Tests`, `Hrot.ClusterRunner.Tests`, `Hrot.SimHost.Integration.Tests` *(already — its only grep hit is a COMMENT)*, ⭐ **`Fdp.ModuleHost.Tests`** *(25 fixtures, 270/270)*, ⭐ **`Fdp.Network.Cyclone.Tests`** *(112/112)* |
| **the rail** | ⭐ `scripts/test-component-ids-check.py` — **red-proved**, ratchets against a per-file baseline; re-baseline after each conversion |
| **the magic number** | ⭐ gone: `mask.SetBit(297)` → `ComponentTypeRegistry.GetId(typeof(HarnessVelocity))` (R-16000) |

📐 **The population** *(corrected measurement, §4i)*: **173 mechanical · 31 identity-dependent · 39 save/load · 1 registry.**
⚠ **I estimated this number wrong three times** (248 → 199 → 79 → 173). ⭐ The lesson: **a classifier is code, and untested classifier code errs in the direction that flatters the plan.** ⇒ red-proof the heuristic, not just the rail.

## 4a. 📐 WHAT THE REMAINDER ACTUALLY IS *(measured `2026-12-24`, not estimated)*

⛔ **"187 declarations left" reads as 187 units of work. It is not.** 📐 Classified by file against the exception
reasons already measured:

| | |
|---|---|
| ⭐ **declared EXCEPTIONS, each with a measured reason** | **78** |
| ⭐ **still to judge** | **110** |

### ⭐ The exception reasons, by weight

| n | why it is irreducible |
|---|---|
| 18 | **PERF / BENCHMARK** — the SIZE or the shape is the subject |
| 8 | the **POLICY attribute** is the subject *(`DataPolicyTests`)* |
| 7 | the **ID machinery** is the subject *(`ComponentIdAttributeTests`)* |
| 6 | the **FIELD LAYOUT** is the subject *(one-field / two-field / swapped — `FlightRecorderSchemaTests`)* |
| 5 | the **`DataPolicy` attribute** (sim-only / ui-only) is the subject *(`TwoWorldsTests`)* |
| 4 | the **id VALUE** is the subject — the 470/480 high-id slots *(`SingletonTests`)* |
| 4 | **MUTATES the process-wide registry's flags** for the type *(`ComponentTypeRegistryPolicyTests`)* |
| 4 + 2 | **scenario / file-ops round-trip** *(§4b)* |
| 3 | the **SIZE** is the subject — 12 / 128 / 256 B = 1 / 2 / 4 parts *(`MultiPartTests`)* |
| 2 each | registry machinery · **in-place mutation via `GetComponentRW`** · the 460/461 mask slots · in-place mutation of a mutable class · `fixed byte[4096]`/`[16384]` · PADDING and mixed layout |
| 1 each | a type-keyed registry claims the production type *(§4h)* · a type **nothing has registered before** · `IValueCopy`/`SnapshotViaClone` · two that watch a probe path **as a STRING** |

### ⭐⭐ The 110 still to judge — **where they actually are**

| n | file | note |
|---|---|---|
| ✅ | ~~⭐⭐ **`TestComponents.cs`**~~ — **5 of 7 DONE `2026-12-24`** (Health/Position/Velocity/Float converted, String deleted); only `IntComponent` and the `NoRecordTestComponent` exception remain | 🔴 **the next real hub, and a batch of its OWN — like queue ①.** Shared wrappers (`IntComponent`, `FloatComponent`, `StringComponent`, `Position`, `Velocity`, `Health`) used across many files; ⚠ its `Health { int Value }` **shadows production's `Health { float Current, Max }`** and is NOT a drop-in |
| 6 | `RecorderDeltaLogicTests` | the `Tiny4` / `ChargeTimer` family — ⚠ check 6: several are SIZE fixtures |
| 5 | `PerEntityRuleTests` | |
| 4 each | `WorldKeyframesTests` · `FdpRecordingHarness` *(the Toolkits hub — 4 fixtures used across many files)* · `FdpAutoSerializerFixedBufferTests` *(⚠ fixed-buffer layout — likely §4j)* · `MockTestTypes` | |
| 3 each | `GizmosSystemTests` · `PredicateCompilerLevelTests` · `DeterministicSimulationTests` · `FlightRecorderTests` · `AccessTraceOffTests` · `SubTickSnapshotRecorderTests` | |

⛔⛔ **Re-run this classification rather than trusting the numbers above** — it is a few seconds and the tree moves:
`python3 scripts/test-component-vet.py <project>` per project, then read the test NAMES for check 6.

## 5. ⭐ THE QUEUE

| | what | note |
|---|---|---|
| ✅ | ~~① **`RecorderDeltaLogicTests` `Position`/`Velocity` (220, 221)**~~ — **DONE `2026-12-24`** (`e2bea06f5b`) | ⚠ it was **SEVEN** consumers, not five — `EntityRepositoryDisposeTests` and `RecorderLivenessOnceTests` use the qualified name, which no alias grep finds. ⭐ Gates: 25/27 combined, the whole project attributed, **both switched-off rails run WITH their switches on**. 🔴 New hazard, now design §4l: `EntityCensusTests` matched rows by `EndsWith("+" + name)` — the NESTED-type separator — so a top-level production component matched nothing and every count read **0**; red-proved (`Expected 3, Actual 0`), and it is a `SkippableFact`, so no default run would have shown it |
| ① | the rest of `Fdp.Core.Tests` | ⭐ a **vetting script** now does checks 1–5 mechanically: `python3 scripts/test-component-vet.py FDP/Engine/Fdp.Core.Tests` — it prints CLEAN vs NEEDS JUDGEMENT per fixture. ⚠ It CANNOT do check 6 (is the id / attribute / size the SUBJECT?) — that still needs the test names read |
| ③ | ✅ ~~`Fdp.ModuleHost.Tests`~~ **DONE** · `Hrot.Diagnostics.Breakpoints.Tests` **20 → 8** *(the `PropertyPath` fear was overstated — see §3)* | ✅ **measured `2026-12-24`: the fear was overstated.** `PropertyPath` is a PLAIN STRING in the test, so it moves with the field (`"Value"` → `"Current"`); and `int`→`float` churned almost nothing, because the assertions were already written `100f`. ⛔ **But the string is the trap**: a missed `PropertyPath` throws `'Value' is not a member of type 'Health'` AT RUN TIME, not at compile time — 5 reds, all caught by the suite. ⭐ Rewrite every `PropertyPath` FROM its `ComponentType`, never by a blanket string replace |
| ④ | `Fdp.Toolkits.Tests` **52 → 47** · `Hrot.Blueprints.Tests` (15) | 🔴 **THE "40 BLOCKED BY A WATCHED STRING PATH" ESTIMATE IS WRONG — re-measured `2026-12-24`.** ⭐ A watched path is a PLAIN STRING in the test and moves with the field, as the breakpoints project just proved (20 → 10). ⛔ What it really is: a string gets NO compiler check, so a missed one throws **at run time** — rewrite each path FROM its `ComponentType`, never by a blanket replace. ⚠ The vetter's `scen` flag here is coarse (it matches `Scenario\|SaveHandler\|JsonSerializer` anywhere in the FILE), so most `scen` rows are NOT save/load round-trips — open them |
| ✅ | ~~⑤ **`CE-16025`**~~ — **DONE `2026-12-24`**: `ValueCopyTests+Frame` 501 → **280**, the uniqueness rail is green | ⛔ it spent the last free id. ⭐ Measured why no borrow was possible: `Frame` needs a MANAGED component implementing `IValueCopy<T>`; production's only one is `Hrot.Traffic.TrafficFrame`, unreachable from `Fdp.Core.Tests` |

## 6. ⚠ THE EXCEPTIONS — **named, with the reason each is irreducible**

⭐ A fixture stays **only** when *"an arbitrary component"* IS the thing under test, and production has no arbitrary component.

| fixture(s) | why |
|---|---|
| `ComponentIdAttributeTests` (5, incl. a deliberate `IdJ_300_Collision`) · `ComponentTypeRegistry*Tests` (6) · `DataPolicyTests` (3) | they test the ID / POLICY MACHINERY |
| `PlaybackRegistersRecordedTypesTests.NeverTouchedBeforeThisTest` (511) | the point is a type **nothing has registered before** |
| `Comp350` · `HighIdSingletonA`/`B` (470, 480) | §4j — the id's NUMERIC VALUE is asserted (hot/cold mask; the 512-bit slot growth) |
| `TwoWorldsTests` Tw* (5) | §4j — the ATTRIBUTE (`DataPolicy`, sim-only / ui-only) is the subject |
| ⛔ ~~`TransientPos`~~ | 🔴 **NOT an exception — converted `2026-12-24`.** ⭐⭐ **§4j refined: "the ATTRIBUTE is the subject" is irreducible ONLY IF NO PRODUCTION COMPONENT CARRIES THAT ATTRIBUTE.** Production declares **`GhostStateTracker`** `[DataPolicy(Transient)]` (`Fdp.Toolkit.Replication.Components`, one `uint`), so a test needing *"a component that IS transient"* borrows it. Same for `DoubleBufferProviderTests.TransComp` |
| `Block4096`/`Block16384` · `Tiny6` · `SmallStore`/`LargeStore` · `Small`/`MediumComponent` · the perf tests | §4j — the SIZE is the subject |
| `ValueCopyTests.Frame` | tests `IValueCopy` / `SnapshotViaClone` |
| `MmcBag` | a mutable class whose test detects **in-place mutation**; an immutable record erases the subject |
| `EntityAwareRendererTests.SampleComponent` | §4h — production's own renderer claims the type |
| `TheReviewTimelineTracksTests` · `TheFileReviewTests` | watch `"ReplicaProbe.X"` **as a string** ⇒ conversion makes it a nested path |
| ⛔ ~~`EqSquad` · `GameConfig` · `GlobalSettings`~~ | 🔴 **WRONG, and REMOVED `2026-12-24`.** `EqSquad` is converted (→ `SopStartRecord`). See the borrowable-shape table in §3 — ⭐ the real limit is the **SHAPE**, not the field count |
| `ManagedComponentPlaybackTests.PlayerInfo` · `LifeCycleSchemaTests.CompA` | ⭐ the test takes `GetComponentRW` and **mutates the managed object IN PLACE** (`Name =`, `Score =`); production records are `init`-only ⇒ conversion erases the path under test. Same shape as `MmcBag` |
| `ManagedComponentPlaybackTests.InventoryData` | needs a **`string[]` AND a number** — no production managed record has that shape (§3's table) |
| ⭐⭐ **A FIXTURE THAT SHADOWS A PRODUCTION NAME** *(a trap, not only an exception — `2026-12-24`)* | 📌 `ScenarioJsonConvertersTests` declares its OWN **`SimTransform`** (`Vector3 Position`, `Quaternion Rotation`) on id 230. ⭐ It STAYS: the file tests the JSON converters for `System.Numerics` field types, and 📐 **no production component anywhere in `Fdp.Core` or `Fdp.Toolkits` has a `Quaternion` field** — the FIELD TYPES are the subject. ⛔⛔ **The hazard is the NAME:** a repo-wide regex on `\bSimTransform\b` — exactly what these conversions use — would silently rewrite that file into nonsense. ⇒ 🔒 **scope every edit to a file list the COMPILER produced, never to a repo-wide name match** |
| ⭐⭐⭐ **THE FIXTURE IS THE TEST SUITE'S *VOCABULARY*** *(new reason, `2026-12-24` — and the most expensive one to learn)* | 📌 **`FdpRecordingHarness`** (`HarnessPosition` / `HarnessVelocity` / `HarnessTransform` / `HarnessEntityInfo`, ids 296-299) feeds the whole **ReplayBrowser search / export / evaluator** suite — **16 files across 2 projects**. ⛔ Its field names ARE the suite's subject: `PropertyPath = "X"`, `PositionXPath = "East"`, exported JSON keyed by component name, and **test NAMES that encode the path** (`SR_T04a_ValidPath_X_ReturnsCorrectStringValue`, `SR_T04c_NestedPath_…`). ⚠ A conversion also changes the **FIELD SET** an export test enumerates — the leanest production `Vector3` carrier (`AirArena`) brings ~8 extra fields into the changelog. ⇒ ⭐ **ATTEMPTED AND REVERTED**: the build reached 0 errors and 27 path strings were rewritten, but `PropertyEvaluatorTests` and the export changelog stayed red **because the test NAMES and goldens would have to change too** — at which point the tests no longer say what they test. ⇒ 🔒 **when a fixture's FIELD NAMES appear in test names, path strings and goldens, it is the vocabulary, and converting it rewrites the suite rather than the fixture** |
| ⭐⭐ **THE TEST *ASSERTS* THE POLICY, not merely needs it** *(a nuance on §4j, `2026-12-24`)* | 📌 `WorldKeyframesTests` ends with `Assert.False(ComponentTypeRegistry.IsRecordable(…))` / `Assert.True(…)` on its OWN fixtures. ⭐ §4j was refined earlier to *"irreducible only if no production component carries that attribute"* — ⛔ **that is not enough here.** Production HAS components with each policy, but borrowing one would **couple the test to production's policy CHOICES**: it would go red if someone later made that component recordable, for a reason nothing to do with keyframes. ⇒ ⭐ **needing a policy is convertible; ASSERTING a policy is not** |
| ⭐⭐ **ARBITRARY FIELD NAMES are the subject** | 📌 `PredicateCompilerLevelTests.LvlPos { East, North }` with `PositionXPath = "East"` — the test is literally `Spatial_Level_ReadsACustomPositionComponent_ThroughThePropertyPaths`. A production component with standard names defeats it |
| ⭐⭐ **DISCOVERY-ONLY fixtures — marked but NEVER REGISTERED** *(new reason, `2026-12-24`)* | 📌 `ComponentTypeProviderTests.MarkedTestComponent` · `WritableComponentTypeProviderTests` `WritableMarkedTestComponent` / `ReadOnlyMarkedTestComponent`. They exist to prove the discovery predicate IS `[ComponentId]` presence on a type that is **not** production (the file says so, and it checks a real engine component separately) ⇒ the marked NON-production type IS the subject. ⛔⛔ **But their ids are the worst in the repo and the id VALUE is irrelevant to them**: `0` — which is production's `GlobalComponentIds.SimTransform` — and `1001` / `1002`, **outside the 512-bit space entirely** (`CE-16026`). ⇒ ⭐ this sub-class needs an **ID POLICY**, not a conversion: any id works, and every id currently chosen is wrong |
| ⭐⭐ **REACHABILITY — a project that cannot SEE a usable production component** *(new reason, `2026-12-24`)* | 📌 `Fdp.Presentation.Tests` references only `Fdp.Core` / `Fdp.ModuleHost` / `Fdp.Presentation` — **NOT `Fdp.Toolkits`** — and the one managed production component in that closure is `SimLink`, `[DataPolicy(Transient\|NodeLocal)]`, holding a `SimJobQueue` and an `EntityRepository`. ⇒ `RepoReflectorTests.TestComponent` and `ComponentReflectorTests.TestManagedComponent` keep their fixtures. ⭐⭐ **CHECK THE `.csproj` BEFORE PICKING A TARGET** — the borrowable set is per PROJECT, not per repo |
| `ParamUsageTests` `NodeComp` · `LinkComp` | `NodeComp : BindableNode`, and **no production component derives from `BindableNode`**; the test also binds by the field-name STRING `"Min"` |
| `MultiPartTests` `Small`/`Medium`/`LargeComponent` | §4j — the SIZE is the subject (12 / 128 / 256 bytes = 1 / 2 / 4 parts) |
| ⭐⭐ `TestComponents.NoRecordTestComponent` — **and every test like it** | 🔴 **A NEW, GENERAL EXCEPTION REASON (`2026-12-24`): a test that passes a `policyOverride` to `RegisterComponent<T>` must OWN the type.** 📐 `EntityRepository.cs:863-905` resolves the override and calls `ComponentTypeRegistry.SetSnapshotable / SetRecordable / SetSaveable / SetNeedsClone` — **static, keyed by type id**, so the flags outlive the repository and apply to every later test in the process. ⇒ overriding a PRODUCTION component's policy poisons it for the rest of the run (📄 `CE-16027`, a live instance) |

## 7. ⭐ Continuing from ANOTHER LANE

| | |
|---|---|
| ⛔⛔ **RUN THE VETTER PER PROJECT, FIRST** | 📌 `2026-12-24`: I converted `ScenarioSaveLoadTests` without it and re-hit the design's **own declared §4b exception** — one red, one revert. ⭐ `python3 scripts/test-component-vet.py <project>` flags it (`scen`) in seconds |
| ⭐ **ids** | ⛔ `CE-16024` / `CE-16025` are **ship's** (`CE-16000`–`16999`). A new lane files its OWN rows from its own block and links back here — ⛔ never renumber these |
| ⭐ **the branch** | all of it is on **`ship`**. Merge `ship` first (`git merge origin/ship`), then work on your lane's branch |
| ⭐ **the rail travels with you** | `scripts/test-component-ids-check.py` + `docs/blueprints/batches/.test-component-ids-baseline.json`. ⭐ After each conversion: `python3 scripts/test-component-ids-check.py --baseline` and commit the baseline WITH the code |
| ⚠ **the hourly lane check** | ship runs one (`trig_016czDqP21uS54fEJBYwN1SJ`). ⛔ **R-4292: never delete it.** A new lane makes its own per `PROTOCOL_Autonomous_Lanes.md` §1a |
| ⭐ **the gates to report** | the touched class · the WHOLE project with reds attributed against the base · `tracker-counts.py --check` · `rulings-check.py` · `test-component-ids-check.py` |

### ⛔ Two more EXCEPTIONS, measured `2026-12-25` — **the POLICY is the subject and production has no match**

| fixture | id | why it cannot convert |
|---|---|---|
| `BinaryMergerTests.MergerNodeLocalProbe` | `457` = `TrainingSeats` ⚠ live | ⭐ its own doc: *"a recorded, per-node type that must NEVER merge (`DataPolicy.NodeLocal`) — the rail's own, so the skip is proved on a RECORDED component."* ⛔ **Measured: NO production component carries `[DataPolicy(NodeLocal)]`** ⇒ §4j applies with no escape |
| `ComponentCloningTests.SimpleCloneableClass` | `174` = `CourseDefinition` ⚠ live | ⭐ `[DataPolicy(SnapshotViaClone)]` is the subject. ⛔ The only production component carrying it is `EditablePolyline` in **`Hrot.Core`**, and `Fdp.Core.Tests` does not reference `Hrot.Core` (measured: 0) ⇒ unreachable from this project |

⚠ **Both still SQUAT on a live id** — they are exceptions to the conversion, not to the risk. ⭐ They are the
population `CE-16028` ① has to answer for.

### ⛔ Two further EXCEPTIONS, `2026-12-25` — one of them a FAILED conversion, kept as evidence

| fixture | id | why it stays |
|---|---|---|
| `MutableClassRecordingTests.CombatHistory` | `173` = `ActiveSensorTracks` ⚠ live | ⭐ **the MUTABILITY is the subject** — the class mutates in place (`RecordDamage` does `TotalDamage += …; Events.Add(…)`), and the suite exists to pin how a mutable managed class records. ⛔ Production managed components are `record`/`init`-only **by standing rule** (CLAUDE.md "NEW COMPONENTS"), so no production component can play this part — and one that could would itself be a defect |
| `NonFiniteNumbersTests.Sense` | `497` = `RadarEmission` ⚠ live | ⛔ **TRIED TWICE, FAILED TWICE, REVERTED.** ① `SquadMemberSense` — the component this test's own comment names as the real case — is `[DataPolicy(NoScenario)]`, excluded from the scenario file **by design**, so the literals can never appear. ⇒ ⭐ **a substitution must match the POLICY, not just the field types.** ② `PositionGeodetic` + `WeaponState`, both scenario-SAVED: `"-Infinity"` still did not reach the JSON, and **the cause is NOT pinned** (first thing to check: `PositionGeodetic` exposes its doubles as PROPERTIES, not fields) |

⭐⭐⭐ **`497`'s MECHANISM IS NOW PINNED — and it is a PRODUCTION defect, filed as `CE-16029`.** The scenario
serializer picks components with `GetSaveableMask()` (`!NoScenario`) but EXTRACTS them through
`FdpAutoSerializer`, whose `_entries` is built by walking `GetSnapshotableTypeIds()`
(`clone || !NoPreview`). ⇒ a `[DataPolicy(NoPreview)]` component passes the mask, finds no entry, and is
**SILENTLY skipped** (`ScenarioSerializer.cs:267`, `if (fieldObj == null) continue;`). `PositionGeodetic` is
exactly that, which is why `"-Infinity"` never reached the JSON.
⇒ ⭐⭐⭐ **AND THAT UNBLOCKED IT — `497` IS NOW CONVERTED, not an exception.** Knowing the rule *(the component
must be snapshotable **and** saveable, i.e. `DataPolicy.Default`)* turned the search into one query: exactly
**two** production components are `Default` and carry a `double` field — `ConvoyProgress` and `VehicleLights`.
⭐ `ConvoyProgress { double ArcS }` takes the `-Infinity`; `WeaponState`'s two floats take the `NaN` and the
ordinary `1.5`. ✅ Green first try. 📌 **Two blind attempts failed; the measured one succeeded immediately** —
that is the whole argument for pinning a mechanism instead of retrying.
⚠⚠ **It does NOT explain §4b** (`ScenarioSaveLoadTests`): `SimTransform` / `SimVelocity` are both
`DataPolicy.Default`, so they are snapshotable and saveable. ⛔ **§4b remains unpinned — do not let `CE-16029`
close it.**

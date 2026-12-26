<!--STATUS
state: LIVE
updated: 2026-12-24
build-state: READY-TO-BUILD
current-answer: §2 the rule, §4 the conversion, §6a the id-space correction
stale-below: §1's "38 free" and §6's "headroom grows" rows — both SUPERSEDED by §6a
known-rot: none
related-designs:
  - batches/NOTE_Backend_To_All_Lanes_Component_Id_Space.md — the id space, the measurements, and ship's RETRACTED [TestComponentId] proposal
  - Architect_Question_92_Per_World_Component_Registry.md — per-world registration (LIVE, PARKED). ⚠ It does NOT address id EXHAUSTION; this design does not need it
  - Blueprint_Issues_Tracker.md — CE-3180 (the per-assembly rail lean this SUPERSEDES), CE-16021, CE-3509
-->
# DESIGN — **tests use PRODUCTION components; a test assembly declares no `[ComponentId]`**

> 🔒 **User, `2026-12-24`:** *"radical idea: do we even need a test-only components? cant we use the production ones so the problems goes away completely?"*

## 1. The problem, measured

| | |
|---|---|
| `ComponentTypeRegistry` is **process-wide static** (`ComponentType.cs:101-103`) and throws when a SECOND type claims an id | a test assembly always loads production assemblies ⇒ one namespace, not two |
| test assemblies declare **294 `[ComponentId(n)]`**, **165 of 199 distinct ids duplicate a production id** | — |
| ⛔ ~~production holds **474 of 512**; **38 free**~~ — 🔴 **SUPERSEDED by §6a: 484 constants, ONE free id, now spent** | all 474 allocated in ONE file, `GlobalComponentIds.cs` (the per-toolkit `*ComponentIds` classes only ALIAS them) |
| it fires only when BOTH types RESOLVE, and test ORDER decides which is second | ⇒ **an intermittent red that does not reproduce in isolation** — `RegistryAuditTests.cs:9-16`: id 200 was *"the suite's long-running intermittent failure"*, ~6 red runs in one session; `TestComponentIdUniquenessTests` exists because three more suites "looked flaky" at 205/240/200 |
| and a fixture id **ROTS** | `AuditCompA` moved 200 → 290 → 506 as production claimed each one |

## 1a. INVENTORY *(the enumeration this design rests on)*

⭐ **The queries actually run** — ⚠ `check_index_coverage` is NOT available through the CLI, so coverage could not be checked:

```bash
scripts/cbm.sh search_graph '{"name_pattern":".*ComponentId.*","label":"Class"}'
scripts/cbm.sh search_code  '{"pattern":"ComponentId","limit":500}'
grep -rn -E '^\s*\[ComponentId\([0-9]+\)' --include=*.cs   # production AND tests, counted separately
roslyn_find_references  Position | Velocity | IntComponent | Health   (Fdp.Core.Tests)
```

| what | total | how it was counted |
|---|---|---|
| ⭐ **production component-id constants** | **474** | `GlobalComponentIds` — the ONE file the user's rule requires |
| ⛔ **free ids left** | **~38** | 512 − 474; burn ≈ 5/week ⇒ **~8 weeks** |
| ⛔ **fixture declarations in test projects** | **199** at the start, **167** now | the `grep` above, test projects only |
| ⛔ **fixtures colliding with a production id** | **165 of 199 distinct** | the collision the registry throws on |
| ⭐ **per-toolkit `*ComponentIds` classes** | **alias only** (`public const int Foo = GlobalComponentIds.Foo;`) | ⇒ the one-file rule DOES hold; an earlier claim that it did not was wrong |
| ⭐ **Roslyn: `Position` / `Velocity` / `Health`** | **not one type each** — ~20 class-scoped declarations | grep had conflated distinct nested types |

⇒ ⭐ **The design changes NO production type and adds none** — it only stops tests minting ids. ⛔ So there is no new class to draw; the sequence below is the procedure, which is where the risk actually lives.

### The substitution map — **what a converter may borrow, and with which fields**

```mermaid
classDiagram
    class ComponentTypeRegistry {
        <<process-wide static>>
        +GetId(Type) int
        +Register(Type, int)
        ⛔ throws "Component ID collision"
    }
    class SimTransform {
        <<unmanaged>>
        +WorldPoint Position
    }
    class SimVelocity {
        <<unmanaged>>
        +Vector3 Linear
    }
    class EpisodeTag {
        <<unmanaged, presence only>>
    }
    class GlobalTime {
        <<unmanaged singleton>>
        +double TotalTime
        +float DeltaTime
        +long FrameNumber
    }
    class Health {
        <<unmanaged>>
        +float Current
        +float Max
    }
    class DeviceParams {
        <<managed record>>
        +string Json
        DataPolicy NoScenario : recorded AND replayed
    }
    class SimLink {
        <<managed, UNUSABLE>>
        DataPolicy Transient|NodeLocal : never recorded
    }
    class PendingStrikeGroups {
        <<managed, UNUSABLE>>
        DataPolicy NoReplay
    }
    ComponentTypeRegistry <|.. SimTransform : one id each
    ComponentTypeRegistry <|.. SimVelocity
    ComponentTypeRegistry <|.. EpisodeTag
    ComponentTypeRegistry <|.. GlobalTime
    ComponentTypeRegistry <|.. Health
    ComponentTypeRegistry <|.. DeviceParams
    ComponentTypeRegistry <|.. SimLink
    ComponentTypeRegistry <|.. PendingStrikeGroups
```

*What the picture shows that the prose hid: the managed choice is decided by **DataPolicy, not by fields** — `SimLink` and `PendingStrikeGroups` have the right shape and are still unusable, because a recording test asserts exactly what their policy forbids. And every box already exists: this design draws **no new class**, which is the point.*

### The conversion procedure

```mermaid
sequenceDiagram
    autonumber
    participant Dev as the lane
    participant Vet as the six checks
    participant Cmp as the compiler
    participant T as the test suite
    Dev->>Vet: grep -rlw AND using-alias search
    Vet-->>Dev: every file that uses the fixture
    Dev->>Vet: bare repo? registry? save/load? string literal? id/attr/size the subject?
    Vet-->>Dev: CONVERT, or KEEP with a reason
    Dev->>Dev: map the initialiser (never drop it)
    Dev->>Cmp: build the TEST project
    Cmp-->>Dev: paths, orphaned attributes, shared uses
    Dev->>T: the touched class
    T-->>Dev: values, policies, registry claims
    Dev->>T: the WHOLE project
    T-->>Dev: allocation rails, cross-class effects
    Dev->>T: git stash, rebuild, rerun
    T-->>Dev: is the red MINE or the base's?
    Dev->>Dev: re-baseline the rail, commit with the gate
```

*What the picture shows that the prose hid: the compiler is only ONE of four gates, and the last one — attribution against the base — is the only thing that distinguishes a red I caused from one I inherited.*

## 2. ⭐⭐⭐ The rule

> **A test assembly declares NO `[ComponentId]`. Tests use PRODUCTION component types.**
> The only exceptions are the few tests OF the id machinery itself, on a declared list, with their ids allocated in `GlobalComponentIds.cs` like every other id.

```mermaid
flowchart TD
    A["a test needs a component on an entity"] --> B{"does it test the ID MACHINERY itself?"}
    B -- no --> C["use a PRODUCTION type<br/>SimTransform · Health · an existing tag"]
    B -- yes --> D["the exception list<br/>ids allocated in GlobalComponentIds.cs"]
    C --> E["⭐ no fixture id exists"]
    D --> E
    E --> F["no collision · no rot · tests consume 0 of the 512"]
```
*What the picture shows that prose hid: there is no third branch. Every component a test uses is either production's or an explicitly listed exception — so "which space does this id belong to" stops being a question anyone can get wrong.*

## 3. Why this and not the alternatives

| option | verdict |
|---|---|
| ⛔ **ship's `[TestComponentId]` + dynamic slots** | **RETRACTED** — collides on its first allocation (`MovingTestTag` holds 511 in a SHIPPING assembly), "collision-free" and "full range" are mutually exclusive, exhaustion is silent (`BitMask512` range-checks only under `FDP_PARANOID_MODE`), and `Q92`'s Rejected list already contained it verbatim |
| ⚠ **A+B (an eager per-assembly rail + protect fixtures from production)** — `CE-3180`'s lean | works, but ⛔ **expires**: it needs free ids to renumber INTO, and at ~5/week the 38 are gone in ~8 weeks, after which the rail is UNSATISFIABLE |
| ⭐⭐⭐ **this** | ⭐ **dissolves the class**: no fixture ids ⇒ nothing to collide, nothing to rot, nothing to renumber, and tests consume NONE of the 512. The rail is ONE grep |

⭐ **It also needs nothing from `Q92`** and takes nothing off its table.

## 4. The conversion — measured scope

| | count | how |
|---|---|---|
| trivial fixtures (`{ float X }`, `{ int Value }`, empty tags) | **~248** | mechanical: pick the production type that fits |
| carrying `DataPolicy` / `StructLayout` (shape- or policy-specific) | **46** | per-case judgement; many still fit a production type of the right shape |
| sites referencing a `ComponentType<T>.ID` value | **29** | read individually |
| the irreducible exception | `ComponentIdAttributeTests` and kin — they need two types sharing an id ON PURPOSE | the declared list |

⭐ Order: **one test project at a time**, its own suite green before the next.

## 4a. ⭐⭐⭐ WHICH production type — the criterion is the TEST, not the type

⛔ **The obvious idea fails: there is no "inert" production component to standardise on.** 📐 Measured: `EntityInfo` has **311** production readers, `DebugState` 13, `ScenarioIgnoreTag` 2 — and a component with none barely exists, because a production component is BY DEFINITION one production code uses.

⭐⭐ **So judge the TEST, not the type:**

| the test | risk | what to use |
|---|---|---|
| ⭐ builds a **bare `new EntityRepository()`** — no systems registered | **none**: nothing can act on the component, whatever it is | ⭐ ANY production type of the right shape. Standardise: a transform for positional data, an existing tag for tags |
| ⚠ composes **systems / a module / a node** | ⛔ real: a production system may read or write the type, so the test can pass for the WRONG reason, or change behaviour | ⭐ per-case: pick a type no registered system touches, or keep a declared exception |

📌 Measured on the first project: `EditLoadClusterOpHandlerTests` is `new EntityRepository()` + `RegisterComponent<T>` + the serializer — **bare**. Its fixture converts mechanically.

⇒ ⭐ **The split is checkable by grep** (`new EntityRepository()` vs composing a kernel/node), so the mechanical majority can be done autonomously and the rest surfaced as a named list.

## 4b. ⛔⛔ MEASURED EXCEPTION — **a SCENARIO ROUND-TRIP test may genuinely need a fixture**

📌 **Found converting `ScenarioSaveLoadTests.RoundTrip_SimHost_EntitiesMatchAfterLoad` (`2026-12-24`), and it FAILED LOUDLY — `Expected: 3, Actual: 0`.**

⚠ **My earlier justification was the WRONG QUESTION.** §4 said *"the serializer does not special-case `[BirthCritical]` / `[PerInstanceValue]`"* — measured, and true. ⛔ But the scenario layer special-cases `SimTransform` **BY NAME**: `ComponentJsonPath.FindKey(entity, "SimTransform")` (`ScenarioVariants.cs:213`, `Macros/MacroValidator.cs:214`), `PresetInPlace.cs:70`, `ScenarioProblems.cs:78`. ⇒ an entity whose only component is `SimTransform` does not round-trip the way a plain saved component does.

⇒ ⛔⛔ **`SimTransform` is NOT a universal test vehicle.** It passed in `EditLoadClusterOpHandlerTests` and `EpisodeInjectionTests` (different load paths) and FAILED here — **unpredictable is the worst property a default can have.**

### ⚠ And the search for areplacement found the real constraint

| candidate | why not |
|---|---|
| `CoverClaim`, `WeaponAmmo` | `[DataPolicy(NoScenario)]` — **not saved to scenarios at all**, so nothing round-trips |
| `SimTransform` | saved, but **special-cased by name** by the scenario layer |

⇒ ⭐⭐ **A scenario round-trip test needs a component that is SAVED but carries NO scenario meaning — and that may not exist in production, because a saved production component exists precisely to carry scenario meaning.**

### ⛔⛔ `2026-12-24` — **THE STATED CAUSE IS NOT THE CAUSE. The exception is BROADER, and better founded**

📌 **Re-measured by converting this same test again, deliberately to `SimVelocity` instead of `SimTransform`**
*(precisely to step around the "special-cased by name" mechanism above)*. ⇒ 🔴 **it failed identically —
`Expected: 3, Actual: 0`.**

| ⭐ what that settles | |
|---|---|
| ⛔ **the recorded mechanism does NOT explain the failure** | `SimVelocity` is named nowhere in `ScenarioVariants` / `MacroValidator` / `PresetInPlace` / `ScenarioProblems`, and it fails the same way ⇒ *"the scenario layer special-cases `SimTransform` by name"* is a TRUE fact that is NOT this failure's cause |
| ⭐⭐ **the EXCEPTION is stronger than its stated reason** | it is not *"`SimTransform` is unlucky"* — ⭐ **no production component tried so far round-trips here**, which is exactly what the ruling below claims |
| ⚠ **the real mechanism is NOT pinned, and this says so rather than inventing one** | the 3 → 0 happens at **LOAD**, not save: the save path THROWS for an entity without `EntityGuid` (`ScenarioSerializer.cs:189-196`), so it is not silently dropping there. ⛔ Whoever next needs this must measure the load path; ⛔ do not quote a cause from this section |
| ⭐ the cost of re-learning it | one conversion, one red, one revert — ⭐ and it would have been ZERO had the vetting script been run on the project first (`scen` flags this file) |

### ⭐ The ruling this adds

> **Scenario round-trip / save-load tests are a DECLARED EXCEPTION CATEGORY**: they may keep a fixture, because the thing they test is "an arbitrary saved component survives", and production has no arbitrary saved component.

⭐ Their ids are allocated in `GlobalComponentIds.cs` like any other (the one-file rule), on the exception list, with the reason in the row. ⛔ They are NOT silently converted.

📐 **State at this point:** `ScenarioSaveLoadTests` **reverted and left as a fixture**; `EditLoadClusterOpHandlerTests`, `ReferencePreviewHandlerTests`, `EpisodeLoadClusterOpHandlerTests`, `EpisodeInjectionTests` converted and green.

## 4c. 📐 THE WHOLE POPULATION, CLASSIFIED *(measured `2026-12-24`)*

| class | files | fixtures | action |
|---|---|---|---|
| ⭐ **bare repo** — builds `new EntityRepository()`, no systems | 94 | **199** | ⭐ **CONVERT** — mechanical; any production type of the right shape is inert there |
| ⚠ **save / load / round-trip** | 25 | **46** | ⛔ **declared EXCEPTION** (§4b) — keep the fixture |
| ⚠ **tests OF the id / registry machinery** (`ComponentIdAttributeTests` 7, `ComponentTypeRegistryPolicyTests` 4, `ComponentTypeRegistryTests` 2, `FlightRecorderSchemaTests` 6, the shared `TestComponents.cs` 7 …) | 15 | **42** | ⛔ mostly **EXCEPTION** — a test that asserts how ids behave needs ids of its own; review one by one |
| ⚠ **a composed world** (systems registered) | 1 | 1 | ⭐ per-case: `TheOffFrameEgressTests` — the component crosses the WIRE, so the choice changes what is replicated |

⇒ ⭐⭐ **~199 of 288 are mechanical**; the rest divide into two honest exception families plus one case to judge. ⛔ **The exceptions are NOT failures of the idea** — they are the places where "an arbitrary component" IS the thing under test, and production has no arbitrary component.

## 4d. ⚠ CORRECTION — **the mechanical fraction is ~28 %, not ~85 %** *(measured `2026-12-24`)*

⛔ §4 estimated the work from the fixture's SHAPE (*"~248 trivial"*), and §4c from how the REPOSITORY is built (*"199 bare-repo"*). ⚠ **Both over-counted**, because neither asked the question that decides a conversion:

> 🔒 **does the test depend on the component's IDENTITY — its NAME, its SIZE, or its round-trip?**

| class | files | fixtures | |
|---|---|---|---|
| ⭐ **MECHANICAL** | 39 | **79** | convert with no further thought |
| ⚠ **IDENTITY-DEPENDENT** | 70 | **162** | the fixture's name appears **in a string** (a watch path `"ReplicaProbe.X"`, a search `PropertyPath`), or the test does `sizeof` / is a **benchmark**. ⭐ Still convertible — ⛔ but the dependent observable must be updated with it, so it is case-by-case, never a sweep |
| ⛔ **SAVE / LOAD** | 25 | **46** | the §4b exception — keep the fixture |

📌 The two that taught it: `TheReviewTimelineTracksTests` watches `"ReplicaProbe.X"` **as a string**, and `TheFileReviewTests` searches `ComponentType = typeof(SearchProbe), PropertyPath = "X"` — converting either changes the path to a NESTED one (`SimTransform.Position.X`), which the path grammar may not take.

⇒ ⭐ **The idea still stands; the sweep does not.** ⛔ There is no 294-file mechanical pass. There is a 79-fixture mechanical pass, then 162 judgements, then 46 exceptions.

## 4e. ⛔⛔ THE CONVERSION'S OWN FAILURE MODE — **a dropped initialiser compiles fine** *(measured `2026-12-24`)*

📌 A generic converter that replaces the fixture with a FIXED constructor expression —

```
new TestPosition { X = 10, Y = 20 }   ->   new SimTransform()        ⛔ the values are GONE
```

— **compiles cleanly** and the test then reads back `0`. 📐 Caught by `EntityRepositoryAsViewTests.GetComponentRO_WorksThroughInterface` (*Expected 10, Actual 0*) and two `SyncConcurrencyTests` rows.

| ⭐ the rule for the sweep | |
|---|---|
| ⭐⭐ **MAP the initialiser, never drop it** | `{ X = a, Y = b }` → `{ Position = new WorldPoint(a, b, 0f) }` |
| ⛔ **the compiler is NOT the safety net here** | the three failure modes so far: a mangled initialiser (compiler caught), an orphaned `[StructLayout]` (compiler caught), and **a dropped value (only the TEST caught it)** |
| ⭐ ⇒ **every converted class runs its own suite before the commit** | a build-only check would have shipped silent zeroes |

## 4f. ⚠ THE UNIT OF CONVERSION IS THE **FIXTURE**, NOT THE FILE *(measured `2026-12-24`)*

📌 `PfPos` is declared in `FramePrefetcherTests` and USED by `BlockDeltaTests` and `PartialRepairTests`. Converting only the declaring file broke the build (`CS0246`) in the other two — twice, because the second file revealed a third.

⭐ **So: find every file that mentions the fixture (`grep -rln <Name>`) and convert them together**, then build once. ⭐ It fails LOUDLY (a missing type), so it costs iterations, not correctness — ⛔ but it means a per-file plan undercounts the work.

## 4g. ⛔⛔ **A NAME-BASED SWEEP IS UNSAFE** — single-letter and common fixture names *(measured `2026-12-24`)*

📌 `ParallelSyncTests` names its fixtures **`A`, `B`, `C`**. A `\bA\b` rename matched **43 files** — character literals (`'A'` in `FixedStringTests`), identifiers, comments, strings — and broke the build with *"Too many characters in character literal"*. ⭐ Reverted whole; nothing was committed.

| ⭐ the rule | |
|---|---|
| ⛔⛔ **never rename a fixture by TEXT** | the repo already says this for production symbols (CLAUDE.md ② *NEVER rename a C# symbol with text search-and-replace*). ⚠ **It applies to fixtures too, and I ignored it** |
| ⭐ **use Roslyn** (`roslyn_preview_rename` → read the diff → `roslyn_apply_rename`), or convert BY HAND where the name is short or common | `A` / `B` / `C` / `Pos` / `Tag` are exactly the names a text sweep cannot touch |
| ⭐ **the tell, before running anything** | `grep -rlw <Name>` returning far more files than the fixture could plausibly be used in. 43 files for a private struct in one test class is the alarm |

## 4h. ⛔⛔ A PROCESS-WIDE **REGISTRY KEYED BY TYPE** IS THE SECOND HAZARD *(measured `2026-12-24`)*

⭐ §4a said the criterion is whether the test composes a world with SYSTEMS. ⚠ **That is necessary and not sufficient.**

📌 `EntityAwareRendererTests` registers a MOCK renderer for its component type in `ImGuiRendererRegistry`, then asserts the registry hands that mock back. Converted to `SimTransform` it failed:

```
Expected: IEntityAwareImGuiRenderer      (the mock)
Actual:   SimTransformRenderer           (PRODUCTION's own, already registered)
```

⭐ **A production component may already be CLAIMED by a production registry** — a renderer, an editor, a serializer, an inspector. ⛔ Then a test that registers its own handler for that type does not get it back.

| ⭐ the amended criterion | |
|---|---|
| ⭐⭐ **convert when the test composes NO world AND registers nothing against the type in a process-wide registry** | the repository is bare *and* no `XxxRegistry.Register(typeof(T), …)` names it |
| ⛔ **keep the fixture when the test's point is "MY handler is called for this type"** | an unclaimed type is exactly what it needs, and production has none |
| ⭐ **the tell** | `Register(typeof(` / `GetRenderer(typeof(` in the test. ⚠ It fails LOUDLY and specifically — production's own class is named in the failure |

## 4i. ⭐⭐ **RE-MEASURED — the mechanical fraction is ~65 %, not 28 %** *(corrected `2026-12-24`)*

⛔ §4d's *identity-dependent: 162* was **my own heuristic's false positives.** The test was `"[^"]*\b<Name>\b` — `[^"]*` runs PAST a closing quote, so

```
Assert.Equal("alpha", world.GetComponent<TestComponentB>(entity).Name);
```

read as *"the name is inside a string"*. 📌 It also flagged `AuditCompA`, whose only "string" hit is a COMMENT quoting an error message. ⭐ Fixed by extracting real string literals (comments stripped) and asking whether the name is inside one.

| class | fixtures | |
|---|---|---|
| ⭐ **MECHANICAL** | **173** | convert |
| ⚠ **identity-dependent** | **31** | the name is genuinely in a string literal, or `sizeof` / a benchmark |
| ⛔ **save / load** | **39** | the §4b exception |
| ⛔ **type-keyed registry** | **1** | the §4h exception |

⚠⚠ **This is the THIRD estimate of the same number** (248 → 199 → 79 → 173). ⭐ The lesson is not *"measure more"* — each estimate WAS measured. ⛔ **It is that a heuristic standing in for the real question needs its own red-proof**: I never checked that my "name in a string" test said yes only when the name was in a string. ⭐⭐ **A classifier is code, and untested code is wrong in the direction that flatters the plan** — here it made the job look smaller, which is why it went unexamined.

## 4j. ⛔ THE OTHER THREE SUBJECTS — **the id's VALUE, the ATTRIBUTE, the SIZE** *(measured `2026-12-24`)*

⭐ §4a/§4h ask what the test COMPOSES. ⚠ Three more families turn on what the fixture IS:

| the subject | 2600 | ⛔ why a production component cannot stand in |
|---|---|---|
| ⭐⭐ **the id's NUMERIC VALUE** | `EntityRepositoryTests.Comp350` — `AddComponent_SetsHotMaskBit_TypeId350` | the test asserts which side of the HOT/COLD mask boundary the id falls on. ⭐ **The test name carries the number**, which is the tell |
| ⭐⭐ **an ATTRIBUTE** | `OnDemandProviderTests.TransientPos` — `[DataPolicy(Transient)]`, test `AcquireView_ExcludesTransientComponents`; `TwoWorldsTests` sim-only / ui-only | the POLICY is the subject; a production type has the policy production needs, not the one the test needs |
| ⭐ **the SIZE** | `Block4096` / `Block16384`, `Tiny6`, `SmallStore` / `LargeStore`, `Small` / `MediumComponent` | a `fixed byte[4096]` IS the test. ⭐ The tell is in the NAME |

⭐⭐ **The vetting, complete — six checks before any edit:**

| # | check | § |
|---|---|---|
| 1 | `grep -rlw <Name>` — one file, or convert them all together | 4f |
| 2 | the test composes NO world with systems | 4a |
| 3 | nothing does `Register(typeof(T))` in a process-wide registry | 4h |
| 4 | not a scenario save / load round-trip | 4b |
| 5 | the name is not in a STRING LITERAL, and no `sizeof` / benchmark | 4i |
| 6 | ⭐ **the fixture's ID VALUE, ATTRIBUTES and SIZE are not the subject** — read the TEST NAMES | **4j** |

⚠ Check 6 is the one a script cannot do: ⛔ `Comp350` passes 1–5 and still must keep its id.

## 4k. ⛔⛔ AN **ALLOCATION RAIL** CAN BREAK ON THE CONVERSION ITSELF *(measured `2026-12-24`)*

📌 `QueryCandidateIndexTests.CE2418_ASteadyScopeAllocatesNothing` asserts a steady query scope allocates ZERO (CLAUDE.md's hot-path rule). It imports its component types as `using` ALIASES of another class's nested fixtures:

```csharp
using C = Fdp.Tests.DeterministicSimulationTests.Position;
using D = Fdp.Tests.DeterministicSimulationTests.Velocity;
```

⚠ Converting `DeterministicSimulationTests` and repointing the aliases at `SimTransform` / `SimVelocity` **passed alone (3/3) and FAILED in a combined run** — the base passes the same combination 19/19, so the conversion caused it. ⭐ Reverted both files; the other three conversions stand.

| ⭐ what this adds to the vetting | |
|---|---|
| ⛔ **a `using X = <another class>.<Fixture>;` alias is a USE** | ⛔ `grep -rlw <Name>` does NOT find it — the alias names the OUTER class. ⭐ Search `\.<Name>;` too |
| ⛔⛔ **an allocation rail is run-order sensitive** | ⭐ a converted type is now SHARED between test classes, so what is warm when the rail runs changes. ⛔ **Passing the class alone proves nothing** — run it with its neighbours, and against the BASE for the same combination |
| ⭐ **the honest resolution here was to REVERT** | ⛔ giving the rail its own fresh fixture would reintroduce exactly what this task removes; ⭐ a real fix needs to know why the production types allocate there, which is a separate question |

## 5. The rail

```
no  ^\s*\[ComponentId\(   in any test assembly, except the declared exception list
```
⭐ Static, mechanical, no reflection, no reference-closure analysis, nothing per-assembly to maintain. ⭐ It REPLACES `CE-3180`'s per-assembly reflection rail, which this design makes unnecessary.

## 6. ⚠ The risk — and it is NOT "production changes"

⭐ **No production code changes. The product's binaries are untouched.** ⛔ **But "low risk" is not the whole truth**, and the residual risk is the one that matters:

| ⚠ | |
|---|---|
| ⛔⛔ **A converted test can pass for the WRONG REASON** | a fixture is inert; a production type may be read or written by a real system in an integration test. The test stays GREEN while no longer testing what it did — ⭐ and green is exactly what a conversion sweep looks for |
| ⭐ the control | convert ONE project at a time; where a test is more than a unit test, **red-prove it after conversion** (break the thing it tests, see it fail) |
| ⚠ shape assumptions | a production type's size/layout differs — a chunk-packing or serialisation test may silently measure something else. That is what the 46 `DataPolicy`/`StructLayout` cases are |
| ⛔⛔ ids FREED by the conversion | 🔴 **SUPERSEDED — see §6a.** Measured: a fixture is usually SQUATTING on a LIVE production id, so converting it frees NO slot. Genuinely free in `0..511`: **one**, now spent |

## 4l. ⛔⛔⛔ A CENSUS / TRACE ROW IS MATCHED BY **TYPE NAME**, AND A FIXTURE IS **NESTED** *(measured `2026-12-24`)*

📌 **Found converting `RecorderDeltaLogicTests.Position` (CE-16024 ①).** `EntityCensusTests` selected its rows with
`type.EndsWith("+" + name)`. ⭐ **`+` is the CLR's NESTED-TYPE separator**: a fixture declared inside a test class is
`Fdp.Tests.RecorderDeltaLogicTests+Position`, a production component is the top-level `Fdp.Core.SimTransform`.
⇒ after conversion the predicate matched **nothing** and every count read **0**.

| ⚠ why this is worse than §4b/§4e | |
|---|---|
| ⛔⛔ the rail that would catch it is **`SkippableFact`** (`HROT_ENTITY_CENSUS=1`) | ⇒ **no default run shows it.** The §4k advice *"run the whole project"* is NOT enough here |
| ⭐ the same shape, benign, next door | `AccessTraceOffTests.CountOf` used a bare `EndsWith(name)` ⇒ only the string LITERALS had to change |
| ⭐ the fix | match the last segment after **either** separator (`LastIndexOfAny('.', '+')`), never `"+" + name` |
| ⭐ red-proof (run) | restoring `EndsWith("+" + name)` ⇒ `Expected 3, Actual 0` |

⇒ ⭐⭐ **Added to §3's checks: a test that selects a component by its TYPE NAME at runtime — a census, an access trace,
a schema dump, a diff view — must be run WITH ITS SWITCH ON before and after the conversion.** ⛔ A green default run is
not evidence for these.

## 6a. ⛔⛔⛔ CORRECTION — **the id space is FULL, and "freeing" an id mostly does not** *(measured `2026-12-24`)*

> 🔒 **USER RULING, `2026-12-24` (`R-16001`):** *"bitmask will not widen."*
> ⇒ ⛔ every answer to component-id pressure must fit inside `0..511`. ⭐ The levers that remain are **conversion**
> (this design), **reclaiming a test-only id**, and an **id policy** for the irreducible fixtures (`CE-16028`).

⭐⭐ **AND A CORRECTION TO THIS SECTION'S OWN HEADLINE** *(measured `2026-12-24`, later the same day)*: *"freeing an id mostly
does not"* is **half right, and the half it gets wrong is the actionable half**. ⇒ 📐 the two populations behave differently:

| converting a fixture whose id is… | frees a slot? |
|---|---|
| ⛔ **also a PRODUCTION id** *(100 ids, 125 declarations)* | **no** — production already owns it. ⭐ What it removes is the **latent collision**, which is the disease §1 names |
| ⭐ **TEST-ONLY** *(23 ids, 42 declarations)* | ✅ **yes, a real slot.** 📐 Proof: free ids in `0..511` went **1 → 4** this session (`18`, `19`, `506`, `507`) purely by converting test-only-id fixtures |

⛔⛔ **AND THE SECOND HALF OF THAT, MEASURED `2026-12-25` — the lever has a CEILING of SIX, so it is not an answer to
exhaustion** *(`CE-16028` ②)*: 🔴 **an id comes back only when EVERY holder converts.** 📐 Of the **20** test-only ids in
`0..511`, **ONE** (`504`) has all its holders convertible; the other **19** are each blocked by at least one holder that is a
genuine exception. ⇒ **5 free now + 1 reachable = 6.** ⚠ And `504` costs three conversions in three projects to return one
slot. ⇒ ⭐⭐ **convert for the COLLISION removal, which is this design's actual purpose; treat a freed id as incidental.**

### ⚠ A SQUAT IS NOT ALWAYS A LIVE COLLISION — **registered vs merely RESERVED** *(measured `2026-12-25`)*

⛔ I had been calling every squat *"a latent collision with a live production component."* ⭐ **Measured on the
remaining tail: 11 of 13 are LIVE — a real `[ComponentId]` on a registered type — and 2 are RESERVED ONLY**, a
`GlobalComponentIds` constant with nothing attached to it:

| id | constant | state |
|---|---|---|
| `210` | `IEqsTemplateRegistry` | ⚠ **reserved only** — a constant, no registered component |
| `267` | `FakeBrainPathCacheEntry` | ⚠ **reserved only** — its own class says *"not an ECS component in the fake implementation"* (`BrainPathRegistry.cs`): a managed dictionary entry, never registered |

⭐ **Why the distinction matters, both ways:**
- ⛔ A fixture on a **LIVE** id is a collision that can throw as soon as resolution order puts both types in one
  process — ⭐ `498` proved it (design §0).
- ⚠ A fixture on a **RESERVED** id throws **nothing today**. It is a collision *in waiting*: the moment production
  attaches that constant to a real component, the fixture detonates — and the author of the fixture has no signal.
  📌 `TheStagedWriteShowsYellowTests` even documents its own measurement — *"`267` is free (measured across the
  repo; 261–266 are taken)"* — and the constants file now holds `FakeBrainPathCacheEntry = 267`.
- ⇒ ⭐⭐⭐ **that fixture is the argument for `CE-16028` ① in miniature**: the author DID the right thing, measured a
  free id and wrote the measurement down, and the id was reserved out from under the comment anyway. **A
  measured-free convention cannot hold against a growing production space; only a reserved band or a separate
  registry can.**

⚠⚠ **§1 and §6's last row say production holds 474 of 512 with "38 free, growing ~5/week", and that the conversion
grows production's headroom by ~165. 🔴 BOTH ARE WRONG, and the second is the load-bearing one.**

📐 **Measured over the whole repo** *(`[ComponentId(n)]` literals + every `GlobalComponentIds` constant, the scan made
**multi-declarator aware** — `public const int Minefield = 318, MinefieldStrikes = 319, MinefieldKnowledge = 323;` is one
line declaring THREE ids, and a naive `const int \w+ = (\d+)` regex sees only the first)*:

| | |
|---|---|
| production constants in `GlobalComponentIds` | **484** |
| ⛔⛔ **ids genuinely free in `0..511`** | 🔴 **ONE — 280**, and `CE-16025` has now spent it |
| test declarations sitting on an id production **already owns** | 🔴 **188 sites across 135 ids** |

⇒ ⭐⭐⭐ **A test fixture is not usually holding a SPARE id. It is usually SQUATTING on a LIVE production id** — dormant
only because that test assembly never loads the assembly that declares the production type.
📌 The case: `RecorderDeltaLogicTests.Position`/`.Velocity` sat on **220 / 221** = `GlobalComponentIds.AnimationChannel`
/ `LookAtChannel` (`Hrot.MuscleCharacter.Animation/Components/ReplicatedComponents.cs:28,:74`), pinned by
`Phase0ContractsTests.cs:68`.

| ⭐ what this CHANGES about the design | |
|---|---|
| ⛔ the benefit is **NOT headroom** | converting a fixture usually frees **no slot at all** |
| ⭐⭐⭐ the benefit is **removing a latent, order-dependent collision** | which is what §1 said the disease was — ⭐ the design is RIGHT, its stated payoff was wrong |
| ⛔⛔ **the ~8-week exhaustion estimate is void** | the space is **already full**; the next production component needs a freed id, and only a conversion of a SQUATTING fixture that production has NOT yet claimed yields one |
| ⚠ the user's ruling against widening `BitMask512` now BINDS HARDER | ⭐ this is a fact for the user, not a decision for a lane |

⛔ **PRIOR STATE SUPERSEDED:** §1's *"production holds 474 of 512; 38 free"* and §6's *"~165 ids stop being claimed by
tests ⇒ production's headroom grows."* Both measured wrong; corrected here.

## 7. What stays true

⭐ **Every component id is allocated in ONE file, `GlobalComponentIds.cs`** (user, `2026-12-24`; measured: already true — the per-toolkit `*ComponentIds` classes only alias). ⭐ This design STRENGTHENS it: tests add nothing to that file at all, bar the declared exceptions.
⭐ `R-16000` is unchanged: a production id is always its symbolic constant, never a literal.

### ⛔⛔⛔ §4b IS A MISATTRIBUTION — **the rail was ALREADY RED; the conversion did not break it** *(measured `2026-12-25`)*

📌 **§4b recorded `ScenarioSaveLoadTests` as a conversion EXCEPTION** on the evidence that converting its fixture
to `SimTransform` made `RoundTrip_SimHost_EntitiesMatchAfterLoad` fail at LOAD (`Expected 3, Actual 0`). ⚠ An
earlier amendment already noted its *stated mechanism* was wrong. ⛔⛔ **The premise itself is wrong:**

| what was measured `2026-12-25` | result |
|---|---|
| convert the fixture → run | ⛔ `Expected: 3, Actual: 0` — reproduced |
| **revert** the fixture, `touch`, rebuild, run | ⛔ **still `Expected: 3, Actual: 0`** |
| **clean worktree at `1e4afbfa09~1`** (before this session), ORIGINAL fixture, full build | ⛔ **STILL RED**, 4 of 5 passing |
| dump `dom.ToJsonString()` at save time | ✅ **the SAVE is perfect** — all three entities, `SimTransform` complete |

⇒ ⭐⭐⭐ **the rail is a PRE-EXISTING product defect in the LOAD path, filed as `CE-16030`** — it has nothing to do
with using production components. ⛔ **§4b must not be cited as a reason a fixture cannot convert.**

⚠⚠ **The lesson is about ATTRIBUTION, and it is the second time this programme paid for it.** A red that appears
*while* you are converting is not thereby *caused* by converting. ⇒ ⭐⭐ **the cheap control is the one that
settled it: revert, `touch`, rebuild, re-run — and if it is still red, test the ORIGINAL at a pre-session commit
in a clean worktree.** 📌 Note the `touch`: the first revert *looked* like it still failed because `cp` restored
an old mtime and the incremental build kept the mutant (the fourth stale-binary trap) — ⛔ without the `touch`
this would have been recorded as yet another wrong conclusion.

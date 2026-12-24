<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 (what is done) and §4 (the queue, in priority order)
related-designs:
  - ../DESIGN_Tests_Use_Production_Components.md — the design: the rule, the exceptions, and the eight measured hazards
-->

# `CE-16024` — tests use PRODUCTION components · STATUS

⭐ **The rule** (user, `2026-12-23`): *"do we even need test-only components? cant we use the production ones so the problem goes away completely?"* · component ids stay in one file · ⛔ no id as a magic number.

## 1. 📐 The population

| class | files | fixtures | action |
|---|---|---|---|
| ⭐ **mechanical** | 39 | **79** | convert |
| ⚠ **identity-dependent** — the fixture's NAME is in a string, or `sizeof` / a benchmark | 70 | **162** | case-by-case; the dependent observable must move with it |
| ⛔ **save / load / round-trip** | 25 | **46** | declared EXCEPTION (design §4b) |

## 2. ✅ Done — **19 fixtures, every one gated by its own suite**

| project | fixtures | ids returned |
|---|---|---|
| `Hrot.SimHost.Tests` *(3 classes)* | 3 | 280, 507, 508 |
| `Hrot.SimHost.Integration.Tests` | 1 | 506 |
| `Hrot.ClusterRunner.Tests` | 1 | 248 |
| `Fdp.Core.Tests` *(9 classes)* | 11 | 143, 175, 176, 190, 217–219, 244, 310, 320–322, 390, 400, 505, 506 |
| `Fdp.Presentation.Tests` | 1 | 251 |
| `Hrot.Presentation.Tests` | 2 | 247, 510 |

⭐ **Two projects are at ZERO declarations**: `Hrot.SimHost.Tests`, `Hrot.ClusterRunner.Tests`.

## 3. ⛔⛔ THE EIGHT HAZARDS — **all measured, all in the design**

| # | hazard | caught by |
|---|---|---|
| §4b | a **scenario round-trip** special-cases `SimTransform` BY NAME ⇒ 3 entities became 0 | the test |
| §4e | a converter substituting a FIXED ctor **drops field values** | the test |
| §4f | the unit of conversion is the **fixture across the assembly**, not the file | the compiler |
| §4g | ⛔ **a TEXT rename is unsafe** — `A`/`B`/`C` matched 43 files | the compiler (by luck) |
| §4h | a **process-wide REGISTRY keyed by type** already claims the production component | the test |
| — | an orphaned `[StructLayout]` left by stripping a declaration | the compiler |
| — | a mangled multi-field initialiser | the compiler |
| — | **field PATHS change** (`.X` → `.Position.X`, `nameof(T.Field)`) | the compiler |

⭐⭐ **Three of the eight are invisible to the build.** ⇒ ⛔ **a build-only gate would ship silent wrongness**; every converted class runs its own suite before its commit.

## 4. ⭐ The queue, in priority order

| | what | why here |
|---|---|---|
| ① | **single-file, long-named, bare-repo fixtures** across `Fdp.ModuleHost.Tests` (31), `Fdp.Toolkits.Tests` (46), `Hrot.Blueprints.Tests` (14) | best fixtures-per-edit; the proven method |
| ② | **`TestComponents.cs`** — `Position` (**58 files**), `Velocity` (20), `IntComponent` (17), `Health` (9) | the backbone of `Fdp.Core.Tests`; ⛔ **Roslyn only** (§4g), and `Health` SHADOWS a production component of the same name |
| ③ | **data-breakpoint fixtures** (`Hrot.Diagnostics.Breakpoints.Tests`, 20) | they watch a FIELD PATH by name; production `Health.Current` matches `TestHealth.Current`, but `int`→`float` churns every assertion |
| ④ | **the magic-number site** `RecordingExportServiceTests.cs:1109` — `mask.SetBit(297); // HarnessVelocity` | the user's rule: ⛔ no id as a magic number |
| ⑤ | **the rail** (design §5) — one grep: no `[ComponentId]` under a test project outside the declared exception list | ⛔ nothing holds the line without it |

## 5. ⚠ Judged NOT convertible, with the reason

| fixture | why it keeps its id |
|---|---|
| `ComponentIdAttributeTests` · `ComponentTypeRegistry*Tests` (13) | they test the ID MACHINERY — ids of their own ARE the subject |
| `ValueCopyTests.Frame` | tests `IValueCopy` / `SnapshotViaClone` |
| `TwoWorldsTests` Tw* (5) | the fixtures carry SIM-ONLY / UI-ONLY roles; the test asserts which world holds what |
| `EntityCommandBufferTests` `Block4096` / `Block16384` | `fixed byte` buffers — SIZE is the point |
| `EntityAwareRendererTests.SampleComponent` | §4h — production's own renderer claims the type |
| `TheReviewTimelineTracksTests` · `TheFileReviewTests` | watch `"ReplicaProbe.X"` AS A STRING; conversion makes it a nested path |

⇒ ⭐ **Every one is a place where "an arbitrary component" IS the thing under test** — and production has no arbitrary component. ⛔ That is the honest limit of the idea, not a failure of it.

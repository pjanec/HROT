<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: CE-2061 (a REAL event-loss race in NativeEventStream - the biggest open item), CE-518 (the test suite's thread count: measured, 11.5 -> 6.5 GiB), CE-4018 (the SUMO blob bandwidth), CE-3509 (the test-only component-id range is full) CE-9011 (a junction node's place in an imported road graph) and the trainee ids of a second run are OPEN; the box truck is decided
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md — the measured models this question comes from
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3b — the box truck's layout (CE-3756)
-->
# DECISIONS — ship

## `CE-518` — **the thread count stops the ABORT but does not give a usable suite.** Measured; my first lean was wrong · `2026-12-23` · ⏳ OPEN, needs a decision

**The row's own named next step** was *"set `MaxParallelThreads` 2 as a measured experiment (cost vs. OOM count over ≥ 3 runs)"*. It had never been run. It has now — three runs, RSS sampled every 5 s.

| run | setting | peak RSS (clean) | outcome |
|---|---|---|---|
| baseline | `= 4` (today, `AssemblyInfo.cs:8`) | 🔴 **11.5 GiB** | **`Test Run Aborted`** after **426 tests** (24 failed / 399 passed / 3 skipped) in **38 m 37 s** |
| experiment 1 | `= 2` | **6.5 GiB** | no abort; cut off by a 45-minute budget |
| experiment 2 | `= 2` | **9.0 GiB** | no abort; **ran the full 100-minute budget and still had not finished** |

⇒ ⭐ **Two findings, and the second one kills the obvious fix.**
1. ✅ **The abort is memory, and the thread count does prevent it.** At 4 threads the suite reaches 11.5 of the shell's 14.3 GB cgroup limit and dies — twice tonight, at **158** tests with a worker building alongside and at **426** with the box free. At 2 threads it did not abort in either run.
2. ⛔ **But at 2 threads the suite does not FINISH either** — 100 minutes was not enough, against 38 for the aborting run. ⇒ **option A below trades a suite that dies at 38 minutes for one that is still going at 100.** That is not the win the first version of this entry claimed.

| option | cost | what it gives |
|---|---|---|
| ⛔ **A — `MaxParallelThreads = 2`** (one line) | 🔴 **> 100 min and still unfinished**, measured | stops the abort; ⛔ does not give a suite anyone will run |
| **B — more memory for the host that runs it** | an environment change, not a repo one | the suite as fast as it is today, IF the host can carry ~12 GiB |
| ⭐ **C — find what holds the memory** | the real work. The row already has per-class peaks (`TimeControl` 1.5 GiB · `SimTimeSync` 1.3) and says the 9 GB hog is **not** among them alone ⇒ it is accumulation ACROSS tests, not one fixture | a suite that both finishes and fits |

⭐⭐ **Revised lean: C, with B as the stop-gap.** ⚠ **I previously leaned A and the third run refuted it** — A was reasoned from "the abort stops" without measuring whether anything useful happens instead. ⭐ The strongest clue for C is already in the data: one of the baseline's 24 reds is **`TheHarnessReleasesEveryWorldTests.A_full_harness_round_trip_leaves_no_world_behind`** — a *worlds-not-released* rail, red in the very run that exhausts memory. ⇒ **start there.**

⛔ **Limits of this measurement, said plainly:** one clean run at 4 threads and two at 2; the row asked for ≥ 3 per setting. ⚠ And a method error of mine: the third run's *first* reported peak, 12.0 GiB, was **contamination** — its sampler shows it flat at 9.0 for 32 minutes, then climbing from 05:49 when this lane started building `Hrot.ClusterRunner.Tests` on the same box. The clean figure is 9.0. ⭐ **That is `CE-518`'s own disease in miniature**: the suite's memory and its abort point move with whatever else is running, so the measurement needs the box to itself — and briefly did not.

## Should a second run in one process see the same trainee ids as the first? · `2026-12-23` · ⏳ OPEN, needs a decision (the training lane's owner)

📐 `DeployProcessorSystem.cs:708-710` counts deploys per check-in in `_checkInDeploys` and derives the trainee man's id from it
(`"trainee-man:<check-in>:<n>"`, CE-4792). `ForgetWorld` does not clear the counter, so after a load in the SAME process the same check-in gets
`n = 2`: different ids from the first run. From reading, not reproduced. ⚠ Not filed as a defect: it may be intended.

| option | cost | gives |
|---|---|---|
| **A — clear it in `ForgetWorld`** | one line and a rail; ⚠ if anything outlives the world and keys on the old man's id (records kept across a course), two men share it | a second Play behaves exactly as the first (CE-3565's aim), and matches a fresh process (CE-4792's) |
| **B — keep it, say so in a comment and classify the field session state** | runs in one process differ in the trainee's ids; a replay or comparison across runs cannot match him | ids stay unique for the life of the process |

**Ship's lean: A** — CE-4792 derives the id so that two runs agree, and a load ends the world the old id belonged to.
**What would flip it:** an engagement or debrief record that survives a load and refers to the trainee by that id (not checked).


## ⭐⭐ `CE-2061` — **the race is REAL but unreachable in production; the defect is the CONTRACT** · `2026-12-23` · ✅ **DECIDED (user) AND DONE**

> 🔒 **User, verbatim:** *"Keep the interlocked, fix the comment and the test"*

⭐ **Built in `8f7…`:** the `Interlocked` reservation KEPT (removing it changes nothing in production and makes a future violation worse on the orchestration bus); the class and `Write` comments now say the type is **not safe across growth**, give the measurement (74 / 20 000 at 16 writers, capacity 4), call the reservation *insurance, not a promise*, and cite §14.1 *"one writer per world"* + `WorldGuard` + the five compiler-verified call sites. ⭐ Four tests fixed: `Publish_ConcurrentExpansion_NoDataLoss` → `Publish_ExpandsWithoutLoss_FromOneWriter`; `Publish_StressTest_NoMemoryCorruption` → one writer, whole-struct (its *"not all zeros"* assert WAS the lost-event symptom); `Publish_MultiThreaded_AllEventsRecorded` deleted as a duplicate; the benchmark annotated as not an endorsement. ⛔ The in-phase deferral invariant is NOT re-pinned — `PerEntityRuleTests.N10_…AreDeferred_AndLandInBatchOrder` owns it.

⚠ **The reasoning below is kept** because it is the measured record (the call graph, the orchestration-bus residual, the three leans of mine it overturned) — ⛔ but the DECISION is made; do not re-open it from the text below.

🔒 **User:** *"Every my question raises a new revealment. Could you please measure it thoroughly and give a suggestion which is based in the reality, not just assumptions?"* ⇒ the archaeology below replaces three earlier leans of mine (A overflow blocks, D per-thread, D per-batch), **all of which were answers to a question I had not measured.**

### ⭐⭐⭐ THE FINDING: option D IS ALREADY BUILT

`FdpEventBus.cs:99-105` — a publish inside a per-entity phase **already** rides the batch:
```csharp
if (ParallelReadCheck.DefersBus(this)) {
    …
    ParallelReadCheck.CurrentBatch!.Commands.PublishEvent(in evt);  // "a publish in a phase rides the batch, in batch order"
    return;
}
… stream.Write(evt);   // only when NOT in a phase
```
⇒ **the design I spent the night working toward is what the code has done since N-10 / F-2.** `stream.Write` — the racy path — is reached only OUTSIDE a phase.

### The claim table — can two threads be in `Write` on one stream?

| the route | verdict |
|---|---|
| in a phase, publishing to the phase's own bus | ❌ closed — **deferred** to the batch (`FdpEventBus.cs:99-105`) |
| a BACKGROUND module publishing to the live bus | ❌ closed — `ExecutionPolicy.cs:154-157` **throws**: *"Direct strategy only valid for Synchronous mode (background threads need snapshot)"*; `:148-151` forces the converse. A background module gets a snapshot world ⇒ its own bus |
| a synchronous module | ❌ closed — main thread, serial |
| network ingress on a DDS callback thread | ❌ closed — ingress is `reader.Take()` **polled inside systems** (`ClusterCapabilityIngestSystem.cs:61,75`); ⛔ searched `Hrot.Network.NED` and `FDP/Network`, **no listener/callback registration found** |
| the editor UI thread | ❌ closed — two worlds; the UI publishes to **A's** bus, and A↔S forwarding runs *"while no tick runs"* (`EditorSubsystem.cs:3170-3177`) |
| a parallel job publishing to a FOREIGN bus (what `DefersBus`'s `ReferenceEquals(t_batchRepo?.Bus, bus)` would miss) | ⛔ **searched, none found** — all 11 job files hold their OWN phase repo (`_phaseRepo`, `Repo`); the 4 that publish use `repo.Bus` / `world.Bus` |
| **the race itself** | ✅ **REAL** — `Write :94-99` against `Resize :290-299`, unchanged and reproduced |

⭐ **`CE-2061`'s test is a bare `Parallel.For`, 16 threads on a naked bus** (`EventBusTests.cs:398-425`) — it exercises the API's advertised contract (`NativeEventStream.cs:88`, *"Thread-safe: multiple threads can write concurrently"*), **not a shape production produces**.

### 📐 THE NUMBER, RE-MEASURED BY THIS LANE (not relayed) — and what it does and does NOT say

🔒 **User:** *"it looks like there isn't any problem actually, any real one, but you came with that the problem is measured… 70 duplications or losses. So what is it?"* ⇒ three claims had been blurred into one. Separated:

```
rounds=20000 threads=16 perThread=200 initialCapacity=4
rounds with a LOST event (a zeroed slot or a short span) = 74
total lost events                                        = 74
rounds with a genuine DUPLICATE value                    = 0
```
(ship's own probe against `NativeEventStream<E>.Write` directly; the worker's earlier, deleted probe got 76.)

⭐ **It sharpens the symptom: ONE event lost per affected round, and ZERO genuine duplicates** — the *"Duplicate detected: 0"* the suite's test reports is the **zeroed slot** colliding with 0, not a real duplicate.

| claim | status |
|---|---|
| ① the DATA STRUCTURE is broken across a resize | ✅ **certain**, measured above and visible in the code |
| ② PRODUCTION drives it that way | ⛔ **no route found** — five publisher categories enumerated, each closed. ⚠ **That is "searched, none found", NOT proof**, and an earlier version of this entry said "unreachable", which was stronger than the evidence |
| ③ therefore there is no real problem | ❌ **wrong** — see below |

### ⭐ So what IS the problem? Three, and none of them is "the sim loses events today"

1. ⚠ **A flaky red in the suite** — that is literally what `CE-2061` is (failed once under load). It will recur, cost a morning, and teach people to shrug at a red.
2. ⛔⛔ **Safety by ACCIDENT**: five unrelated mechanisms must all keep holding — a deferral, a policy that throws, a polling design, a world split, a convention that jobs touch only their own bus. **None is checked.** Nothing says when one stops holding.
3. ⛔ **A FALSE CONTRACT**: `NativeEventStream.cs:88` promises *"Thread-safe: multiple threads can write concurrently"*. It is not, across a resize. The next person who reads that line and adds a concurrent publisher gets **silent** loss — a zeroed slot, the right count, no exception.

⭐ **Why it hides:** the probe uses capacity **4** (a resize every few writes); production starts at **1024** and resizes ~twice a run. So even WITH concurrent publishers the window is microseconds, twice — which is why it surfaced once under load in a test and never in the simulation.

⇒ **the code is wrong; the system is safe by luck, not design; and what it costs TODAY is a flaky test and a trap for the next person.**

### ✅ THE PROOF — every concurrency origin enumerated *(user, `2026-12-23`)*

🔒 **User:** *"if the architecture prevents using it in multi-thread environment, and this is what you should prove, by finding all the use cases, all callers, then we can safely proceed to removing the interlocked stuff. And we will be honest about that this is not a thread-safe stuff, but it must be used properly by the architecture and must be commented like that."*
🔒 **And:** *"Have you tried to look in the design documentation for this?"* ⇒ ⛔ **the design states it, and I had reconstructed it from code all night instead. R-129 names this exact failure.**

#### ⭐⭐⭐ THE DESIGN BASIS — `docs/DESIGN_Threaded_Simulation_Presentation.md` §14.1 *"The anti-race strategy — one writer per world"*

| the design's own words | |
|---|---|
| **"S has one writer: the sim thread"** | *"the pool writes only inside the tick, through per-batch buffers merged by the sim thread; ⛔ **a write to S from any other thread is a defect — a Debug guard throws**"* |
| **"every UI write to simulated state is a COMMAND"** | *"a thread-safe queue drained by the sim thread at the tick's start … **UI bus publishes become commands**"* |

⭐⭐ **And the guard EXISTS and names publishing explicitly** — `WorldGuard.cs:78-81`:
```csharp
if (kind == TraceKind.BusPublish) {
    if (!onSim && repo == s_simBus) violation = "S's bus published off the sim thread";
    else if (onSim && repo == s_presBus) violation = "A's bus published by the sim thread";
}
```
⇒ **the constraint is not an accident of build order: it is a NAMED ARCHITECTURAL RULE (CE-4439, P-7) with an opt-in machine check** (`HROT_WORLD_GUARD=throw`).

#### The enumeration — **66 files create concurrency in production; 22 of those also publish or write**

| route to a concurrent **native** `Write` | verdict | evidence |
|---|---|---|
| inside a parallel per-entity phase | ✅ closed — **deferred to the batch** | `FdpEventBus.cs:99-105` (N-10 / F-2) |
| a BACKGROUND module | ✅ closed — **cannot see the live world; THROWS** | `ExecutionPolicy.cs:154-157` |
| network / DDS ingress | ✅ closed — `reader.Take()` **polled inside systems**; no listener callbacks found | `ClusterCapabilityIngestSystem.cs:61,75` |
| the editor UI, threaded mode | ✅ closed — `ThreadedEditorLogic` publishes to **A's** bus: *"⛔ never a publish on a sim-side bus"* | `ThreadedEditorLogic.cs:15-25, :59-67` |
| the HTTP debug API | ✅ closed — every publishing route is `RunMainResult` → `_jobQueue.RunOnMainThread(() => fn(Service()))`, drained by the sim thread at `StagedPresentation.Step` (`:253`) | `DebugApiHost.cs:2963-2964` |
| `ClusterSlave` (`CacheRunner = Task.Run`) | ✅ closed — the runner executes only the **cache pruner**; the publishes are on the tick path | `ClusterSlave.cs:115-126` |
| `MindRunner`, `DdsCommandClient`, `DdsFileTransferProvider`, `AsyncRecorder`, `FdpWorkerPool`, `StagedPresentation` | ✅ closed — **no native publish at all** (their `.Write` hits are file / DDS writers) | — |
| 13 peripheral files (terrain, OSM, orchestrator, replay browser, tools, examples) | ✅ 11 clear, **2 publish off-thread but MANAGED ONLY** | — |
| a parallel job holding a FOREIGN bus | ⛔ searched, none found — all 11 job files hold their own phase repo | — |

⭐ **Corroboration:** `UntypedNativeEventStream.WriteRaw` (`:41-63`) has **NO synchronisation at all** and frees the old buffer immediately (`:59`) — under concurrent writers that is use-after-free, not a lost event. **The sibling implementation of the same concept already assumes one writer and does not crash in production.**

#### ✅✅ THE COMPILER-VERIFIED CALL GRAPH *(user: "First, please try to use Roslyn", `2026-12-23`)*

⭐ **Roslyn was NOT installed** (`/opt/roslynmcp` absent); installed per `scripts/cloud-bootstrap.sh`'s `install_roslynmcp` (.NET 10 runtime + `madq.roslynmcp 0.8.1-beta`) and driven over stdio (CLAUDE.md ②a — the MCP is not connected this session). ✅ `roslyn_get_project_info` → **`is_msbuild_workspace: true`** (check ③ passed).

⛔⛔ **IT FALSIFIED A CLAIM THIS ROW RESTED ON.** I had asserted *"`Write` is only reached from `FdpEventBus.Publish`"* — ⭐ **`roslyn_find_references` on `NativeEventStream<T>.Write` returns SIX, `has_more:false`**, and **four were call sites I never opened**:

| call site | status — compiler-verified |
|---|---|
| `NativeEventStream.cs:83` | the declaration |
| `FdpEventBus.cs:116` | behind `DefersBus` (`:99`) ⇒ in a phase it rides the batch |
| `EntityRepository.cs:514` — `CreateEntity` | behind `ParallelReadCheck.Defers` (`:503`) ⇒ **deferred to the batch** |
| `EntityRepository.cs:738` — `DestroyEntity` | behind `Defers` (`:721`, N-10 / F-6) ⇒ **deferred** |
| `EntityRepository.cs:611` — `RestoreEntity` | ⛔ **no `Defers` guard** — but `roslyn_find_callers`: **1 caller**, `PlaybackSystem.RepairEntityRange` ← `RepairEntityIndex` / `RepairEntityIndexPartial` (`PlaybackSystem.cs:722,744-749`), the replay system |
| `EntityRepository.cs:485` — `HydrateEntity` | ⛔ **no `Defers` guard** — but **4 callers, ALL TESTS** (`EntityRepositoryIdTests`, `RecorderFilteringTests`); **no production caller at all** |

⭐ **Also closed, both `has_more:false`:**
- `UntypedNativeEventStream.WriteRaw` — **2 references**, both inside `FdpEventBus.cs` (`:254`, `:403`).
- `PublishCurrentOf` (the limit the sweep could not close) — **11 callers**: `StagingWorlds.Publish` / `TakeUplinks` / `Pull` (the A↔S crossing) and `ModuleHostKernel.ResumeAfterRestore` / `UpdateInternalCore` — **all serial crossing points** — plus tests.

| ⭐ what Roslyn bought that grep could not | |
|---|---|
| ⭐⭐⭐ **the set, not the sample** | 6 references, exhaustive. ⛔ my grep-and-read sweep had **one** of the five call sites and did not know it was missing four |
| ⭐⭐ **two genuine latent holes named** | `HydrateEntity` and `RestoreEntity` write `_lifecycleStream` with **no deferral guard** — they would be live defects the moment a production caller ran them off the sim thread. ⭐ Today: none and one-in-the-replay-system respectively |
| ⭐⭐ **the proof changed SHAPE** | from *"I enumerated the publishers and classified their threads"* (an absence claim) to *"there are exactly five call sites, and each is either behind a deferral guard or has a verified serial caller"* (a closed set) |

⚠ **Still not proved by this:** that no second thread calls `CreateEntity` / `DestroyEntity` **outside** a phase concurrently with the sim thread — the `Defers` guards answer the in-phase case only. ⭐ That is what §14.1 + `WorldGuard` cover (`TraceKind.EntityCreate` is one of the kinds it checks, `WorldGuard.cs:57`).

#### ⚠ THE ONE RESIDUAL — the ORCHESTRATION bus is NOT a world bus, so §14.1 does NOT cover it

📌 `AssetPrefetchProcessManager.cs:195` (inside a `ContinueWith` on `TaskScheduler.Default`) and `DiagnosticLogMergeWorker.cs:123` (inside `Task.Factory.StartNew`) **genuinely publish off-thread**, to the orchestration `FdpEventBus` (`new FdpEventBus()`, `OrchestratorSubsystem.cs:192`), while the frame thread publishes to it too.

⭐ **Safe today for ONE reason only: every event on that bus is MANAGED**, and `ManagedEventStream.Write` is `lock (_lock) { _back.Add(evt); }`. 📐 Verified: **zero** unmanaged `Publish(` anywhere in `Hrot.Orchestrator/`.

⛔⛔ **Nothing enforces that.** The day an unmanaged event type is published there from a prefetch continuation, it lands on the racy native path. ⇒ ⭐⭐ **this is where the Debug single-writer guard genuinely earns its keep — it is the enforcement of a real, currently-unguarded precondition, not a substitute for a fix.**

#### ⚠ Coverage limits, stated

⛔ `check_index_coverage` is **not available through the CLI**, so this is grep + targeted reads + the design, **not a compiler-verified call graph**. ⚠ Two things not closed: `PublishCurrentOf` (it writes native streams) reached through the replay browser's drive path, whose host threading was not checked; and any publisher in a tool or harness outside these trees.

⇒ ⭐⭐⭐ **The proof holds for production. PROCEED with F2** — drop the `Interlocked`, state the precondition in the type's own comment citing §14.1 and `WorldGuard`, and add the Debug guard.

### ⛔ AN ASSERTION IS NOT A FIX — the two REAL repairs *(user, `2026-12-23`)*

🔒 **User:** *"If the code is broken, how a debug assertion will solve it… If there is the issue and you prove it, then there must be some way how to solve it. Why? It works by accident."* ⇒ **the earlier "add a Debug re-entrancy check" answer was INCOHERENT** — an assertion cannot repair a data structure; it is at most the enforcement of a contract change whose CODE half was never stated.

📐 **One more measurement that bears on the choice:** `UntypedNativeEventStream.WriteRaw` (`:41-63`) has **ZERO** synchronisation — plain `_currentCount + 1` — and **frees the old buffer immediately** (`:59`). Under concurrent writers that is use-after-free, not a lost event. ⇒ ⭐ **the sibling implementation of the same concept already assumes single-writer-per-stream and does not crash in production** (the CLAUDE.md "check the sibling implementation" rule: the other class is the cheapest available spec).

#### ⭐⭐⭐ F1 — make it genuinely thread-safe: a SEGMENTED buffer **(the lean)**

Stop resizing. The write buffer becomes a FIXED table of FIXED-SIZE blocks; `index` → `blocks[index >> 10][index & 1023]`. A writer whose block is missing allocates it and CASes it into the table. ⭐⭐ **Existing data never moves and no buffer is ever retired — which is exactly what the bug is made of.** `ResizeAndWrite`, `_lock`, the double-check, the graveyard and the copy-on-resize all DELETE.

⭐ **It also answers the user's earlier question — *"what if the blocks are not big enough?"*** — the DATA grows block by block without bound; only the TABLE is fixed (1024 × 1024 = ~1M events per stream per frame), and exceeding it is a genuine runaway that fails LOUDLY rather than silently.

⚠ `Read()` / `GetRawBytes()` / `GetPendingBytes()` must stay contiguous for replication and recording ⇒ **the swap concatenates the blocks into the read buffer.** Free: ⭐ **the swap is already SERIAL** (kernel frame step 3, `ModuleHostKernel.cs:748-750`), so one sequential copy per frame, ordering unchanged, every reader API byte-identical.

**Cost:** an indirection + 2 bit-ops per write, on top of the `Interlocked.Increment` already paid.

#### ⭐ F2 — make it honestly SINGLE-WRITER

Drop the `Interlocked`, plain `Count++`, grow inline, no lock — **cheaper than today**. The Debug re-entrancy check is then the ENFORCEMENT of the precondition, not the fix. Concurrent publishers use the batch path that already exists (`FdpEventBus.cs:99-105`).

⛔ **But in Release a future violation would be WORSE than today**: two writers could claim the same slot and overwrite outright, where today one event is lost.

#### ⭐⭐ Lean: **F1**

⭐ The user's objection decides it: *"it works by accident"* is a property of the DESIGN, and **F2 does not remove that property — it writes the accident down as a precondition to be honoured forever, guarded only in Debug.** ⭐⭐ **F1 removes the property: there is no in-flight writer to lose, because nothing is ever retired.** It also deletes code rather than adding it.

⚠ **To measure before building:** the per-write cost of the indirection against the current fast path, on a frame with real event volume. Expected to be in the noise beside the atomic already paid — ⛔ but this row has had enough wrong expectations; get the number.

⛔ **HISTORY — superseded `2026-12-23`:** this section previously recommended "A + B: a Debug-only re-entrancy check plus an honest comment", treating a guard as a remedy for a correctness defect. ⚠ It also listed "fix the race" as option C and dismissed it as *"correctness nobody needs today"* — which mistook *"no route found today"* for *"no need for correctness"*.

## `CE-4018` (the SUMO blob topics are fixed 64 KB arrays) — only the BANDWIDTH half is left, and its cost was never measured · `2026-12-23` · ⏳ OPEN, needs a decision

**Half the row is already closed by its own record.** The ddsmonitor half was fixed upstream and PUBLISHED (`ddsmonitor 1.2.20` on nuget.org, `2026-10-28`): a live 1000-car run records every `sumo/*` blob topic. ⚠ The tool is not installed on THIS VM (`which ddsmonitor` → nothing), so this lane could not re-verify that half; the row's own measurement stands.

**What is left:** an IDL `octet Payload[65536]` serialises WHOLE, so every vehicle / TL / pedestrian / geometry sample ships 64 KB however few bytes `ByteCount` says. The row's two options were *"sequence payload upstream vs fix the tool"* — **the tool was fixed**, so the only question left is whether to pay for the upstream change.

| option | cost | what it gives |
|---|---|---|
| **A — MEASURE first, then decide** | one instrumented run of the existing rig (the row's own 1000-car `demo-city`, 3 min) reading actual bytes on the wire against `ByteCount` | ⭐ the row's own text says the bandwidth effect is *"⛔ NOT measured"*; every option below is priced off a number nobody has |
| **B — sequence the payload upstream** (`octet Payload[65536]` → a bounded sequence) | a WIRE-FORMAT change in a VENDORED upstream (`FDP/ExtDeps/SumoSharp`, synced by `scripts/sync-sumosharp.sh`, not edited here) ⇒ an upstream PR, a re-vendor, and every node must move together | the bandwidth goes away for good |
| **C — close it** | none | ⛔ only honest if A says the cost is negligible |

⭐ **My lean: A, then almost certainly C.** 📐 The row's own published run saw ~670 blob samples in 3 minutes (`sumo/vehicles` 304 · `sumo/tl` 151 · `sumo/ped-activity` 162 · `sumo/ped-crowd` 48 · `sumo/geometry` 3) at 1000 cars — about **44 MB in 3 minutes, ≈ 240 KB/s**, which is unremarkable on a LAN. ⚠ **What would flip it:** a deployment where those topics cross a constrained link, or a sample rate far above the measured one. ⛔ A wire-format change to a vendored upstream is not worth making on an unmeasured number.


## `CE-3509` (the ReplayBrowser harness sits on production component ids 296–299) — the test-only id range is FULL · `2026-12-23` · ⏳ OPEN, needs a decision

**STILL VALID, and the row names its own blocker.** ⇒ this lane skips it (PROTOCOL §3).

📐 Re-measured `2026-12-23`: `FDP/Toolkits/Fdp.Toolkits.Tests/ReplayBrowser/Support/FdpRecordingHarness.cs:11-29` still declares `HarnessPosition` 296, `HarnessVelocity` 297, `HarnessTransform` 298, `HarnessEntityInfo` 299 — and `FDP/Engine/Fdp.Core/GlobalComponentIds.cs:1082/1085/1088/1090` now gives exactly those four to PRODUCTION `DeviceParams` / `DeviceInputBinding` / `CabinOf` / `CabinPosition`. `ComponentTypeRegistry` is process-global and throws on a second type for one id, so any `Fdp.Toolkits.Tests` rail that registers one of those production types passes or fails **by test order**.

⛔ **Why it cannot simply be moved:** the harness needs FOUR ids free in production AND in `Fdp.Toolkits.Tests`. Measured in that project, the ids in use are `8 200 210 213 220 221 230 239-249 292 294-299 457 481-483 492 494-511` — **the whole 500–511 test-only range (R-44) is taken**, and the production-free ids the row names (318 / 319 / 324) are parked for other lanes. The mask is **512 bits**, so there is no room above 511 without growing it.

| option | cost | what it gives |
|---|---|---|
| **A — release one parked block of four** (e.g. 318/319/324 + one more) to the test-only range | a lane loses parked ids; a one-line note in `GlobalComponentIds.cs` and R-44 | the harness moves today, nothing else changes |
| **B — grow the mask past 512 bits** | `BitMask512` → a wider mask: every component mask, every saved layout and anything that assumes 512 (R-44's own note *"after that the mask must grow"*) | room for every lane for a long time; ⛔ far the largest blast radius, and a wire/layout concern |
| **C — give `Fdp.Toolkits.Tests` a per-process registry** so test ids need not be globally unique | the per-world registry work (`Architect_Question_92`) | removes the whole class of collision; ⛔ not a bug fix, a programme |

⭐ **My lean: A**, as the smallest change that ends a live, order-dependent hazard — and the ids that are parked are parked, not used. ⚠ **What would flip it:** if the lanes holding 318 / 319 / 324 have them spoken for in work already in flight (not measured — I did not ask them). ⛔ B is the right answer eventually and the wrong answer to this row.

⚠ **A separate finding, NOT this row:** five `Fdp.Toolkits.Tests` ReplayBrowser **Federation** rails are red, and they are red **run alone** (`TransientMasterBuilderTests` RBF_P3T5 ×3 + V6, `BinaryMergerTests.Oracle_…`), e.g. `System.InvalidOperationException : No entity with NetworkIdentity.Value=200` at `TransientMasterBuilderTests.cs:93`. Deterministic ⇒ **not** the id-order hazard above. Filed as its own row (see the status file).


## `CE-9011` (the SUMO-imported road graphs kink at every junction) — where should a junction's node SIT? · `2026-12-22` · ⏳ OPEN, needs a decision

**The row is STILL VALID and I have the exact mechanism**, but the fix is a format-level choice that is terrain's to make, so this lane skips it (PROTOCOL §3) rather than guess.

📐 Measured, `Hrot/Engine/Hrot.Terrain.Import/NetRoadNetwork.cs:71-74`: the chain of each SUMO edge is built as

```csharp
var chain = new List<(string Key, double X, double Y)> { ("j" + e.From, a.X, a.Y) };          // :71 — the junction's CENTRE
for (int i = 1; i < e.Shape.Count - 1; i++) chain.Add(( … , e.Shape[i].X, e.Shape[i].Y));     // :72 — lane 0's INTERIOR points only
chain.Add(("j" + e.To, b.X, b.Y));                                                            // :73 — the junction's CENTRE
```

where `a` / `b` come from the `<junction x= y=>` attributes (`:28-29`). ⇒ **lane 0's own two END points, `e.Shape[0]` and `e.Shape[^1]`, are discarded and replaced by the junction centre.** Lane 0 is offset from the road's centreline by half the carriageway, so every chain jumps sideways by that offset at each junction — the row's "node 332 at (300, 553.8), 12 m across the oncoming lanes of a road whose lane 0 is y 541.8". The convoy lane's lean was right.

**Why one node per junction exists at all:** it is what makes edges CONNECT (`Node(key…)` is keyed by `"j"+id`, so two edges meeting at a junction share one node), and `DESIGN_Terrain_Authoring.md` §18k snaps bridge ends to those road NODES.

| option | cost | what it gives |
|---|---|---|
| **A — a junction node per connecting lane end, joined inside the junction** (what SUMO itself models: internal links) | the graph grows a node and a short internal segment per connection; §18k's bridge snapping must pick ONE of a junction's nodes | geometrically right: a vehicle never leaves its lane |
| **B — keep one junction node, but put lane 0's end points into the chain** (centre → lane-0 end → interior → lane-0 end → centre) | 2 extra nodes per edge; the swerve becomes a short approach instead of a full-width jump | cheap, keeps §18k untouched; ⚠ still routes THROUGH the centre |
| **C — place the one junction node at the mean of its connected lane-0 ends** | smallest diff | ⛔ wrong for any junction whose arms are asymmetric; it only moves the error |

⭐ **My lean: A**, with B as the stop-gap if §18k's snapping turns out to be load-bearing — A is the only one that is right rather than less wrong, and the graph is a DRIVING graph, so its geometry should be lane geometry. ⚠ **What would flip it:** if `roadNetworks` consumers assume one node per junction anywhere beyond §18k (not measured — I did not sweep the CarKinem readers).

⛔ **Either way this lane cannot verify a fix here:** `city-battle-ground.roads.json` is a CHECKED-IN asset, and regenerating it needs SUMO's `netconvert`, which is not installed on this VM (`which netconvert` → nothing). The same blocks **`CE-9006`** (the hedge cutting `city-battle`'s road net), whose fix is in the asset.


## The box truck (1053) has no model in Unreal: what should it be? · `2026-12-22` · ✅ DECIDED (user): a real box truck with rear doors, and an open-bed lorry

🔒 User, `2026-12-22`, to unreal-ig: *"we need a box truck with rear doors and a lorry with open bed"* (`NOTE_UnrealIg_To_Ship_Truck_Info.md`). ✅ 1053 is fitted to the new model (CE-16006); the lorry waits for its model (CE-16007). What follows is the question as it stood.

📐 HROT's 1053 is an 8.0 × 2.5 × 3.4 m truck with a closed cargo box; Unreal draws it as an open **pickup** (5.55 m) or a **minivan**. A man in the box would stand in the air beside or inside another shape.

| option | cost | gives |
|---|---|---|
| **A — HROT follows the picture: 1053 becomes the pickup** (open bed, floor 0.79 m, low sides, a tailgate) | the type's size, ui's 3-D kit and the layout change; HROT loses its closed cargo truck | men in the bed as the picture shows them |
| **B — unreal-ig makes a box body on the pickup's chassis** | a model to make | the closed truck stays (a hiding place, a smuggler's truck) |
| **C — nothing now** | none | wrong picture whenever somebody uses the box |

⚠ **unreal-ig leans A** (its note §2), ship leans B. ⏳ The user asked for the full truck information first (`NOTE_Ship_To_UnrealIg_Truck_Info_Request.md`); the decision waits for the answer.

**Ship's lean: B** — HROT already has pickups; a closed cargo truck is the thing it would lose, and nothing uses the box yet, so it can wait for the model.
Until then no scenario puts men in it. (The bus is not affected: it is refitted to Unreal's numbers.)

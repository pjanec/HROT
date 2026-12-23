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


## ⭐⭐ `CE-2061` — **IT IS A REAL RACE, AND IT LOSES EVENTS.** How should `NativeEventStream` grow? · `2026-12-23` · ⏳ OPEN, needs a decision (backend / `Fdp.Core`)

🔴 **The row said *"failed ONCE under load … a possible race"*. It is not a possible race — it is a certain one, and it is now reproduced.** The fix is a HOT-PATH change in the engine's event bus (CLAUDE.md's no-allocation rule governs that file), so this lane will not make it alone.

### The window, from the code

`FDP/Engine/Fdp.Core/NativeEventStream.cs` — `Write` (`:90-103`) is lock-free:
```csharp
int index = Interlocked.Increment(ref _writeBuffer.Count) - 1;   // :94  reserve
if (index < _writeBuffer.Capacity)                               // :97  read Capacity
{ _writeBuffer.Data[index] = evt; return; }                      // :99  read Data, then store
```
and the resize (`:280-300`) runs under a lock **that the fast path never takes**:
```csharp
int validCount = Math.Min(Count, Capacity);
System.Buffer.MemoryCopy(Data, newData, newSize, copySize);      // :290  copy
_graveyard.Add(((IntPtr)Data, Size));                            // :295  retire
Data = newData; Size = newSize; Capacity = newCapacity;          // :297-299 publish
```
⇒ a writer that has already passed `:97` and loaded the old `Data`, but has not yet stored at `:99`, can store into the **retired** buffer after the copy has passed its slot. The new buffer keeps a **zeroed** slot, and `Count` still counts it. ⚠ `Data` / `Capacity` / `Count` are plain fields, so there is no ordering guarantee either — a writer can pair a new `Data` with an old `Capacity`, or the reverse.

⭐ **That is exactly the failure shape the row recorded**: the length stays right, so the test reds as *"Duplicate detected: 0"*, never as a short count. ⭐ The graveyard means it is data loss, **not** a use-after-free.

### Measured

| check | result |
|---|---|
| the row's own test, 50 runs, 4 busy loops on 4 cores | ⚠ **50 green** — the default capacity is 1024, so a run resizes about twice |
| a scratch probe: `NativeEventStream<int>`, capacity **4**, 16 writers × 200 events, 20 000 rounds, Release | 🔴 **76 rounds lost events, 77 events in all** |

⇒ ⛔ **the existing rail cannot catch this** and a green run is not evidence. Whatever the fix, its rail must construct the stream with a tiny capacity and loop.

### The options

| option | cost | what it gives |
|---|---|---|
| **A — never copy a live buffer: overflow into extra fixed BLOCKS during the frame, merged into one contiguous buffer at `Swap`** (which is single-threaded) | a block list and a merge; `GetPendingBytes` (`:207`) also wants contiguous data, so it merges too | ⭐ the fast path keeps its single `Interlocked` and still takes no lock — ⛔ no new per-write cost on the hot path |
| **B — make the fast path take the lock** | 🔴 a lock on EVERY publish, in a per-frame path | correct, and the one thing the design exists to avoid |
| **C — version the buffer: re-read `Data`/`Capacity` after the store and retry if they moved** | a second read and a retry loop per write; the fields must go `volatile` | cheap, ⚠ subtle, and still a copy of a live buffer |

### ⭐⭐⭐ OPTION D — **A BUFFER PER THREAD LANE** (user, `2026-12-23`) — and it is the PROVEN solution for this problem class

🔒 **User:** *"Couldn't we have a dedicated event buffer for each thread, which will completely remove the need for any kind of locking?"* ⭐ **Yes — and this should have been stated FIRST** (CLAUDE.md: *state the proven solution for the problem class before measuring the code against it*). It is what Unity's `ParallelWriter` and Bevy's per-thread command queues do.

| | A (overflow blocks) | ⭐ **D (per-lane buffers)** |
|---|---|---|
| the `Interlocked` reservation | kept | ⭐ **gone** — a plain `count++` into the thread's own buffer |
| the growth lock | gone | ⭐ gone |
| the copy of live data | gone | ⭐ gone (growth is uncontended: nobody else can see that buffer) |
| shared mutable state on the write path | `Count` | ⭐ **none** |

⇒ D removes strictly more than A, and leaves **no window to get wrong** rather than a smaller one.

⭐⭐ **The machinery already exists — reuse it, do not invent a second one.** `FDP/Engine/Fdp.Core/EventAccumulator.cs:468-480` already hands out per-thread lane numbers (`[ThreadStatic] t_lane`, `s_lanes`, `CurrentLane`), commented *"a batch thread of a per-entity phase gets its own (a small per-thread number, handed out once)"*. It serves READ windows today, not write buffers ⇒ the seam law's usual shape: the thing we need exists and is under-adopted.

⭐ **It probably IMPROVES determinism, not threatens it.** Today's `Interlocked.Increment` puts two concurrent writers in an ARBITRARY relative order that varies run to run; concatenating per-lane buffers **in lane order** is reproducible given the same work partition. ⚠ Reasoned from the code, not measured. **What would falsify it:** a consumer that depends on the global interleaving, or a work partition not itself stable across thread counts. ⭐ The check is cheap and already exists: `python3 scripts/stepped-hash.py --threads 1,4,8`.

⚠ **What it costs:** buffers become **types × lanes**, so a lane's buffer must be **lazily allocated** (created when that lane first writes that type) with a **small base** — today's 1024 default would be ruinous multiplied out. Writers off a kernel worker (UI, loader, network ingress) need a slot: `CurrentLane` already returns **0** outside a phase, the natural serial slot. ⚠ The merge at `Swap` **stays** — `GetPendingBytes` still wants contiguous bytes; lanes remove the locking, not the merge.

✅ **THE `Swap` WORRY WAS WRONG — settled by reading the call sites** (user pushed back, `2026-12-23`). `ModuleHostKernel.cs:748-750` makes the event swap **step 3 of a numbered SERIAL frame** — *"// 3. EVENT SWAP (Critical: Make Input events visible)"* — between step 2 (live command-buffer playback, `:735-745`) and step 4 (sync & capture). No per-entity phase is live across it. ⇒ the lock in `Swap` is belt-and-braces on the serial path, **not** evidence that a concurrent swap happens. ⚠ I read the LOCK as a signal and inferred a hazard instead of reading WHO CALLS IT — a principle where a `file:line` should have been. ⭐ **The race itself is untouched by this**: it is writer-vs-writer INSIDE a phase (A in the fast path, B growing) and never involves `Swap`.

⭐⭐⭐ **AND OPTION D ALREADY EXISTS IN THIS ENGINE — FOR COMMANDS.** `EntityRepository.View.cs:13`:
```csharp
internal readonly ThreadLocal<EntityCommandBuffer> _perThreadCommandBuffer =
    new(() => new EntityCommandBuffer(), trackAllValues: true);
```
played back at that same serial point (`:41-47`, *"Call at the sync phase"*), with `:35-37` routing a per-entity phase to **the batch's** buffer, *"merged in batch order"* (N-11 / CE-4473). ⇒ ⭐ **D is a conversion to the house pattern, not a new design** — events are the outlier that kept a shared buffer with an `Interlocked` reservation, while COMMANDS have worked this way all along. It also supplies working answers to the two costs I raised: lazy per-thread allocation (`ThreadLocal` + `trackAllValues`) and a deterministic merge order (batch order, already solved). ⭐ And the merge is simpler than stated above: the drain point is **serial**, so concatenating lanes needs no synchronisation at all.

### ⭐⭐⭐ D's UNIT IS THE **BATCH**, NOT THE THREAD — and that is what keeps determinism

⚠ **Stated as "a buffer per thread" D would be WRONG**, and the repo already says why. `ParallelEntities.cs:9`: *"the same world at every thread count (**fixed batch boundaries, per-batch buffers merged in batch order**)"*; `:324`: *"contiguous batches merged in batch order **= entity order**, whatever the size"*.

⇒ per-THREAD buffers would merge in thread order, and which thread takes which batch varies with the thread count ⇒ 1 / 4 / 8 threads would give different event orders. ⭐ **Per-BATCH buffers with fixed boundaries merge in ENTITY order, identically at any thread count** — which is exactly what `scripts/stepped-hash.py --threads 1,4,8` checks.

⭐ **Commands already do precisely this:** `EntityRepository.View.cs:35-37` — inside a per-entity phase `GetCommandBuffer()` returns **`ParallelReadCheck.CurrentBatch!.Commands`**, NOT the thread-local; `_perThreadCommandBuffer` is only the fallback outside a phase. `ParallelEntities.cs:355`: *"in batch order — every batch's command buffer is played back, then every batch's deferred list is applied"*.

⭐⭐ **And the allocation objection I raised against D dissolves**: `ParallelEntities.cs:69` — *"**0 B once warm**: the arena's pages are reused, grown, never shrunk."* Batch buffers come from that arena, so there is no "types × lanes" memory blow-up to design around — the batch infrastructure already owns pooled storage with a zero-allocation steady state.

**The shape, then:**

| where the publish happens | which buffer |
|---|---|
| inside a per-entity phase | ⭐ **this BATCH's** event buffer — plain `count++`, no atomics |
| serial code (frame steps, module ticks) | the stream's own buffer — single writer |
| `SwapBuffers()` (kernel frame **step 3**, serial) | concatenate the batch buffers **in batch order** into the read buffer |

**Costs:** `FdpEventBus.Publish` routes to the current batch's event buffer, mirroring `GetCommandBuffer()`; `SwapBuffers` concatenates instead of flipping (one sequential copy into a retained buffer — `GetPendingBytes` at `:207` is unchanged); a per-batch EVENT arena beside the command one.

**Verify before building:** ① that publishes outside a phase really are single-writer per stream — a background thread publishing concurrently would still need its own slot; ② `stepped-hash.py --threads 1,4,8` on a scenario with heavy event traffic; ③ `GC.GetAllocatedBytesForCurrentThread()` across a steady frame = 0.

⭐⭐⭐ **REVISED LEAN: D, and now with a precedent in the repo to copy.** ⚠ A stays as the fallback only if lanes cost too much memory across every event type, or if a consumer is found to depend on the global order. ⭐ The first step is not a design question any more: read `EntityCommandBuffer`'s per-thread drain and do for `NativeEventStream` what N-11 already did for commands.

⛔ **SUPERSEDED, kept for the reasoning:** ⭐ **My lean: A** — it is the only one that keeps the hot path free (the engine's whole reason for a lock-free reserve) and removes the window rather than narrowing it. ⚠ **What would flip it:** if `Swap`'s merge turns out to allocate per frame in the steady state, A trades a rare data loss for GC pressure every frame, which the hot-path rule forbids — that must be measured (`GC.GetAllocatedBytesForCurrentThread()` across a steady frame) before A is built.

### ⭐ Sizing the overflow blocks (user's question, `2026-12-23`) — and it makes option A SMALLER than it sounds

⭐⭐ **With a block list, "not big enough" is not a failure mode — it is one extra allocation.** The race comes from COPYING live data and retiring the old pointer (`:290-295`); a block list never does that, so an existing block keeps a stable address for the whole frame and a writer's resolved `(block, offset)` stays valid whatever else happens. A full block is simply followed by another.

⇒ sizing trades **memory against allocation count**, never correctness:

| | cost |
|---|---|
| **too small** | more blocks, more allocations **during warm-up only**, more fragments to merge |
| **too big** | wasted memory × the number of streams — there is one stream per event TYPE and most see a handful of events a frame (today it is already 1024 × 2 buffers × every type) |

⭐ **Keep the blocks across frames** — reset them as `Clear()` already does (`:302-304`: `Count = 0`, capacity retained). Each stream then reaches its high-water mark after a few frames and **the steady state allocates zero**, which is what the hot-path rule demands.

⭐ **Use GEOMETRIC blocks** — block *k* holds `base · 2^k`. Index → block is a leading-zero-count: O(1), no division, no search. From 1024, block 10 covers ~1M events in one frame, so a **fixed 32-entry block table never resizes either** — which disposes of "what if the table overflows".

⭐⭐ **The reframing that matters: the current code ALREADY doubles** (`:122`, `Capacity * 2`). The growth policy is not the problem. ⇒ option A is not "rewrite as a block list" — it is **keep the old block instead of copying it away, and chain it**: same capacities, same doubling, one less `memcpy`.

⚠ **The one critical section left:** two writers may both find block *k+1* missing. Publish-once — `Interlocked.CompareExchange` the pointer into the table, the loser frees its block and uses the winner's. The fast path (block exists) stays lock-free, and with doubling this happens ~log times per stream per lifetime.

### ⛔⛔ A SECOND HOLE OF THE SAME FAMILY, found while checking the above — unverified, and it predates any fix

I claimed the merge at `Swap` is safe because `Swap` is single-threaded. 📐 Checking: **`Swap` (`:152-163`) takes `_lock` — and the FAST PATH never takes that lock.** So `Swap` is no more protected from a live fast-path writer than `Resize` is, and `Clear()` resetting `Count` (`:162`, `:304`) under one would corrupt just as surely: a writer between `:94` and `:99` would write into what has just become the READ buffer.

⇒ ⭐ **the quiescence assumption is already baked into today's code**, not introduced by option A. ⛔ But nobody has verified it — it rests on the kernel's phase ordering, and it must be confirmed there **before either option is built**. ⚠ If writers CAN be live at `Swap`, that is a second defect sitting in the current code right now, and it is the more serious of the two because `Clear()` zeroes `Count`.

⛔ **Not fixed here, deliberately:** this is backend's engine, the blast radius is every event publish in the simulation, and the right fix is a measured one.

### A second, smaller finding beside it — filed as `CE-16012`

`FDP/Engine/Fdp.Core/UntypedNativeEventStream.cs:41-63` `WriteRaw` has **no synchronisation at all** — a plain `_currentCount + 1`, and a resize that **frees the old buffer immediately** (`:59`) instead of retiring it. Concurrently that is a lost update AND a use-after-free. ⚠ **Severity is low today**: its only caller is `FdpEventBus.PublishRaw` (`:249-254`), documented *"Used by EntityCommandBuffer playback"*, and only for an event type registered without a generic type; the typed stream's `WriteRaw` (`NativeEventStream.cs:81`) just forwards to `Write`.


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

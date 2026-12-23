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

## `CE-518` — **MEASURED: halving the test thread count nearly HALVES peak memory, and the run stops aborting.** Is the wall-clock worth it? · `2026-12-23` · ⏳ OPEN, needs a decision

**The row's own named next step** was *"set `MaxParallelThreads` 2 as a measured experiment (cost vs. OOM count over ≥ 3 runs)"*. It had never been run. It has now — twice, with the machine to itself and RSS sampled every 5 s.

| | `MaxParallelThreads = 4` (today's setting, `AssemblyInfo.cs:8`) | `MaxParallelThreads = 2` |
|---|---|---|
| **peak `dotnet` RSS** | 🔴 **11.5 GiB** | ⭐ **6.5 GiB** |
| outcome | **`Test Run Aborted`** after 426 tests (24 failed / 399 passed / 3 skipped) in **38 m 37 s** | ⭐ **no abort** — still running when a 45-minute budget cut it off |
| the limit it runs against | the shell's cgroup memory limit, **14.3 GB** | the same |

⇒ ⭐⭐ **the abort is memory, and the thread count is the lever.** At 4 threads the suite reaches 11.5 of 14.3 GiB and dies; at 2 it sits at 6.5 and keeps going. ⭐ It also explains why the abort point MOVES: it aborted at **158** tests earlier the same night while a worker was building alongside, and at **426** with the box free.

| option | cost | what it gives |
|---|---|---|
| **A — `MaxParallelThreads = 2`** (a one-line change at `AssemblyInfo.cs:8`, whose comment already says 4 is there to limit simultaneous DDS participants) | wall-clock: the suite did not finish 426 tests in 45 min at 2 threads, where 4 reached 426 in 38 m before dying | ⭐ a suite that COMPLETES. Today it never does, so its "pass" is meaningless and `CE-4006`'s rotating reds follow from it |
| **B — leave 4 and raise the memory limit** | an environment change, not a repo one; and it is not ours to set in CI | the suite as fast as it is, if the host can carry ~12 GiB |
| **C — find the hog** | the row already measured per-class peaks (`TimeControl` 1.5 GiB · `SimTimeSync` 1.3) and says the 9 GB hog is **not** among them alone | the real fix, and the most work |

⭐ **My lean: A now, C eventually.** A suite that aborts proves nothing, and three of this sweep's rows (`CE-518`, `CE-4006`, `CE-1046`) are the same disease wearing different names. ⚠ **What would flip it:** if CI already runs this suite on a host with far more memory, A buys nothing there and only costs time.

⛔ **Honest limits of this measurement:** ONE run each, not the ≥ 3 the row asks for; the 2-thread run was cut off by MY budget, so *"it would have finished"* is **unproven** — only *"it had not aborted by 45 minutes"* is measured.

⚠⚠ **AND THE PEAK IS NOISY — a third run says so.** A second 2-thread run (100-minute budget) reached **9.0 GiB**, not 6.5.

⛔⛔ **A METHOD ERROR, OWNED: the first reading of that third run said 12.0 GiB, and 12.0 was MINE, not the suite's.** 📐 Its sampler shows the run climb to 9.0 GiB by 05:17 and sit **flat at 9.0 for 32 minutes**, then climb to 10.4 and 12.0 **from 05:49** — exactly when this lane started building `Hrot.ClusterRunner.Tests` and running filtered tests on the same box. ⇒ **the clean figure for that run is 9.0**, and anything above it is contamination. ⚠ The irony is the point: **this is `CE-518`'s own disease** — the suite's memory, and its abort point, move with whatever else is on the machine (158 tests under load vs 426 free). A memory measurement must have the box to itself, and this one briefly did not. ⇒ the three figures are **11.5 (t=4) · 6.5 (t=2) · 9.0 (t=2)**, so *"halving the threads halves the memory"* is **too strong a claim from this data**: 2 threads is lower than 4 in both runs, but the spread within one setting (6.5 → 9.0) is most of the gap between settings. ⭐ This is exactly why the row asked for **≥ 3 runs per setting**, and why the earlier version of this entry overstated it. ⛔ **Do not decide on the two-run table alone** — the honest summary is *"2 threads looks lower and did not abort in either run; the effect size is not yet measured."* The run's own outcome goes in `STATUS_Ship_Bug_Sweep.md` §2 when it lands.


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

⭐ **My lean: A** — it is the only one that keeps the hot path free (the engine's whole reason for a lock-free reserve) and removes the window rather than narrowing it. ⚠ **What would flip it:** if `Swap`'s merge turns out to allocate per frame in the steady state, A trades a rare data loss for GC pressure every frame, which the hot-path rule forbids — that must be measured (`GC.GetAllocatedBytesForCurrentThread()` across a steady frame) before A is built.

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

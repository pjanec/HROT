<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 and §4 — what needs you
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Ship_Bug_Sweep.md — the 52 rows
  - STATUS_Ship_Bug_Sweep.md — every row's evidence, and the gate table (§5)
  - DECISIONS_Ship.md — the four questions that need a decision
-->
# NOTE ship → coordinator — the old-bug sweep: **all 52 rows measured**

Every row was re-tested on the merged tree before anything was concluded (rule ③), every claim was pushed as it was made, and the gate table is `STATUS_Ship_Bug_Sweep.md` §5: **417 tests, 0 failed, 10 suites, after re-merging all nine lanes; full solution build 0 errors.**

## 1. The shape of it

| disposition | n |
|---|---|
| ✅ CLOSED — the row's own rail passes now, with the evidence | 11 |
| 🔧 FIXED — 15 commits, each red-proved | **14** |
| ❌ STILL VALID — reproduced | **5** |
| ✏ RE-DESCRIBED — the row's own account of itself was wrong | 9 |
| ⏭ SKIPPED — decision, or blocked by a named dependency / lane | 8 |
| ⚠ NOT REPRODUCIBLE on this VM — needs SUMO, an imported terrain, a display, a split cluster or Windows | 5 |

⚠ **UPDATED `2026-12-23` ~03:00:** the sweep carried on past the queue and four more rows were fixed — `CE-11118` and half of `CE-4772` (the composition goldens and the probe), `CE-3476` and `CE-3489`. The five still valid are `CE-518` · `CE-4006` · `CE-1046` (one test-infrastructure cluster), `CE-6550` (other lanes' rails) and `CE-5038` (terrain's two producers) — all written up for their owners. Three more ids were allocated: `CE-16015` · `CE-16016` · `CE-16017`.

⭐ **Nearly 40 % of the queue (21 of 52) did not need code**: 11 were already fixed, and 9 described themselves wrongly. That is the dividend of rule ③, and it is why the rows were old.

## 2. The two findings worth your attention

🔴 **`CE-2061` is a REAL event-loss race**, not the *"possible race seen once"* the row said. `NativeEventStream.Write` reserves lock-free and reads `Capacity`/`Data` outside the resize lock, so a writer can store into the **retired** buffer while the new one keeps a zeroed slot — the row's own *"Duplicate detected: 0"* shape. ⛔ **Its test is 50/50 GREEN under load** (the default capacity resizes ~twice a run); a probe at capacity 4 lost events in **76 of 20 000 rounds**. ⇒ the rail cannot catch it and its green proves nothing. The fix is a hot-path change in backend's engine, so it is a question, not a commit: `DECISIONS_Ship.md`, three options and a lean.

⭐ **Seven of the fourteen fixes were the TEST (or the CHECKER) being wrong, not the code** — and every time the owning design had already ruled: the motorcycle grew a pannier (CE-4621 IM-2); a warhead census was five entries short and stopped at the first mismatch; a bow is silent to the AI **by a user ruling** (BW-9 / R-3100); `FootstepEvent` is the one Muscle-local event in its family (DD-3); a wire type had no row in the protocol document; a test authored a bare network id where S8 says files carry none (CE-3476); a test looked for a recording at a root CE-3731 had moved it off (CE-3489). ⭐ **And one was the CHECKER itself**: `WorldBoundaryProbe` could not resolve a call in a generic class, **swallowed the throw**, and reported 12 fields as unclassified that plainly are not (CE-4772) — the silent-default shape, and the reason that rail sat red and unread. ⚠ Worth saying out loud because it is a cheap class of red to keep producing, and because a green from a blind rail is worse than a red.

## 3. Ids allocated — 5 new rows, every one found while working another

`CE-16009` a block element's unknown wall material silently becomes a hedge · `CE-16010` five ReplayBrowser Federation rails red **run alone** (`TransientMasterBuilder` is the binary merge's oracle, so `BinaryMergerTests.Oracle_` goes with it) · `CE-16011` the NED wire documents **and their two checkers** were behind the wire — ✅ fixed · `CE-16012` `UntypedNativeEventStream.WriteRaw` is unsynchronised and frees the old buffer · `CE-16013` the ordered blade cut raises no `ContactBreachEvent`, so a dozer cutting a wall under orders makes no crash, no dust and no AI hears it · `CE-16014` the tracking sampler stays silent after sim time goes back · `CE-16015` **eight systems hold entities and forget nothing at a world boundary** (`R-1050`'s family — a fourth rail nobody had said was red) · `CE-16016` a bare network id in behaviour params loads silently where the same in `HoldUnit` throws S8 · `CE-16017` `CityBattleSkeletonTests` leaves a staged `ScenarioHeader` behind and the next test on that root records nothing.
⭐ And **`HN-015` is closed** — an August row whose tripwire had been firing unnoticed; measured, inverted as its own header instructed, closed.

## 4. ⭐ What needs YOU

### Four decisions — `DECISIONS_Ship.md`
| row | the question | my lean |
|---|---|---|
| **`CE-2061`** | how should `NativeEventStream` grow without losing events? | overflow into extra blocks, merged at the single-threaded `Swap`, so the fast path keeps its one `Interlocked` — ⚠ measure the merge's per-frame allocation first |
| **`CE-3509`** | the test-only component-id range (500–511) is FULL and the mask is 512 bits | release one parked block of four; growing the mask is right eventually and wrong for this row |
| **`CE-9011`** | where should a junction's node sit in an imported road graph? | one node per connecting lane end, joined inside the junction |
| **`CE-4018`** | the SUMO blob bandwidth — the tool half is closed and published | measure it first; from the row's own run it is ≈ 240 KB/s and probably closeable |

### One cluster that is six rows and probably one problem
**`CE-518` · `CE-4006` · `CE-1046` · `CE-1980` · `CE-3476` · `CE-3489`.** 📐 Measured here: the ClusterRunner integration suite **aborted at 158 of ~320 with the machine to itself** (one of its 7 reds being the *worlds-not-released* rail — the OOM story pointing at itself), and `Hrot.SimHost.Tests` **timed out at 45 minutes**; `LoadPhaseChainTests` is **63/0 filtered and red in the full run**. ⇒ worth ONE owner and one investigation, not six rows drifting on. ⛔ The ship lane had no mandate on test infrastructure.

### Seven rows this VM cannot settle
`CE-5020` · `CE-5021` · `CE-5055` (SUMO / an imported terrain) · `CE-3550` · `CE-3551` (a split cluster under load) · `CE-9006` (SUMO) · `CE-4853` (a Windows host — chased by `NOTE_Ship_To_UnrealIg_Verify_Frame_Five_Logs.md`). Each says in §2 exactly what host would answer it.

### Two notes sent to other lanes
`NOTE_Ship_To_Terrain_Blade_Cut_Is_Silent.md` (CE-16013) · `NOTE_Ship_To_Ui_Window_Rows_Fail_By_Construction.md` (CE-6542).

## 5. One rule that paid, and one that did not fire

⭐ **Rule ③ ("is it still valid?") was the whole value of this handoff** — 21 of 52 rows needed no code at all.
⚠ **The claim-first rule (②) cost nothing and proved nothing here**: no other lane touched any of the 52. Worth keeping for the shape, but the real collision risk was in the tracker's ID-BLOCK line, which conflicted on four separate merges tonight — a one-line header that every lane edits. That is a `R-148`-shaped problem if you ever want to solve it.

<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 START HERE — what is in flight and what blocks it
stale-below: nothing yet; §4 is a log and is not instructions
related-designs:
  - docs/blueprints/batches/STATUS_Tutorial_Queue.md — the per-row queue state (the detail behind §2)
  - docs/presentation/PLAN_Tutorials.md — §1 what "done" means for a tutorial row
  - docs/DESIGN_Simulated_User_Input.md — ⭐⭐ the walk's hard-won traps; READ IT BEFORE ANY WALK
  - docs/blueprints/batches/DECISIONS_Tutorial.md — questions put to the user (D-2 open)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md — the current batch
-->
# RESUME — tutorial lane

⭐ **Branch `tutorial`. Tree clean, everything pushed.** ⭐ Refreshed `2026-12-26` against `origin/*` — ⚠ **one blocker CLEARED overnight (T28), see §2.**
▶️ **RESUMED by the user `2026-12-26`** (*"continue with the tutorials"*). History: paused `2026-12-25` (*"Pause when you finish current tutorial"*, then *"pause hourly wakeup"*).
⭐ **The hourly self-wake-up is `trig_01BFBRLMbd41HuXapVebfwyr`** (`tutorial self-wake-up`, :23, into this session; user `2026-12-26`: *"please create hourly wakeup as other lanes have"*). The old one no longer exists.

## 1 · ⭐⭐⭐ START HERE — nothing waits on the user

| # | what | who |
|---|---|---|
| **①** | ✅ **The five owed rails are built and proven** (`2026-12-26`, `STATUS_Tutorial_Queue.md`) | — |
| **②** | ✅ **D-2 decided: A** (user `2026-12-26`) — CE-18047 (fire-team rows) built, CE-18048 (the *Fire team* field) next; then **T8a A1** can be walked | **me** |
| **③** | ⭐ ~~T34's walk~~ ✅ **DONE `2026-12-26`**, key 14 / 14. **BATCH 4 IS WALKED** (T34–T37, keys 14 · 12 · 11 · 8) and **T26** too (7 / 7). ✅ also done `2026-12-26`: **T8a** (8 / 8), **T34's battery scene** (6 / 6), **T28 Sea drones** (10 / 10). ✅ **Batch 5** `2026-12-26`: T42 (14 / 14), T43 (16 / 16), T44 (17 / 17), T45 (11 / 11). **NOW:** T10b's key (`tut-10b-heavy-drop-raid`, authored whole), then the smoke set ONCE (R-4443) and the batch 5 report, then **batch 6** — T50 (CE-13220) … T54 (CE-13224), [handoff](batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md). ⛔ R-4445: no FPV, bomber or swarm work. ⚠ Keep the walk's editor CLOSED while building or running a key. ⚠ `HROT_HIDDEN_WINDOW=0 python3 scripts/ui_walk.py launch` gives a window `import` can picture. ⚠ Check a place lies ON the terrain (`GET /terrain/levels`; `basic-desert` 0 … 600). ⚠ Never commit while a red-proof runs. | **me** |
| **④** | ⭐ **BATCH 6 IS WALKED** `2026-12-26`: T50 (22 / 22) · T51 (12 / 12, 5 / 5) · T52 (8 / 8, 8 / 8) · T53 (8 / 8, 9 / 9) · T54 (14 / 14, 5 / 5). Report: `batches/REPORT_Tutorial_Batch_6.md`; smoke 77 / 77. ⭐ **BATCH 7 IS WALKED** `2026-12-27`: T60–T64, 11 keys; report `batches/REPORT_Tutorial_Batch_7.md`; smoke 77 / 77. ⭐ **BATCH 8 IS WALKED** `2026-12-27`: T70–T74, 19 keys; report `batches/REPORT_Tutorial_Batch_8.md`; smoke 77 / 77. **NOW: batch 9** (T84–T88, `batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_9.md`) — T84–T87 done; T88: scene one done (6 / 6), next scene two `tut-88b` (a rule brings in `forces/red-qrf` and orders it, model `test-macro-insert-order`, walk of the Rules window as T21), then an HSM scene if its red model allows, then `--smoke` once and `REPORT_Tutorial_Batch_9.md` |

⭐ **The CE-18034 rail's content is fully specified** in `STATUS_Tutorial_Queue.md` §1b — it can be written without re-deriving it.

## 2 · Where the queue stands

| | |
|---|---|
| ✅ **walked** | **M2** · **T10** · **T11** · **T10b** · **T16** · **T26** *(4/4 models)* · **T27** *(3 models, 62 rows, loop profile built)* |
| ✅ **T34 The drone pilot** (CE-13202) | done `2026-12-26`; only the battery take waits (drone's red model row) |
| ✅ **T35 · T36 · T37** | done `2026-12-26`; open rows from them: CE-18044 (an aircraft's Strike shows artillery fields, mine) · CE-18045 (backend) · CE-18046 (behaviors) |
| ⭐⭐ **T28 Sea drones (CE-13196) — UNBLOCKED `2026-12-26`** | ⛔ it was blocked on CE-13187 *(the unreal-ig types)*; that is now **BUILT** and the types are registered: 📐 **`Usv_MaguraV5 = 144` · `Usv_MaguraV3 = 145` · `Usv_SeaBaby = 146`** (`Hrot.Core/MapDefinitions/TkbEntityTypes.cs:109-111`). ⚠ **It still has NO model scenarios** — per the batch-3 handoff I write its first with ship lane's review, so it is the one row needing a design conversation before a walk |
| ⏸ **blocked elsewhere** | **T8a A5** — behaviors CE-18027 (`FollowRoute` never reports done) · **T3 re-walk** — behaviors CE-4992 |
| 📮 **notes sent, no reply needed** | drone *(T34's battery row + two stale goldens)* · backend *(AAV7 — ✅ resolved, it was my stale tree)* |

## 3 · ⛔⛔ The four traps every walk now depends on — **in `DESIGN_Simulated_User_Input.md`**

| | |
|---|---|
| ⭐⭐⭐ **`rect2D` is `[minX, minY, maxX, maxY]`** *(`DebugApiService.View.cs:40`)* | ⛔ **NOT `[x,y,w,h]`** — I read it wrong for most of this programme; it judged correct views wrong and the pose loop gave up silently. ⭐ **An empty map menu after a right-click is the real "the click landed nowhere" signal** — no arithmetic |
| ⭐⭐⭐ **the TKB-type rule, 4 steps** | model's `TkbType` → `GET /tkb/types/{t}` → **confirm the name is in the picker's `listed`** → verify the placed entity's type. ⚠ 2002's name `InfantrySoldier` is **not** a picker label; 642/407 are verbatim |
| ⭐⭐ **never trust the picker's top hit** | 5 wrong matches caught by the `chosenName` guard, incl. `HMMWV` → **`HMMWV (drone jammer)`** and `Recon` → a **Scenario Macro** |
| ⭐⭐ **a number field INSERTS** | `Ctrl+A` before typing (`400` into `0.000` gives `0.400`) |

## 4 · ⚠ The habit this lane keeps needing — **a log, not instructions**

⭐⭐⭐ **Four times on `2026-12-25` I was about to report an editor defect and the cause was MY OWN HARNESS**: CE-18030 *(“the editor publishes no panels”)*, CE-18035 *(twice)*, CE-18036 *(filed P1, really a walker limit)*, and T34 *(“the picker cannot place a device”)*.
⇒ ⭐ **the one that went right is the model: I declined to file T34's until a probe settled it, and the probe proved the product fine.**
⭐⭐ **And before noting a red to another lane, say which of THEIR commits the tree holds** — 📌 the AAV7 swim was my stale tree *(backend answered in one line)*; T34's battery row survived merging **236** drone commits, which is what makes that report worth reading.

## 5 · ⭐ Suggested order when work resumes

| | |
|---|---|
| **①** | ✅ the five rails — done |
| **②** | ⭐ **CE-18044**, then **T10b**'s manifest and task chain |
| **③** | ✅ batch 4 — done |
| **④** | ⭐⭐ **T28** — now unblocked, but it needs its **first model scenarios written with ship lane**, so start it with that conversation, not with a walk |

⚠ **Checked `2026-12-26`:** no new `HANDOFF_*`/`STEER_*`/`NOTE_*` addressed to `tutorial`, and no new `DECIDED:` in `DECISIONS_Tutorial.md` — **D-2 is still open.**


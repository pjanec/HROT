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

## 1 · ⭐⭐⭐ START HERE — batch 10 is WALKED; three gaps of mine are next

⭐ **This session took the lane over `2026-12-27`** (user: *"the other session is on hold, you now take the job"*). Batches 4–9 were walked by
that session; **I walked batch 10** — report: `batches/REPORT_Tutorial_Batch_10.md`. ⭐ Hourly wake-up ON (`trig_01TqUFTuQnjwZ26s1o8du1hp`, :23).

| # | what | state |
|---|---|---|
| **①** | **T93 · T94 · T95 (attacker half) · T97** walked; models **4/4 · 4/4** for T96 and T97; **SMOKE 75/75** | ✅ |
| **②** | ⛔ **CE-18102** — the editor cannot place an **aggregate unit** (374 picker entries, none; no toggle on the form). **T96's walk is blocked by it.** ⭐⭐ **First step: make the Components view's borrowed panel PUBLISH** — ⚠ `CE-18031` was **NOT a bug** (closed `2026-12-27`: `GET /panels` answers 85 registered / 5 captured; my probe read the object as a list). ⭐ The narrower truth: `entity-inspector` is **registered but never captured**, because the view borrows the panel *without its window*, so it never draws. 📐 Measured `2026-12-27`: the Components view is empty **by design** (it BORROWS that panel — `ScenarioComponentsView.cs:8-46`), and `GET /panels/entity-inspector` returns an **empty model** — because the panel is **registered but never CAPTURED** (it is not among the 5 that drew this frame; `focus` → *"No registered window"*). ⭐⭐ **The data already exists** — `EntityInspectorPanelViewModel.SelectedComponentTypeNames` (`EntityInspectorPanel.cs:50`) ⇒ nothing to add to the view-model, the panel just needs capturing | **mine** |
| **③** | ⛔ **CE-18103** — a **map pick returns the surface** (`z 2`) where the model authors the storey (`z −3.8`) ⇒ a man cannot be ordered underground by clicking. ⚠ Check a 3-D pick from INSIDE the post before designing; it would flip the lean | **mine** |
| **④** | ⛔ **CE-18101** — the **static-obstacle bake reports no progress**: 30401 ms against a 30 s stall guard ⇒ `platoon-attack` VOID by 0.4 s even warm. ⭐ `CE-11038` is the precedent | **mine** |
| **⑤** | ⏸ T95's **defender half** and T94's two reds — with **behaviors**, both reported after verifying my tree is level with theirs | theirs |
| **⑥** | then: **CE-18048** (*Fire team* field) → **T8a A1** · **T28** Sea drones *(first models, with ship lane)* · **CE-18092** | **mine** |

⚠ **A second tutorial session exists and is ON HOLD** — check `origin/tutorial` before starting a row.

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


<!--STATUS
state: LIVE · updated: 2026-12-23 · current-answer: §1
related-designs:
  - ../../presentation/PLAN_Tutorials.md — OWNS the queues, the outlines (§3) and what "done" means (§1)
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Queue_B.md — the dispatch this queue follows (frozen at `6766bf1445`)
  - ../../DESIGN_Simulated_User_Input.md — OWNS the `/ui/input` routes the walk is driven with
-->
# STATUS — tutorial lane, queue B of PLAN_Tutorials (T8a · M2 · T10 · T11)

Lane `tutorial`, branch `tutorial`, id blocks **`CE-18000`–`CE-18999`** and **`R-18000`–`R-18999`**.
Scope FROZEN at `6766bf1445` on `coordinator` (handoff rule); later documents are FYI only.

## 0. ⭐⭐ What this lane is FOR — the walk is a UI-gap hunt *(user, `2026-12-23`, R-18000)*

> 🔒 **User, verbatim:** *"The goal of the tutorial is not just to create the tutorial, but to identify missing places in the UI and in the
> editor, and missing functionality, allowing the user to edit the stuff in a user-friendly way. So it's your task to design a proper solution
> and implement it if you find something like that."* · *"please set up an hourly wake up like the other lanes are having for checking the
> states of the other lanes, so you do not accidentally duplicate the work of some other lane if they work on something from the editor and UI
> areas."*

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **a gap found on a walk is DESIGNED and BUILT by this lane** — not only filed | ⛔ this SUPERSEDES the handoff's *"Do not fix editor code yourself"* for this lane (the user's words above). The handoff's other fences stand: UI-only walking, no scenario-file edits while building, no screenshots in git |
| ⭐⭐ **a gap still gets its tracker row first** (`CE-18000`…, P1/P2/P3, owner named) **before any code** | ⭐ so `ui` can see it coming; a NOTE to `ui` for anything this lane does NOT take |
| ⭐⭐⭐ **no duplicate work with `ui`** — the HOURLY LANE CHECK (`trig_01TqUFTuQnjwZ26s1o8du1hp`, :23 past the hour, into this lane's own session) fetches every lane and drops any row `ui` has already started | ⛔ a firing never touches hooks, settings, permissions or scheduled tasks |
| ⭐⭐ **a UI change follows the normal obligations** — design + UML before building (CLAUDE.md), an SVG mockup for anything visual (R-4138/R-4143), the fidelity check by the builder (R-4146), rails red-proved, the as-built folded back (obligation ⑤) | ⛔ a one-off patch with no design is not a *"proper solution"* |

## 1. Now

**B1 — T8a The APC drop-off** (CE-13171, answer key `tut-8a-apc-dropoff`) — 🔨 STARTED `2026-12-23` at `152eae0f`
(branch created from `coordinator` `b3a489f2`, merged `coordinator` `152eae0f`).
⭐ Step 1 (the walk's tooling) — the editor runs headless on 8121; `scenario.new` opens the picker. Three gaps found, **two BUILT**: CE-18000 (a miss names the open windows) and CE-18002 (the picker publishes itself as a panel). ⏳ CE-18003 (a row's activate path) is what still blocks clicking a row; CE-18001 (a UI screenshot) stays P3.
⭐ **`2026-12-23`: the scenario is CREATED through the UI (CE-18005)** — but a second run cannot re-open it: **CE-18007** blocks selecting a row in the *Open Asset* picker. ⭐ The walk harness is `/tmp/claude-0/s/102689367994/scratchpad/walk-setup.sh` (launch + build the scenario, all through `/ui/input`; it reads every coordinate from the panels, never a hard-coded pixel). Next per PLAN §3.5: measure the four editor questions — where *Put aboard* lives · whether the route offers
*Hold: Unload* · how the squad's order after the ride is given · whether the carrier can be told to withdraw after the drop.

## 1c. T8a — the walk so far *(`2026-12-23`, UI only)*

| step | how | result |
|---|---|---|
| new scenario on `demo-city` | *New Scenario* → chevron → `demo-city` → OK → name → Create | ✅ `scenario: tut-8a-apc-dropoff · perspective: Scenario` |
| ⚠ **a lesson for the takes** | the status read `None` for seconds AFTER Create | the terrain load is slow enough that a person sees it; ⛔ an early poll reads "nothing happened" — I made exactly that mistake and said so |
| aim the camera | `{"mapView":{"lookAt":[652,120],…}}` | ⛔ refused in 2-D (*"a mapView pose needs the 3-D map"*) ⇒ `{"mapView":"3d"}` first, then the pose. ⭐ ui's CE-6585 refusals are precise enough to steer by |
| right-click the open street, **3-D** | `{"mapClick":{"at":[652,120],"button":"right"}}` | ⛔ **no menu at all** |
| right-click the open street, **2-D** | the same | only **Measurement Tool** |
| right-click a building edge, 2-D | at (640,120) and (665,120) | ⭐ the UNIT menu: Rotate · Copy · Paste · Duplicate · *Add rule about this unit…* · ⭐⭐ **Embark…** · Center View · Follow · Select · Properties… · Save selection as macro… · Copy plan · Paste plan · Delete |

⭐⭐ **Lead for editor question ① (*where does Put aboard live?*): the map's right-click menu carries `Embark…`.** ⚠ **Not yet an answer** — it was measured on a TERRAIN object (the entity at that point has `TerrainObjectKey` / `DoorState` / `ScenarioIgnoreTag`), not on a carrier or a squad, and **every item read `enabled: true` on it**, `Embark…` included. ⛔ Two things to settle before this goes in a tutorial: whether `Embark…` is offered on the SQUAD or on the CARRIER, and whether a terrain door should really offer *Embark…*, *Rotate* and *Add rule about this unit…* at all (a candidate defect, ⛔ not filed until measured on a real unit).

## 1e. ⭐ WHERE I AM — read this first on a resume *(`2026-12-24` evening)*

| row | state |
|---|---|
| **B1 T8a** | ⏸ **4/6 — both red rows are now OTHER LANES'.** A1: *Put aboard…* boards ONE MAN (the map pick never hands drone's unit-arm a unit — measured 2→3, not 2→6; NOTE sent). A5: **CE-18027** — `FollowRoute` never reports done, so the withdrawal never starts (NOTE sent to behaviors). ⛔ Nothing left here that I can fix |
| **B2 M2** | ✅ **DONE** — walked UI-only, key **5/5** (`20261224-163607`). The failing row became the lesson: with the fibre share at 0 the post's own recon flies into the jammer's 400 m bubble and comes down 389 m short |
| **B3 T10** | ⭐ **IN PROGRESS** — models checked: `ua-air-assault` ✅ · `ua-airborne-drop` ✅ (the stick assembles) · ⚠ **`ab-c130-heavy-drop-raid` failed to load for me** (*"made no progress for 30 s"*) — ⭐ **coordinator's handoff explains it and I should have asked before reporting it as a failing model: its terrain `airfield` IMPORTS ON FIRST USE on a cold VM and the verify gives up at 30 s.** ⇒ warm it (open the scenario in the editor once) before trusting a red. Being warmed and re-run now. ⚠ Its build needs **a route with `Hold: Unload`** (the model's insertion route has exactly that) ⇒ **blocked by CE-18019 until CE-18029 is verified** |
| ✅ **CE-18029 / CE-18019 FIXED** | **the real cause: the raw-input arm sent a `DragUpdate` on ANY pointer move — no button held, no capture test** — so moving the pointer across the Waypoint Editor dragged the waypoint under it. ⭐ Fixed by requiring a held button. Verified on the real gestures: `Hold: Unload` leaves the waypoint at (652,200) ✅ · a map drag still moves it to (700,230) ✅. ⇒ **T8a's and T10's *Hold* steps are UNBLOCKED** |
| ✅ **CE-18030 was MY OWN MESS** | the "dead editor" was a **modal the harness left open** — ImGui captured the mouse everywhere, so every map right-click was refused. ⭐ Use **`/tmp/claude-0/s/102689367994/scratchpad/launch-plain.sh`**: it loads with `POST /scenario/load/edit` and never opens the picker. ⚠ Remnant: `GET /panels` lists nothing while panels answer by id (**CE-18031**, P3) |
| ⏳ **CE-18029** | **the CE-18019 fix is BUILT AND UNVERIFIED.** ⛔ Do not trust it: I never saw a waypoint stay put. ⭐ **Cannot be verified until CE-18030 is fixed** — then: relaunch, reach the Waypoint Editor, set a Hold, check the position is unchanged — **and** check a map drag crossing a panel still works (the regression the fix could cause) |
| **B3b T10b** | 📋 **NEW, from coordinator** (`99276efdb4`) — *The heavy-drop raid* (CE-13184): a C-130 with two HMMWVs in its hold and a nine-man stick; the drop order, then the stick frees the vehicles, mounts, drives and clears a house. ⭐ Right AFTER T10 |
| **B4 T11** | 📋 unblocked by backend; after B3b |
| reserve **T16** | 📋 after T11 (coordinator's handoff) |

⭐⭐⭐ **DRIVING THE ROUTE EDITOR — the order matters and cost me an hour:** ① `POST /selection {"entity": <route>}` — ⛔ **the body key is `entity`, not `entityIds`**; ② only THEN does `POST /ui/map/menu {"unit": <route>}` offer **`Edit Route`** (unselected, the route's menu does not open at all); ③ `POST /ui/map/menu/choose {"item":"Edit Route"}`; ④ `mapClick` the waypoint ⇒ the panel publishes `hasSelection: true`, `selectedVertexIndex`, and `##speed` `##kind` `##height` `##hold`.
⛔⛔ **AND: `POST /ui/map/menu` takes `{unit: networkId}` — `GET /ui/map/menu` is what LISTS the items.** 📌 I passed `{at:[x,y,0]}`, got HTTP 400, and my one-liner printed `items: []` — I read that as *"the menu is empty"* **three times** and nearly filed it as a product bug. ⭐⭐ **Print the `error` field; never let a failed call render as an empty collection.**

⭐⭐⭐ **WHEN TWO HYPOTHESES HAVE FAILED, INSTRUMENT — do not reason a third.** 📌 CE-18029 cost ~2 h and three wrong fixes (a press-time capture flag · the previous frame's capture · a geometric `PanelOver` test). ⭐ **One `Console.WriteLine` on both candidate paths found it in one run**: two `OnDragUpdate … capture=True` with **no release through the block I had guarded** ⇒ I had been fixing the wrong arm the whole time.
⚠ **And beware a guard that is ALWAYS TRUE here:** `WantCaptureMouse` reads **true everywhere** on this editor (the hovered window over the map is not the dock-space host) ⇒ any `!isMouseCaptured` guard silently blocks everything, and a test that "passes" because nothing works at all looks exactly like a fix.

⚠⚠ **FOUR WRONG CAUSES I PUBLISHED TODAY, both corrected — read before diagnosing anything:**
① *"the carrier's buffer holds the SQUAD entity"* — it held the squad's **Leader**; I never resolved the guid (drone caught it).
② *"T8a's plan stalls because no *then* was authored"* — an empty condition **is** *when done* (`ResolveTrigger`, CE-4298); the plan
stalls because the BEHAVIOUR never finishes. ③ *"the editor publishes no panels, nothing can be driven"* (P1) — it was a **modal my own
harness left open**, and panels answered by id the whole time. ④ *"CE-18029 verified"* — I had tested a control that opens no popup,
not the gesture in the bug report; the bug was live and I had to reopen it. ⇒ ⭐ **read the code that RESOLVES a thing before publishing a cause for it.**

⚠ **Harness state cost most of this stretch and is worth knowing:** the editor loads `tut-8a-apc-dropoff` from the **repo's `scenarios/`**, not only `data/` — clearing the data copies gives an EMPTY scenario and then *"No editor-command dispatcher is reachable"*. ⭐ Restore `data/shared/scenarios/tut-8a-apc-dropoff` from the committed copy before relaunching. ⭐⭐ **And do NOT drive the load through the picker as the harness does** — ⛔ it reported *"scenario: None"* and left the cluster Idle on the **Start** perspective (where a perspective switch is refused: *"'Scenario' cannot be selected until a scenario or recording is open"*). ⭐ **`POST /scenario/load/edit {"name":…}` loads it in one call**, then `POST /perspective {"name":"Scenario"}` — ⚠ the body key is `name`, not `perspective`. ⚠ After a relaunch the editor can come up with entities loaded but **no panels published** — nothing can be driven then; relaunch again.

⭐ **A pattern worth one build, not three:** a kit **combo** cannot be set by a walker — `ImGui.Combo` draws its popup internally so the
items have no rectangles, and the keyboard does not commit. Hit on the Hold combo, the Add-task popup and the *then* combo. ⭐ CE-18016
already proved the fix (`BeginCombo`/`Selectable` + per-item rects) on one of them.

## 1a. Lane checks (the hourly firing, `trig_01TqUFTuQnjwZ26s1o8du1hp`)

| when | what it found | what I did |
|---|---|---|
| `2026-12-23` 15:23 | ⭐ **`ui` is in my area**: CE-6585 *(world point + camera pose over `/ui/input`)* DONE today while walking M1 — it touches `DebugApiService.UiInput.cs` and `DebugApiRouteDocs.cs`, the same surface as my CE-18000. Their new rows CE-6585…CE-6593 are M1 walk findings; ⛔ **none is about listing ImGui windows**, so CE-18000 / CE-18001 are not duplicates | merged `ui` *(CE-6585's `mapClick` / `mapDrag` / `mapView` help my own walk)*; wrote [NOTE_Tutorial_To_Ui_Dialog_Window_Naming.md](NOTE_Tutorial_To_Ui_Dialog_Window_Naming.md) claiming both rows so ui does not build them too, and chose the fix that lands OUTSIDE their files |
| `2026-12-23` 17:23 | ⭐ **no collision**: none of my five touched files (`ImGuiElements`, `PickerWindow`, `PickerRegistry`, `EntityAuthoring`, `WindowManager`) is touched by any lane; no new NOTE / STEER addressed to `tutorial` (the handoff file propagating through other lanes' merges is my own, byte-identical). ⭐ **coordinator has folded R-18000 into PLAN_Tutorials** (§1 ③ and §2b now say this lane designs and builds the gaps it finds), and its header says **T11's blockers are built** ⇒ B4 may be unblocked — to re-check when B1 closes | deferred the merge of `coordinator` (101 ahead) and `ui` (13) until the base-commit comparison finishes: merging now would change the tree under a measurement in flight |

## 1b. Gates — CE-18000 + CE-18002 (the walk's tooling)

| gate | command | result |
|---|---|---|
| T-1 the features' own suites | `dotnet test Hrot.Presentation.Tests --no-build --filter ImGuiElementsTests\|EntityAuthoringPackTests\|OneWindowPerProcessTests` | ✅ **23 / 23** (after the thread-safety lock) |
| 🔴 red-proof CE-18000 | drop `AddWindowNameSource` from `EntityAuthoring.CreatePickers`, 0-error build | ✅ **1 failed / 7 passed** — exactly the by-construction rail |
| 🔴 red-proof CE-18002 | drop `FrameObserver =` from the same factory, 0-error build | ✅ **1 failed / 9 passed** — exactly that rail |
| ⚠ mutation hygiene | both mutants restored with `touch` + rebuild, re-verified | ✅ 22 / 22, then 23 / 23 |
| T1 whole touched project | `dotnet test Hrot.Presentation.Tests --no-build` | ⚠ **16 failed / 2492 passed / 12 skipped** |
| ⭐ base comparison (`2ff6b112`, clean worktree, full build) | the same suite | ⚠ **16 failed / 2771 passed / 7 skipped** — ⭐ **15 failures IDENTICAL**; the two that differed (`TheBuildingDamagePlanTests…DrawsADitchAsADugBand`, `MenuOrdersTests.CE6500_LayBridge`) were re-run ALONE on both trees and **both fail on both** ⇒ ⛔ **all 16 are PRE-EXISTING, none is this lane's** |
| ⚠ why the totals differ (2520 vs 2794) | — | a lost test host truncated one run; that truncation — not a behaviour change — is what made two rows look lane-specific. ⛔ Stated rather than smoothed over: a full-suite count from this project is not comparable run-to-run |
| ⚠ not run | `--mode editor` end-to-end, the scenario suite | the change is editor-observability only; the live proof is in the CE-18000 / CE-18002 rows |

## 1d. ⭐ Running UNATTENDED from `2026-12-23` 21:10 (R-18001)

🔒 User: *"ok go ahead autonomously overnight"*. Under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md): commit + push after every row,
this file rewritten at every push, long runs in the background, the hourly **self-wake-up** (`trig_01TqUFTuQnjwZ26s1o8du1hp`, :23) resumes after a
rate-limit stop. ⛔ A row needing a human decision is SKIPPED into [DECISIONS_Tutorial.md](DECISIONS_Tutorial.md), never guessed, never waited on.
⭐ A gap the walk finds is MINE to design and build — editor, simulation or behaviour alike (R-4436) — ⛔ unless its owning lane has started it.

## 2. The queue

| order | tutorial | tracker | state |
|---|---|---|---|
| B1 | T8a The APC drop-off | CE-13171 | 🔨 started `2026-12-23` |
| B2 | M2 The drone kill chain | CE-13172 | 📋 |
| B3 | T10 Air assault and the drop | CE-13173 | 📋 |
| B4 | T11 From the sea | CE-13174 | ⏸ waits on backend CE-3737, CE-3739 |
| then | T3 re-walk | CE-13175 | ⏸ waits on behaviors CE-4992 |

## 3. Findings

*(none yet — each takes an id from `CE-18000`…, with its priority and the owning lane, plus a NOTE to that lane)*

| id | P | owner | what |
|---|---|---|---|
| CE-18000 | P2 | tutorial (this lane, R-18000) | ✅ BUILT `308fb8bd` — a dialog cannot be found by name: `/ui/imgui/*` addresses a window by its full ImGui name (`New Scenario##picker`), nothing lists the open windows, and `/panels` holds no picker. Lean: instrument the picker as a panel. Design amendment owed to `DESIGN_Simulated_User_Input.md` §7.2 (*"no listing (the caller knows the path)"*) |
| CE-18001 | P3 | tutorial (this lane) | no route shows the editor UI as a picture — `/film/capture` is the 3-D scene only, no panels or HUD. The frame rails already screenshot the window, so the capability exists and the HTTP surface lacks it. After CE-18000 |
| CE-18002 | P2 | tutorial | ✅ BUILT `3932b367` — the open picker publishes itself as the panel `asset_picker` (window name, title, tree rows, listed count). A walker can READ a dialog |
| CE-18003 | P2 | tutorial | ✅ BUILT `4c97e4d0` — a row's DISPLAY LABEL is not its widget id (an entry is `Selectable("##sel")` inside `PushID(entry.Id)`; a folder is keyed by its full path) ⇒ a walker can read the rows but cannot click one. Lean: publish each row's ACTIVATE PATH |
| CE-18004 | P2 | tutorial | ✅ BUILT `aaf2fdaf` — rows and buttons publish their rects (and a folder's chevron X); the real buttons are OK / Cancel, not the guessable names. Activating a tree row is not CLICKING it — a folder opens by its chevron or a double-click, and `igActivateItemByID` is a nav activation. ⇒ `/ui/imgui/*` can press a button but cannot work a TREE (every picker, the ORBAT, the asset browser). Lean: publish each row's RECT and click it with `/ui/input` |
| CE-18005 | P2 | tutorial | ✅ BUILT `921e51c7` — the save-as naming dialog was open and unnameable; one factory now registers it. ⭐ **The T8a walk creates `tut-8a-apc-dropoff` through the UI alone** |
| CE-18006 | P2 | tutorial | ✅ BUILT `82a73bf5` — the save-as dialog publishes its state (name, validity, **pendingOverwrite**, confirm label), so a refused Create says why. It was the duplicate NAME all along |
| CE-18007 | P1 | tutorial | 🔨 **IN PROGRESS** — a row of the *Open Asset* picker cannot be selected by a walker (click, batched click, activate and Enter-after-search all fail), while the SAME shape selects in the *New Scenario* picker. Lean: the Recent row and the folder row are the same entry in different `PushID` scopes |

## 4. Per-tutorial report

*(takes count · findings · answer key verdict · sha — one block per tutorial as it closes)*

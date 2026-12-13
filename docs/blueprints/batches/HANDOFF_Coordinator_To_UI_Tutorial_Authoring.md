<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — OWNS the findings (§2.9, LC-22…LC-33, measured in the running editor 2026-12-13)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — the video tutorial these fixes unblock (each blocked take names its LC row)
  - docs/DESIGN_Entity_Hierarchy_Views.md — the ORBAT's Command view and its drop rule (LC-22)
  - docs/UX/DESIGN_Mission_Plan_Editor.md — §5.13 the task picker (R-4184) the Brain tab must reuse (LC-26)
  - docs/DESIGN_Add_Entity_Picker.md — the picker (LC-30's polish, LC-25's "with its men" toggle)
  - docs/UX/DESIGN_Details_Forms.md — the Unit form (LC-23's role row)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Tutorial_Authoring.md — backend's half (LC-24, LC-25)
-->
# HANDOFF coordinator → ui: the editor gaps a human author hits — tutorial T1 / T2 (CE-4950, CE-4951, CE-4954 … CE-4959)

Dispatched at `da2c1f8e45` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that
INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-13`:** *"gaps need to be fixed before (we can use backend lane and ui lane, the behavior lane is busy with fixing behaviors). so
far the scenarios were authored by AI agents only so there will be lots of stuff not exposed to human operator or implemented in some user
unfriendly way (note that the editor should be approachable to military users with some technical skills but they are not developers)"* ·
*"the UI can be … fully controlled by AI agent as if the human operator clicked everything … test all the workflows and bring snapshots"* (R-4390).

## The design — read it first

[Lifecycle Review §2.9](../../UX/DESIGN_Scenario_Lifecycle_Review.md) — every row was MEASURED in the running editor (injected input, frames, the saved
file). The tutorial: [`TUTORIAL_Editor_House_Defence.md`](../../presentation/TUTORIAL_Editor_House_Defence.md).

## The items

| item | LC | build | ⭐ done when |
|---|---|---|---|
| **U-1** CE-4950 | LC-22 | an empty unit takes its FIRST member: the *Commander…* row (`HrotForms.cs:552`) and the ORBAT drop target (`ScenarioOrbatAdapter.cs:174`) accept a UNIT TYPE (`UnitEntity` / an echelon composite) without a `UnitRoster` — `CmdAssignSubordinate` creates the roster (measured). ⭐ ONE rule for both surfaces (they disagree with nothing today because both are wrong the same way). Fix the blind rail: `L13_TheCommanderRow_…` hand-adds the roster (`TheUnitFormDrawsTests.cs:845`) — add a case on a squad placed by the production placement path | a squad placed from *Add Entity* takes a rifleman by *Commander…* AND by an ORBAT drop |
| **U-2** CE-4951 | LC-23 | a member's ROLE: a *Role* row on the Unit form for a man with a commander (Squad leader · Machine gunner · Wingman · Anti-tank · Grenadier · Marksman · Medic — the `TacticalDesignation` values the squad plays read) and the role chosen on attach (`Edits.cs:230` hard-codes `Undefined` — carry it in `EditOp.SetCommander`). ⭐ Step 0: the MOCKUP (R-4143) | set a man's role in the UI, save, reload: the role is in the file |
| **U-3** CE-4954 | LC-26 | the Brain tab's *Assign* uses the ONE task picker (`TaskPicker`, R-4184: fit-filtered, tests / demos behind the tick, words, a description, the params) — ⛔ not the raw `BehaviorPickerTree` combo; the task row ABOVE the SOP; the section named for the author (e.g. *What he does*), ⛔ *"drive no channel"*, *"Set by: Unmarked"* | a rifleman's Brain-tab task list = his Orders-tab list (one rail asserting both) |
| **U-4** CE-4955 | LC-27 | the params form (`BehaviorParamsForm`, both tabs): an UNSET number reads *default* (not `0`), every number its unit (m, m/s, s, °), each field's one-line help on hover (from the DTO's doc), *Pick on map* never clipped, fields that do not apply to the entity class hidden (*Lights* on a person), Attack's Target / Position as *"a target OR a place"* | the frame rail reads the rows: units drawn, no clipped button at the panel's minimum width |
| **U-5** CE-4956 | LC-28 | ⚠ CONFIRM FIRST with a real person (or the frame rail with hardware-path input): after *Place on map* from the picker the map did not take PgUp / Esc until clicked; Esc did not cancel *Rotate*. If real: the placement / tool start gives the map the keyboard | PgUp changes the level right after *Place on map* |
| **U-6** CE-4957 | LC-29 | map labels: overlapping labels declutter (offset / collapse); a click picks the unit whose POINT is nearest, a label only when no point is near — the picks (Commander…, a target, a position) the same | a click at a squad's point next to a soldier selects the squad |
| **U-7** CE-4958 | LC-30 | the polish list (each small): the empty-scenario hint's `▸` glyph and its overlap with the placement tooltip · `(HROT)` out of names and chips · animals out of *Soldiers* · stable tile order inside a group (Recent is its own group) · a refusal cleared on selection change · *Jump* only in Live · *Crew & cargo* not on a man with no seats an author can use · *Open Asset* → *Open scenario* · the saved map view restored · *Tier 2* out of the tooltip · the squad's preview says *comes empty* until CE-4953 lands | each one ticked in the report with its frame |

| **U-8** CE-4959 | LC-31 | a lone man's *Defend* (an area / building) offered in his task picker and his Orders — the DESIGNED path exists: the order makes him a one-man squad (`CE-2375`, AQ104 A-1 R-2081, `OneManCommand`, wired into `DefendAreaMapper`). Measure why the rifleman's offer has none (`OrderMenu.OfferedFor` / the class table, [Orders Params §14](../../DESIGN_Orders_Params_Entity_Classes.md)); ⚠ the mapper is behaviors' code — if the offer needs a behaviour change, STOP that item and report it (behaviors is busy) | a rifleman ▸ *+ Add task* ▸ *Defend* ▸ the house ▸ Preview: he posts at a window |

Order: U-1 → U-8 → U-3 → U-4 → U-2 → U-6 → U-7 → U-5. U-1 (or U-8) unblocks the tutorial's T1; U-2 + backend's CE-4953 unblock T2.

## Decided — do not reopen

| | |
|---|---|
| ⭐ Details panel, not new windows | R-4118: every fix lives in the Details tabs / the existing pickers |
| ⭐ one picker per concept | ruling 9 / R-4184 — the Brain tab REUSES the Orders tab's task picker; ⛔ a second tuned combo |
| ⛔ not here | the map's *Add task ▸* (Mission Plan Editor M3 — your A5, already queued) · backend's CE-4952 (the intent's A→S path) and CE-4953 (a squad with its men) · the empty-scenario hint's glyph is your existing `CE-5005`; *Open Asset* sits in your `CE-1028` (File menu) |

## Rules that bind it

- R-4143 / R-4146: a mockup before any new UI (U-2, U-3's layout); you check fidelity yourself, never stop to ask.
- R-4277: the tutorial scenarios are built THROUGH the UI after the fixes (coordinator) — your report lists which T1 / T2 takes now walk.
- ⭐ **Walk it like a person**: drive the editor with injected input (`POST /ui/input`, `/ui/imgui/*`) under Xvfb, show the frames in chat (⛔ not in git) — the way §2.9 was measured. ⚠ The editor window is 2200 × 1200: run Xvfb at least `2200x1240`, or the Details panel is off-screen.
- Fold the as-built into §2.9 (each LC row's status) and the owning designs before you report.

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column (build the TEST project). Every red proven
pre-existing at a named base sha. The working tree clean after each suite. Frame rails under `xvfb-run -a` (display-only rails skip silently).
Report: the ids you allocated, and the tutorial takes (§2–§4 of the tutorial) that walk now.

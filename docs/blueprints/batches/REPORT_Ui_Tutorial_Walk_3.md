<!--STATUS
state: LIVE
updated: 2026-12-14
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Tutorial_Walk_3.md — the dispatch (X-1 … X-4), dispatched 5d1b8b40e2
  - ../../UX/DESIGN_Scenario_Lifecycle_Review.md — §2.11 LC-44 … LC-47 (status column updated)
  - ../../DESIGN_Orders_Params_Entity_Classes.md — §14.3 corrected, §14.4 new (X-1, X-3 as-built)
  - ../../UX/UX_Feature_Tool_Model.md — §4.7h addendum (X-2 as-built)
-->
# REPORT ui → coordinator: the T1 walk on the merged build (CE-4970 … CE-4973)

Scope frozen at `5d1b8b40e2`; started at `f85c9261` (merged `coordinator@48cdcc7a`). R-4393 kept: every fix is a missing piece added where it was.
No behaviour name or class changed (X-3's STOP condition did not fire). Ids allocated: `CE-6554` (two XML-doc readers — unify), `CE-6555` (pre-existing: a rifleman / squad offered Civilian / Engineers / Insurgent folders — ui → behaviors).

## Items

| item | CE | state | commits | what it was (measured) | proof |
|---|---|---|---|---|---|
| X-1 Search radius | 4970 | ✅ | `6d5b5100`, `ddc17f82` | three causes: **Hrot.Core built no XML doc**, so the DTO's *0 = 30 m* note never reached the form (`GenerateDocumentationFile` on); **the number cell ignored `NumberInput.ZeroReads`** and drew a literal greyed `0` (`ComponentEditDrawer.Cells.cs`, FDP, cross-area: a zero that means default now shows the *default* hint over empty text; clearing writes the default). ⚠ The click-focus symptom did NOT reproduce in either rail (the real Orders tab: click Position, type 5, click Search radius, type 8). ⭐ **The third cause, found live**: the editor HOT-SWAPS `Hrot.AI.Behaviors.dll` (`AiHotReloadCoordinator`, stream-loaded into a collectible ALC ⇒ `Assembly.Location == ""`), so `ParamFieldNotes` found no XML doc for `DefendOrder` and every note vanished after the first swap — `ParamFieldNotes.DocPathOf` falls back to `AppContext.BaseDirectory/<name>.xml` | `TheOrdersTabTests.CE4970_*` ⇒ `"SearchRadius":8`; `BehaviorParamsFormTests.CE4970_*` + `CE4970_AHotSwappedAssembly_StillFindsItsXmlDoc` (🔴 red with the Location-only path); live — below |
| X-2 place tool in 3-D | 4971 | ✅ | `6d5b5100` | measured live on the old build: Esc / right-click DID end the placement gizmo in 3-D (and 2-D) — but its `onRemove` never called `ToolController.NotifyToolEnded`, so the toolbar stayed on *Place*, the status-bar hint stayed, and a later right-click reached the ground menu. Measure and Obstacle had the same gap; all three now pair (§4.7h addendum) | `AdapterTests.CE4971_*` (Esc and right-click) 🔴 red with the `NotifyToolEnded` call removed; live — below |
| X-3 a squad's orders | 4972 | ✅ | `6d5b5100`, `ae359e9c` | `OrderMenu` resolved by the `<Class><Order>` name rule only; a squad has no `InfantrySquadDefend`, its Defend lives in the routing table's physical row (R-8300 is the basis). Now `OrderMenu` resolves through `ResolutionRoutingTable`; `BehaviorFit` ②a: a play declared Commander-only fits only the classes the physical rows route into it; the row reads *Squad defend, then when done* | `BehaviorFitTests.CE4972_*`, `TheTaskPickerTests.CE4972_*` — both 🔴 red with `PhysicalOwnersOf` returning empty |
| X-4 cosmetic | 4973 | ✅ 5/5 | `6d5b5100`, `58ae00d3`, `40c7cf15` | ① "(HROT)": the link chip showed the TKB `DisplayName` ⇒ the class's shown name (`EntityKinds`) · ② self as target: TWO pickers — the *List…* opener leaves out the selected units (`EntityListSource.SelectedUnits`), and ⭐ **the field's own type-ahead combo** (`ReferenceLeafDrawers.DrawEntityChip` → `EntityPickerRows`, FDP, cross-area — found live, the opener fix did not reach it) leaves out the primary selection through a new `IMapPickContext.TryGetSelectionId` beside `TryGetSelectionPosition` · ③ hostile icon: `orbat/soldier-hostile` (red) / `-neutral` (green) by ForceId (`Icons.cs`, NodeEditor, cross-area) · ④ *Weapons: Grenade*: a person's `PersonHands` throw mount is no weapon (`EntityRoleLine`) · ⑤ squad Unit tab: the man-only rows carry `Has = IsMan` (`HrotForms`) | ③ `TheSharedOrbatPanelDrawsTests`; ④ `AddEntityActionTests.CE4973_*`; ⑤ `TheUnitFormDrawsTests.CE4973_*`; ② `EntityChipTests.CE4973_TheSelectedUnit_IsNotOfferedAsItsOwnTarget` (🔴 red with the exclusion ignored); ① ② live — below |

## Gates (rule 8)

| gate | command | result | --no-build |
|---|---|---|---|
| T-1 feature suites | `dotnet test Hrot.Core.Tests --filter "BehaviorFitTests\|ResolutionRouting\|OrderMenu\|OrderResolver"` | 16/0 | yes (after a test-project build) |
| T-1 | `xvfb-run -a dotnet test Hrot.Presentation.Tests --filter "AddEntityActionTests\|BehaviorParamsFormTests\|ParamsDefaultsFrameRail\|EntityPlacementGizmoTests\|ToolControllerTests\|HatArbiterTests\|TheArmedToolIsVisibleTests"` | 120/0 | yes |
| T-1 | `xvfb-run -a dotnet test Hrot.Editor.AiShared.Tests --filter "TheUnitFormDrawsTests\|TheOrdersTab"` | 64/0 | yes |
| T-1 | `xvfb-run -a dotnet test Hrot.Editor.Tests --filter "AdapterTests\|TheOrdersAddTaskPopupFitsTheEntityTests\|TheSharedOrbatPanelDrawsTests\|ToolController\|CE4971"` | 69/0 | yes |
| T-1 | `xvfb-run -a dotnet test Hrot.Editor.Tests --filter "TheTaskPickerTests\|TheOfferedBehavioursFitTheEntityTests"` | 13/3 — ⛔ **the 3 reds are PRE-EXISTING**, below | yes |
| T-1 (X-4 ② follow-up) | `xvfb-run -a dotnet test Hrot.Presentation.Tests --filter "EntityChipTests\|MapPick\|ReferenceLeaf\|EntityField\|BehaviorParamsFormTests\|StructEdit"` | 32/0 | yes (test project built first) |
| red-proofs | each new rail mutated (a compiling edit), run red, restored, touched, rebuilt | `BehaviorFitTests.CE4972_*`, `TheTaskPickerTests.CE4972_*` (`PhysicalOwnersOf` empty) · `AdapterTests.CE4971_*` (no `NotifyToolEnded`) · `BehaviorParamsFormTests.CE4970_AHotSwapped*` (Location-only path) · `EntityChipTests.CE4973_*` (exclusion ignored) — all red, then green | — |
| tracker | `python3 scripts/tracker-counts.py --check` | OK | — |
| tree | `git status --short` after every run | clean (mutations restored and touched, the 4th stale-binary trap) | — |

### ⛔ Three pre-existing reds — the same at the base `f85c9261` (clean worktree, full build)

| test | at base | cause (not ui) |
|---|---|---|
| `TheOfferedBehavioursFitTheEntityTests.CE4350_EveryBuiltInType_IsOfferedExactlyTheGoldenList` | red | the golden lacks the types other lanes added (`123 HMMWV (cabin, RWS)` …); `4625f3d9` updated `EntityTypeCatalogTests`' snapshot for them but not this golden |
| `TheTaskPickerTests.H5_ARifleman_IsOffered44Tasks…` | red — folders `[4,8,18,7,7,…]` vs `[4,8,14,7,6,…]` | ⚠ a rifleman is offered more Combat / Casualties tasks |
| `TheTaskPickerTests.H5_TheOpenPicker_ShowsTheFoldersInOrder…` | red — extra folders *Civilian*, *Engineers*, *Insurgent* | ⚠ **looks like a real defect**: a rifleman is offered civilian and insurgent behaviours. Arrived with the behaviors merges into coordinator; ui did not regenerate the golden over it (that would bake it in) |

⭐ **The golden diff of ui's change ALONE** (the golden generated at base and at head, diffed): 6 lines, **purely subtractive**, unit types only, no person type touched —
302 *Infantry Squad* loses the Platoon / Company plays and the relays (keeps `SquadDefend`) · 305 *Infantry Platoon* loses `CompanyAttack`, `CompanyDefend`, `SquadDefend` ·
306 *Infantry Company* loses the five Platoon plays and `SquadDefend` · 301 / 303 *Tank Platoon*, 304 *Artillery Battery* lose every infantry echelon play and the relays
(the routing table has rows for the infantry echelons only). ⚠ The golden file is NOT committed: whoever owns the upstream reds regenerates it and gets ui's six lines with it.

## Live (the editor under Xvfb, debug API)

Runner rebuilt with the fixes; scenario `tests/gw-fire-out`; frames shown in chat, not committed.

| item | done-when (handoff) | live result |
|---|---|---|
| X-1 | type 8 ⇒ `"SearchRadius":8` | ✅ Window Squad ▸ Orders ▸ + Defend: Search radius / Speed / Shoot and move read *default*; Pick map (109.17, 127.50), Speed 2, Search radius 8, Apply ⇒ `GET /missions/1004`: `"behaviorId":"Order.Defend"`, `"SearchRadius":8`, `"Speed":2`. ⚠ Before the `DocPathOf` fix the notes were gone after the editor's first hot swap — that, not focus, is what the walk saw |
| X-2 | 3-D: hint gone, right-click opens no ground menu | ✅ Esc: hint gone, toolbar back on Select · right-click: hint gone, Select active, `GET /ui/map/menu` ⇒ *No map menu is open*, entity count unchanged (30) |
| X-3 | squad's own orders list Defend; no company / platoon play; words | ✅ *Orders — the unit's own* lists Defend; the row reads *Defend, then when done*. ⚠ *Platoon convoy* is still offered to a squad — not a routing-table play, outside X-3's measured cause; left as is |
| X-4 ① | no "(HROT)" | ✅ *Infantry: Street Rifleman* |
| X-4 ② | no self as target | ⛔ first pass FAILED (the combo, not the List… opener, listed *Window Rifleman* on his own Attack form) ⇒ fixed in `EntityPickerRows`; re-check below |
| X-4 ③ | hostile icon not blue | ✅ Street Rifleman's ORBAT icon is red |
| X-4 ④ | civilians: no *Weapons: Grenade* | ✅ *Civilian*, no Weapons line |
| X-4 ⑤ | squad Unit tab: no soldier rows | ✅ |

⭐ **X-4 ② re-check** (runner rebuilt at `40c7cf15`, editor restarted): Window Rifleman ▸ Orders ▸ + Attack ▸ Target ▾ lists *Infantry: Street Rifleman · Hostile · 21 m*,
*Car: Van 1*, *Car: Van 2*, *Infantry Squad: Window Squad · Friend · 0 m* — ✅ **he is no longer offered himself.** ⚠ His own squad (Friend) is still offered: friendly targets
are not filtered anywhere and that is outside LC-47's wording; left as is, noted here.

## Graph

The codebase-memory index aborted twice this session (files changing mid-run) — the inventories here are grep-only: `NotifyToolEnded` call sites, every
`GlobalGizmoManager` `onRemove`, `OrderMenu` / `BehaviorFit.ClassesOf` callers. Coverage could not be checked.

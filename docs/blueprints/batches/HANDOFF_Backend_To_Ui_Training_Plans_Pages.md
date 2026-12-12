<!--STATUS
state: LIVE
updated: 2026-12-12
current-answer: the whole file — a dispatch pointer to DESIGN_Training_Data_And_Rules.md §50
stale-below: nothing
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §50 OWNS the design (PE-1…PE-15, the AS BUILT tables); §37 the web app as built
  - ../../designs/training/mockups/training-web-plans.svg — W5–W10, the acceptance spec (R-4138), drawn in the CE-6523 dark palette
-->

# HANDOFF backend → ui — the training web app's PLANS pages (CE-3567, R-3125)

**Dispatched at `46e75faef4`** (backend). Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that invalidates an item ⇒ stop that item and report it.

🔒 User, `2026-12-12`: *"No way of maintaining plans by hand"* · *"Leans accepted"* · *"shouldnt we give the web app to the ui lane?"* · *"keep in mind we are using dark theme for the training management web app"*.

## What is built (backend, on `backend`)

The API half of §50 — **read §50's "AS BUILT" tables first**; they are the contract you build against (11 new `IInstructorService` calls, their routes, the DTOs
`PlanSummary` · `PlanPage` · `PlanProblem` · `StepUse` · `ContentEntry` · `TraineePlan` · `TraineePlanStep`, `TraineePage.Plans` / `.Assigned`, `RefusalCode.NotAllowed`).
`DemoInstructorService` carries the mockup's W5–W10 figures and an Admin login `horakova` / `dev`. Gates at hand-over: `Hrot.Training.Tests` 194 / 0 / 2 skipped, `Hrot.Training.Web.Tests` 25 / 0.

## What you build (ui) — the pages, per the mockup

| item | design | mockup |
|---|---|---|
| enable **Plans** and **Audit** in `Shared/MainLayout.razor` (keep CE-6523's theme block) | PE-1, PE-15 | drawer |
| **W5** Plans list (+ New plan, Show retired) | PE-1, PE-3, PE-4, PE-6, PE-11 | W5 |
| **W6** plan editor: settings, parts/steps tree, step form, unlock rule form + Edit as JSON, Save draft / Publish / Discard / Retire / Take installed, Problems | PE-3, PE-4, PE-9, PE-10 | W6 |
| **W7** step picker over `ListContentAsync` | PE-5 | W7 |
| **W8** trainee page Plans card (assign / unassign), New trainee plan multi-select, Scenarios page plan + step selects | PE-12 | W8 |
| **W9** trainee page Plans tab (`TraineePage.Plans`), Release step / Release level dialogs | PE-14 | W9 |
| **W10** Audit page over `ListEventsAsync` | PE-15 | W10 |

- ⭐ **Dark theme**: no hard-coded light colours; use the theme (CE-6523) — the mockup is already drawn in that palette.
- ⭐ **Fidelity is yours to check** (R-4146): render each page, compare with its mockup panel, fix, and report the side by side.
- ⭐ **Rails**: bUnit, one class per page, against `FakeTrainingService` / `DemoInstructorService` (as `Hrot.Training.Web.Tests` does).
- ⚠ **PE-14 correction**: a step release opens it at once, cool-down included (RE-5) — W9's note says so.

**Optional head start (unverified):** the backend worker wrote draft pages before the split, never compiled, not dark-styled, no rails — offered as-is in
`docs/blueprints/batches/HANDOFF_Backend_To_Ui_Training_Plans_Pages.drafts/` (whole files renamed `*.draft` so nothing compiles them, edited existing files as `*.edited`, plus `modified-files.patch`). Use, adapt or ignore.

## ⚠ One behaviour change you will meet in the editor

The seed now copies a repo plan to the NAS **only when the NAS has none** (PE-6). On a machine whose local NAS already holds a plan, editing that plan in git no
longer reaches it on restart — the Plans list shows *newer installed*, and **Take installed** loads it as the draft. Verify runs are unaffected (fresh NAS each run).

## Report

Gate rows (verbatim command · pass/fail/skip), the fidelity side by sides, every deviation folded into §50 as AS BUILT, and the CE ids you allocated (from the ui block).

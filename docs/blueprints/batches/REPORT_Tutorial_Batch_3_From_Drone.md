<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 the rows · §2 what was built · §3 gates
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — the dispatch (at `fbda9ba9ad`)
  - ../../presentation/tutorials/TUTORIAL_T89_Pilots_And_Radars.md
  - ../../presentation/tutorials/TUTORIAL_T90_Damage_At_Sea.md
  - ../../presentation/tutorials/TUTORIAL_T91_Loading_Recovering_And_Range.md
  - ../../presentation/tutorials/TUTORIAL_T92_Rams_And_Crushes.md
-->
# REPORT tutorial → coordinator: batch 3 from drone (T89–T92)

⭐ Dispatched at `fbda9ba9ad`; **drone never started it** (no started commit, no work). Started marker `a551f2fa3`.

## 1 · The rows

| row | design | models | walk |
|---|---|---|---|
| **T89** Pilots and radars (CE-13259) | ✅ | ⚠ **3/4** | ✅ 89.1–89.3 |
| **T90** Damage at sea (CE-13260) | ✅ | ✅ **4/4 · 25 rows** | ⚠ **90.1 walked; 90.2 unblocked and the fighter PLACED** — ⛔ I called it blocked **twice without measuring** (`CE-18092`, then `CE-18109`); the model's own `TkbIdentity` names **`AfghanFighterRpg` (2020)** ⇒ a type to place |
| **T91** Loading, recovering and range (CE-13261) | ✅ | ✅ **5/5 · 32 rows** | ✅ 91.1–91.2 |
| **T92** Rams and crushes (CE-13262) | ✅ | ✅ **4/4 · 16 rows** | ✅ 92.1–92.2 |

⭐ **Models 16 of 17 · 73 green rows.** ⛔ The one red is `rs-transit-react`'s last row — the recon drone **ducks correctly** *(below 15 m within
30 s, as does the UH-60)* and then **never climbs back** after the warning clears. ⭐ An OUTCOME row by R-3130 ⇒ **noted to `aero`**, re-run on their
tip first *(identical)*, and it does not block T89's lesson, which the five green rows carry.

## 2 · ⭐⭐ What the WALK found — **three harness gaps, all BUILT, not just filed**

| | ⭐ what it was | ⭐⭐ what it is now |
|---|---|---|
| **CE-18105** *(part)* | ⛔ `details.homerunway` published **NULL** — the tab where a return-to-base is authored ⇒ **T91's central lesson unreadable** | ✅ publishes every frame, **including when it does not apply**, with the pick's rect and its open rows |
| **CE-18110** *(new, DONE)* | ⛔ a tool strip published **nothing** ⇒ the walk could not read the palette nor tell an ARMED tool from a dead click | ✅ tiles (label · lit · rect · members), the **▾ bar's own rect**, the **open family's rows**, and **`anyToolArmed`** — in the **BASE class**, so every strip gains it by construction |
| **CE-18109** *(generalised)* | ⛔ "a walk cannot drive an ImGui combo" | ⭐⭐⭐ **the recipe: do not instrument the popup — PUBLISH the row rects the view already computes.** Applied twice, to two unrelated surfaces |

⭐⭐ **T91's chain, proved live end to end:** open the strip → **9 families** → the Earthworks bar → **17 rows** → click Runway → **`anyToolArmed: true`**
→ two map clicks + `Return` → a **`Runway`** entity → the F-16's pick offers **`Runway · 09/27 (900 m)`** → chosen, **`isSet: true`**.

⭐ **As-built folded back** *(obligation ⑤)*: `DESIGN_Terrain_Editor_UX.md` **TE-19a**, and `DESIGN_Details_Panel_View_Switching.md`'s as-built section
*(which says plainly which views are STILL null)*.

## 3 · Gates

| # | gate | result |
|---|---|---|
| 1 | `dotnet test Fdp.Presentation.Tests --filter ToolStrip` | ✅ **13 passed / 0 failed** *(`--no-build`; 9 new)* |
| 2 | `dotnet test Hrot.Editor.AiShared.Tests --filter HomeRunwayDetailsViewPublishes` | ✅ **5 / 0** — ⭐ **2 redden** under a mutation restoring the old early return |
| 3 | `dotnet test Hrot.Editor.AiShared.Tests --filter DetailsView` | ✅ **70 / 0 / 17 skipped** |
| 4 | the batch's 17 model scenarios | ⚠ **16 / 17** — the one red named above, confirmed on `aero`'s tip |
| 5 | `scripts/scenario-regression.sh --smoke` | ⚠ **2 failed** — `ua-armed-celebration`, `ua-armed-gas-throwback` ⇒ ⛔ **NOT this batch's**: see §5 |
| 5a | `scripts/scenario-regression.sh --group RIOT-CONTROL` | ⚠ **10 / 14** — the canaries were the visible edge of one regression |
| 6 | `tracker-counts.py --check` | ✅ 5408 rows, open 1319 / done 4061 |
| 7 | ids allocated | **CE-18110** *(from the tutorial block)* |
| 8 | working tree | ✅ clean after every run |

⚠ **Two mistakes of mine, recorded rather than quietly fixed:** a rail first went red because the panel **dump camel-cases its keys** while my assertion
used the record's own casing *(the same trap that made a scenario's `Header` read as absent)*; and I **nearly filed** the details panel's
`selectionCount: 0` as a defect — ⛔ not filed, because `entityCount` tracks the selection correctly and the single-selection API cannot show the field
is wrong. ⭐ Unexplained ≠ broken.

## 5 · ⛔⛔ The smoke reds are NOT this batch's — **bisected to one line, and I got the first attribution WRONG**

⭐ Four RIOT-CONTROL scenarios share one symptom: **a rioter never turns Hostile and never acts** *(the policeman's half passes everywhere)*.
⭐ One of them — **`tut-84c-the-gas-comes-back`** — is **this lane's own answer key**.

| what I did | |
|---|---|
| 🔴 **first, wrongly** | sent `aero` a note naming **`CE-13319`** on a circumstantial fit — previous smoke green, theirs the only behaviour change in my tree, a matching file name. ⚠ **Every statement true; the conclusion false** |
| ⭐ **then the decisive test I had skipped** | rebuilt at **`d145c002e`** *(before the `aero` merge)* ⇒ **0 of 4** ⇒ **`CE-13319` EXONERATED**, note **RETRACTED** |
| ⭐⭐ **then the bisect** | `a9f3ff6e7..d145c002e`, 166 revisions, 7 steps, each a real build + run ⇒ **`e35e34867` "CE-13312 follow-up: protesters and rioters drop"** |
| ⭐⭐⭐ **then the line** | the commit holds TWO candidate mechanisms, so I did not choose: removing **only** `protest, riot` from the Drop transition (`CivilianBehavior.cs:299`) ⇒ **`tut-84c` `1 of 1 pass`** |

⇒ ⭐ Reported to **behaviors**, who own it, with the cost stated and the fix left to them. ⚠ `ua-civ-surrender` was **already red before** that commit ⇒ a separate, older, still-unowned story.

🔒 **The rule I took from it:** ⛔ **a hedge does not make an accusation safe.** When a finding names another lane's commit, the before/after run comes FIRST.

## 6 · ⏳ Remaining

⭐ **T90's take 90.2 only — and it is NOT blocked.** ⚠⚠ **I called it blocked twice, on two different rows, neither measured.** ⭐ The model's own
`TkbIdentity` says `TkbType: 2020` = **`AfghanFighterRpg`** ⇒ the rocketeer is **a type to place**, not kit to build. 🔒 **The lesson: read the model's
`TkbIdentity` before guessing picker words** — I searched *Friendly* for *"Rocketeer"* / *"rocket"* / *"anti-tank"* while the model's shooter is **Red**
and its type is named for a fighter.

⭐⭐ **The `CE-18109` work stands on its own merits** *(it unblocks every `FieldKind.Choice` on every form, proven live on BOTH paths)* — ⛔ it simply
was not what this take needed.

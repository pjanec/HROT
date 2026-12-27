<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Drone_Tutorial_T55_Harbour_Attack.md — the handoff this answers
  - ../../presentation/tutorials/TUTORIAL_T55_The_Harbour_Attack.md — OWNS the takes, the findings, the answer key
-->
# REPORT drone → coordinator: tutorial T55 The harbour attack (CE-13225)

Built at `c0379a6172` (coordinator merged). Walked through the UI only; [takes](../../presentation/tutorials/TUTORIAL_T55_The_Harbour_Attack.md) 55.1–55.16.
The fence held: the walk ends each attack at the ORDER. Nothing about how an FPV flies, chooses or strikes was read for change, tuned or judged.

| gap found (all fixed here, R-4436) | whose surface | design updated |
|---|---|---|
| **CE-15006** the Damen LSV's open deck had an unseen roof: a gun was born 4.6 m over it | aero's asset | Vehicles With Decks §8a |
| **CE-15007** no rule could wait for ONE task of a unit's plan | ui | Condition Editor §4 |
| **CE-15008** an ambience step with a place could not be applied | ui | Ambience AM-4a |
| **CE-15009** the ambience kind had to be typed from memory | ui | Ambience AM-4a |
| **CE-15010** a plan row did not say whose task it waits for | ui | Mission Plan §5.10 |

## Gates

| gate | `--no-build` | result |
|---|---|---|
| models at the start, `scenario-regression.sh` × 6 (`JOBS=2`) | yes | 6 / 6 PASS |
| `scenario-regression.sh tut-55-harbour-attack`, coordinator merged | yes | **editor 18 / 18, cluster (`TIER=cluster`) 18 / 18**. Before: 18 / 18 unmerged, then 17 / 18 merged — the sentries, free to fire, shot the drones over the hatch before the alarm and the boat burst with them; now they only return fire (take 55.13b) |
| the scenarios with the changed deck: `gw-gangway-boards` · `gw-gunner-runs-aboard` · `gw-ashore-again` · `usv-harbour-attack` | yes | 4 / 4 PASS |
| `Fdp.Toolkits.Tests` — condition projection, predicate compiler, frame reader | built once | 81 / 81 / 0 |
| `Hrot.Editor.AiShared.Tests` `TheOrdersTab*` (xvfb) | built once | 38 / 38 / 0 |
| `Hrot.Presentation.Tests` — rule editor, condition-editor and rules frame rails, label-first (xvfb) | built once | 41 pass, 1 red: `NoProductionWidgetCarriesAVisibleLabel…` |
| ⚠ that red | — | PRE-EXISTING: five labels in `MarksmanshipDebriefController`, `MalfunctionsDetailsView`, `EntityBrainView` — files unchanged since `c0379a6172` (→ ui). My own new box is registered beside its sibling |
| red-proofs | — | CE-15006 red before the fix (8.3); CE-15007…CE-15010 each red under its mutation, sources restored, green again |
| ⭐ SMOKE | yes | **76 / 76 PASS, 0 VOID, 67 min wall**, tree `8373282f35` |
| `tracker-counts.py --check` | — | OK |
| ids | — | CE-15006 … CE-15010 |

⚠ `trace_path` / graph queries: the graph index did not finish on this VM in time; the inventory (11 deck templates, the uses of each seam) is grep only.
⚠ The cluster tier was run once. The ram boat has 200 of strength here (the *Strength* box stops at the type's most; the show gives it 800), and the show measured her
shot down on a cluster in one run of two: F4 may be red there some day, an outcome.
⚠ Smoke ran before the coordinator merge (`5bd2772fed`); after it: this key in both tiers and `usv-hatch-release`.

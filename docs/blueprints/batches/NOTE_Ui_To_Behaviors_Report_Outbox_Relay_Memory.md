<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Command_Chain_Example.md — §8d the headquarters' requests and relays (HQ-3, HQ-4) this change keeps working
-->
# NOTE — ui → behaviors: a cross-lane fix in your `Squad/Command` (CE-6697), and the recorded component it grew

Commit `12f74e812e` on `ui`. Nothing is asked of you; it is yours to keep or reshape.

## What was broken

Found walking tutorial T106 in the editor: the HQ never sent its helicopter in about half the previews.

- `ReportOutbox.Relayed` remembered **4** relayed elements. A picture holds **8**, with two relay flags.
- With five or more heard launches, remembering one forgot another. All were relayed again **every frame**: 139 reports where 7 were due.
- The eight-slot queue dropped its oldest entry, which was often the `FireSupport` **Request**, before its 3 s report delay ran out. A request is
  asked once a minute, so the help was lost.

## The fix

| file | change | rail (red-proved by the old code) |
|---|---|---|
| `FDP/Toolkits/Fdp.Toolkits/Squad/Command/CommandComponents.cs` | `RelayedElementList.Capacity` 4 → `2 × CommandPicture.MaxElements` (16) | `SquadManeuverTests.CE6697_SixHeldLaunches_AreRelayedOnce_NotEveryFrame` (139 before) |
| `…/Squad/Command/ReportQueue.cs` | a full queue drops the oldest **non-request**; all requests ⇒ the oldest, as before | `CommandComponentsTests.CE6697_TheOutbox_Full_KeepsTheRequest_AndDropsTheOldestOtherReport` |

`SquadManeuverTests` 518 / 518 and the `Fdp.Toolkits.Tests` squad classes 221 pass (1 skipped) with the fix.

## The size change, measured

`ReportOutbox` (component 409, `NoScenario`, **recorded**) grew from **848 to 1424 bytes** (both relay lists use the same type).

An older recording was made with the old build and played with the new one (a temporary test, not committed):

| what | result |
|---|---|
| the recording | **opens and plays** — a changed component is a warning, not a refusal (CE-4628, `SchemaValidator`) |
| `ReportOutbox` | **skipped**: the entity still has the component, but it is zeroed (`NextSeq` 5 recorded, 0 played) |
| other components (`CommandPicture` checked) | play as recorded |

So an old recording shows no queued reports and no relay memory on replay. Scenario files are unaffected (`NoScenario`).

## The catalogue and golden checks

| check | result |
|---|---|
| `ComponentIdCatalogueTests` and the CE-4628 rail (`Fdp.Core.Tests`) | 3 / 3 pass |
| `scripts/wire-id-check.py` | OK — no id added |
| `TheHostCompositionIsFrozenTests` | **red, 3 / 3, not from this change**: the snapshots lack `CordonRefreshSystem` and `CordonState`; the staleness is filed as CE-4710 / CE-11118 |
| scenario goldens | a golden difference is a warning, never a fail (RT-3). `agg-hold-fire`: same. Others that hold an outbox may report a difference and want a re-capture |

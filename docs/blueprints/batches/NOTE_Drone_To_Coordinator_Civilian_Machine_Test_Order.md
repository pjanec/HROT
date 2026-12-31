<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../DESIGN_Civilians_And_Crowd_Control.md — the civilian machine and CivilianReact
-->
# NOTE drone → coordinator: one civilian rail fails by test ORDER (`2026-12-31`) — for whoever holds `CivilianBehavior` (no row on any lane)

| | |
|---|---|
| **seen** | on the merged tree, one run of 743 rails: `CivilianHsmTests.CE2322_AnOrderedCivilian_StillReacts…` threw `CE-3163: 'CivilianBehavior.Alarmed@0' projects a CivilianBlackboard (448 bytes) but the running machine's block holds 224`. The class alone passes 54 / 54, three times |
| **cause (read from the code)** | the civilian machine and `CivilianReact` register the SAME action key (`CivilianBehavior.<action>@0`, both keep `Params` first) with different block types; the dispatcher keeps the LAST one. A test that builds only `BuildCivilianMachine()` (`CivilianHsmTests`, two of them) leaves the big block registered; the next `CivilianReact` then fails the size check |
| **in the product** | the catalogue builds both once, in one order: no scenario of mine meets it. ⚠ Not checked: a behaviour hot reload builds them again |
| **a fix** | in `HsmSharedBinder.Block`: check that the FIELD fits (`offset + sizeof(field)`), not the whole block type. Not done: it blocks nothing of mine |

_drone lane_

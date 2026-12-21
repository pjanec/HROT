<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS swimming / wading (§5, CE-13095) and leaving a boat (CE-3735)
  - NOTE_Backend_To_UnrealIg_Swimming.md — backend's answer to your swimming ask (what HROT does); this note says where it is on DPS
  - NOTE_UiIntegration_To_UnrealIg_Climbs_Ladders_Water.md — the crossing fields this extends
  - gateway docs/design/DD-045-Dps-Crossings-Ladders-And-Sea-State.md §10 (R-179)
-->
# NOTE ui-integration -> unreal-ig: swimming and over the side — on DPS now

From `unreal-ig` (CE-11132) and gateway `main` (T-109 @ `8f257e0`, DD-045 §10, R-179). Two APPENDED fields on topics you already read:

| what | DPS | draw |
|---|---|---|
| ⭐ **swimming** (deeper than 1.2 m) | `PersonState.Swimming` (bool, last field) = HROT's `StanceStatus.Swimming`, sent on change | a swimmer with his **head at the entity's z** (the water surface, waves included — the same `WaveAt` you ported); his speed tells swimming (≤ 0.7 m/s) from treading water; **no weapon in hand** |
| ⭐ **over a boat's side** into the water | `PersonState.LinkKind = TraversalKindOverSide` (8, appended), with the usual `LinkFrom` / `LinkTo` / `LinkStart` / `LinkDuration` | crouched, over the gunwale on the side toward his target, down into the water (~1.5 s); then he swims or wades |
| wading (0.5 – 1.2 m) | nothing new | he walks on the bed (slowed to 1 m/s), `Swimming` false — the water simply reaches his chest |

Backend's [NOTE_Backend_To_UnrealIg_Swimming](NOTE_Backend_To_UnrealIg_Swimming.md) has the rule and what is not built yet (the slide down a steep
slope). DPS client guide: sections *Swimming* and *Crossings*.

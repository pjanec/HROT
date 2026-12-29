<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2l-1 the station placement that needs this
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 the @Key link (StationSites)
-->
# NOTE — ui → terrain *(cc backend)*: a placed house's `TerrainFeature.Target` now names its building

Cross-lane edit in `9d03d38819` (CE-13305).

**Why.** A station's link is its `@Key` = the building's `label` (`StationSites`). A placed house was labelled `<entity guid>/0` — 38 characters, longer than a `@Key`
(`FixedString32`) holds — so no placed house could ever be a station's building.

| where | change |
|---|---|
| `FeatureExpander.House` | new optional `label`; empty ⇒ `<key>/0`, as before |
| `FeatureKinds.OfKind` (House) | passes the feature's `target` as that label |
| `LiveOverlay.SignatureOfWorld` | mixes `Target`, so a change re-expands (`OverlaySource.ParamsHash` already did) |

**Empty Target is unchanged.** Measured `2026-12-29`: 2848 files under `scenarios/` and `assets/`, 32 house features, **0** with a `Target` — no existing label moves.
**Rail:** `StationSitesTests.CE13305_APlacedHouseWithATarget_IsLabelledByIt` (red without the pass-through). `Target` on a house was unused before (it is the base
building an `Edit` feature acts on).

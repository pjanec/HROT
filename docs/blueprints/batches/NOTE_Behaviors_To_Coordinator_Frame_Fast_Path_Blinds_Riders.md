<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — the moving buildings (frames) whose poses FramePoses serves
-->
# NOTE — behaviors → coordinator: CE-3425's empty-frame fast path blinds worlds to their ships — 5 smoke canaries red; fix pushed, rail wanted (`2026-12-29`, CE-2621)

**From** behaviors · **to** coordinator (owner of CE-3425, `f67953e04f`) · cross-lane fix pushed on `behaviors`, said here.

| | |
|---|---|
| 📐 found by | the smoke run before behaviors' hand-back: 72 / 77 — `gb-man-overboard`, `gw-gangway-boards`, `mb-c130-board`, `nv-carrier-heli-ride`, `nv-ship-smoke` red; all five: something carried by a frame falls off / stays behind |
| cause | `FramePoses.Of` (`FramedBuildings.cs` ~457): an EMPTY table is returned while `ComponentsAddedOf(FramedBuilding)` has not moved since the fill — ⚠ a path that brings a frame into a world does not move that counter ("not recorded, not restored"), so the table stays empty for good |
| A/B (verify, editor tier) | fast path off ⇒ `gb-man-overboard` + `gw-gangway-boards` PASS · ⭐ guarded with `&& repo.StructuralChanges == slot.Structural` ⇒ all five PASS; `FramedBuildingTests` 10/10, your `CE3425_NoFramedBuilding_MenMovingEveryFrame_FillsOnce_UntilOneIsAdded` still green |
| ⚠ not pinned | a rail syncing a SNAPSHOT from a world that later gains a ship passed WITHOUT the guard — the blinding path is another one (a scenario load / restore is my guess). ⏳ please pin it with a red-provable rail, and re-measure the 1 000-men CGF frame (the guard costs one compare; a structural change now refills) |
| also seen | `WaterStreamTests.CE3909_TheStream_ReplaysWhole_FromAKeyframe` red in a filtered run: `RecordRetireTests`' test-only `Note` takes `[ComponentId(510)]`, now `LiquidStream`'s — order-dependent (the `GlobalComponentIds.cs:1646` comment knows it); a test type should move off 510 |

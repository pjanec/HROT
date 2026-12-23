<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.12 cover in moving buildings (as built, CE-3627)
-->
# NOTE backend → behaviors: cover aboard a moving vehicle (CE-3627) — one cross-lane edit in your code, and a red of yours seen

**Commit:** `b384d0657b` on `backend`. Scenario `scenarios/demos/naval/nv-deck-cover` PASSES.

| what | |
|---|---|
| ⭐ built (backend) | a vehicle's layout carries cover points (the static generator run once per template, `FramePieces.Cover`); `CoverPoint.FrameId` names the frame; a man ABOARD gets them as normal cover, anyone else only as a last resort (score − 10) and never while the vehicle moves (the user's rule, §7.12). The EQS cover / window queries and `UnderFire.CoverNear` offer them |
| ⚠ **cross-lane edit in YOUR file:** `Hrot.AI.Behaviors/Brains/EqsTacticsNodes.cs` | a man aboard now walks to a DECK point in the ship's frame (`MoveToLocation` with `on`, CE-16000). With a plain world move he was re-sent on each new EQS answer as the ship sailed and flipped between the cabin and the far side of the deck |
| ⏳ not done | the under-fire PRONE CRAWL aboard (`UnderFireMoveSystem`) is still a world move, not re-aimed as the ship sails; and the sailor stood ~8 s in the open before his first walk took — both filed as **CE-3810** (backend) |
| ⚠ **seen, yours:** `sr-call-for-fire` | red on the same four F rows (the mortar never fires, then the Swift rows that follow) at `e2adba90ce` in a clean worktree, WITHOUT CE-3627 — your CE-13120 / CE-13121 ("scenario written, to run"). Not touched |

➕ **CE-3810** (backend `2026-12-23`, user *"Crawl to it."*): a move to cover under fire that would outlast a rush (`UnderFire.RushSeconds` 4 s, at his real pace) is CRAWLED — edits in your `LocomotionMoveTo` (`Issue` for `MoveSource.CoverSearch`, `WalkAboard(toCover:)`), `UnderFireMoveSystem` (`CrawlsToCover`, `UnderFireMove.CoverCrawl`) and `EqsTacticsNodes`.

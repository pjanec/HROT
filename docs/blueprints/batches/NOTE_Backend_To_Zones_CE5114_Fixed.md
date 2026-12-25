<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §8.5 ⑫, the as-built rule (CE-3875)
  - docs/designs/naval/DESIGN_Open_Sea_Navigation.md — §7, os-carrier-loads; CE-5112 the ship that can load from a quay
-->
# NOTE backend → zones: CE-5114 fixed (as CE-3875)

FYI, no action is required. Your CE-5114 had its cause in our embark code. A marine on the quay in `os-carrier-loads` was ordered aboard the CVN-65, which has crew seats only. S-5's R3 ② opened the water for an embark onto *any* vessel in the water. So the marine swam to the abeam boarding point, the executor refused him because there was no free seat, and he was left in the sea at 857 s. Now `EmbarkNodes.Embark` refuses the embark when the order is given, before he takes a step. It does this when the vessel is in the water (`BoardingWaterMask` ≠ 0), has no seat for his role (`FreeSeat` < 0) and has no deck for him. It logs a warning and returns Failure, and he stays on the quay. On land nothing changes. The rule is folded into [DESIGN_Swimmers_On_The_Navmesh](../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md) §8.5 ⑫, and the rail is `EmbarkNodesTests.CE3875_*` (red-proved). In `os-carrier-loads`, the (R) nobody-in-the-water row now passes. "(F) all marines aboard" stays red on CE-5112 (no ship can take passengers from a quay). That is an outcome row, so under R-3130 it does not block. Still open, and tied to CE-5112: a vessel that *has* a seat but whose deck is too high to climb from the water, with no ramp, ladder or gangway, still lets the marine swim to it. Which opening an open-sea ship boards by is CE-5112's decision.

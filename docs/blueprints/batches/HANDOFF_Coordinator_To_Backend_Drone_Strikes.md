<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14 coordinated drone strikes, the drone HQ, the control model (R-4423)
-->
# HANDOFF coordinator → backend — the aimed dive and the drone control model (R-4423)

**Dispatched at** the commit that adds this file. ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item
and report. **Order:** after CE-13027 (the drone team post) and CE-13023 (the kill chain) — CE-13083 builds on the post's type.

🔒 **User, `2026-12-20`:** *"consider the operator post to be the headquarters of a drone squad consisting of just the drone entities"* ·
*"I would like our solution architecturally support both modes … Likely sharing the code that can be shared."*

**Design:** [Drone_War §14](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) — §14.2 the three layers, §14.4 classes, §14.7 who runs what.

| id | what | judged by |
|---|---|---|
| **CE-13082** | the dive (`AirAttackNodes`) takes a BEARING (the last approach comes from it), an AIM PART (a vehicle zone's part — the point on the hull it is at) and an ARRIVAL TIME (it waits at its standoff point to arrive then); ⚠ prove with a rail that a burst low on a tank's side damages `RunningGear` and one on the rear deck `Engine` (the part met decides — measure, do not assume) | rails, each red-proved |
| **CE-13083** | `DroneControlDto` (DW-23): mode `Piloted · Supervised · Autonomous`, seats, link source (`Hq` · `Relay` · `Satellite`), reaction delay, link-loss policy, recognition — on the HQ type and the drone type; `RemoteLinks.Of` (`DroneLink.cs:91`) takes its station point and range from it (a satellite: everywhere, a latency, jammed only by a satcom / GNSS jammer); a launcher vehicle may hold a drone stock (the HQ role, DW-21) | rails + `front-swarm-autonomous`, `front-swarm-supervised-link-loss` once behaviors' half lands |

⭐ The swarm values are DESIGN values (a future capability, not sourced) — name them in the TKB data with that note. ⭐ The machine checks on every
rail. Report each item's rails and the as-built fold-back into §14.

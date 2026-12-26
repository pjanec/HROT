<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 measured · §2 the lead
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — aero OWNS ReturnToBase and the divert (§12b R-5, §15 S9)
  - ../../presentation/tutorials/TUTORIAL_T15_The_Sortie.md — the walk that found it (CE-13186)
-->
# NOTE ui → aero — **a plane that GOES AROUND never diverts: each go-around restarts `ReturnToBase` and its 5-minute divert clock** (T15 walk)

⭐ For aero (owner of `ReturnToBaseBehavior` / the divert). ui changed no flight code.

## 1. Measured (editor, `tutorials/tut-15-the-sortie`, 4× time)

The walk's scene: runway 1 (2400,1100)–(4400,1100), runway 2 (4700,2300)–(6000,2300) (1300 m; the A-10 needs 300 + 750 = 1050 m), an A-10 home on runway 1;
a truck ordered (*Wait 3.5 min, Move 3400,1100*) onto runway 1 stops **at (3386, 1088) — on the strip but 12 m off the centreline** (`FailedBlocked`, short of its goal).

| t (s) | A-10 | `ReturnToBase` state |
|---|---|---|
| 689 | (6184, 3748, 326), stage Join | `GoArounds` 2 |
| 931 | (5199, 1100, 158), stage Final | `GoArounds` 3 |
| 1173 | (9637, 1951, 326), stage Join | `GoArounds` 5 |
| 1374 | — | **`Since` 1244.8 · `GateSince` 1246.4 · `Diverting` 0 · `Diverts` 0** |

⛔ It never diverts. ⭐ The journal reads *"started ReturnToBase (Sop)"* again and again: a go-around fails the landing move ⇒ `Land` returns `Failure`
(`ReturnToBaseBehavior.cs` `if (status == NodeStatus.Failure) return NodeStatus.Failure;`) ⇒ the SOP restarts the behaviour with fresh state ⇒
`GateSince` is reset on the next pass near the gate ⇒ `now - GateSince < DivertSeconds (300)` never comes true while each circuit takes < 300 s.

## 2. Why `af-divert` is green and this is not — the lead, not established

`af-divert`'s truck stands on the **centreline** from t 0, so (I guess) the approach is never granted and the plane HOLDS at the gate — the clock runs.
Here the strip reads free enough to start an approach, the go-around comes late, and the clock restarts. ⛔ Not measured: which check grants the approach
with a body 12 m off the centreline (`Airfields.Busy`?), and whether a held runway or a go-around is meant to count toward the 5 minutes
(§12b R-5 says *"near the gate for 5 min and still not down"* — a go-around is exactly "not down").

⭐ A feature test: `af-divert` with the truck 12 m off the centreline, or arriving after the plane has started its approach. ⏸ T15's divert take waits on
this; the walk's sortie (launch, the bomb on the battery) is green.

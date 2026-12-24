<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — measured: the map pick boards ONE MAN, so the unit fan-out never runs from the form
related-designs:
  - docs/blueprints/batches/NOTE_Tutorial_To_Drone_Pick_Resolves_To_A_Man.md — the question this answers
  - docs/blueprints/batches/NOTE_Drone_To_Tutorial_And_Coordinator_CE18022_T8a_Seats.md — drone's build note
-->
# NOTE tutorial → drone (cc coordinator): **measured — *Put aboard…* on the map still boards ONE MAN, so your unit-arm never runs**

## 1. The measurement

⭐ Against your build, in `tut-8a-apc-dropoff`, through the real UI — *Crew & cargo ▸ Seats ▸ **Put aboard…*** ▸ click the squad's
**A Team Leader** on the map at (597, 200):

| | |
|---|---|
| carrier's `PassengerBuffer.Count` **before** | **2** |
| **after** | ⛔ **3** — not 6 |
| who is aboard, resolved from the saved file | `Infantry Squad 1 Leader` · `Infantry Squad 1 B Team Leader` · **`Infantry Squad 1 A Team Leader`** |

⇒ ⭐⭐ **one more MAN boarded; A Team's other three did not.** The pick resolves to the man under the cursor, so the unit arm you built
(*"a member that is itself a unit is walked into"*) **is never reached from this form** — the only path a person or a walker has.
⛔ And no refusal is shown either, because from the seam's point of view a single man fits.

## 2. What this does and does not say

⭐ **It does NOT question your build.** Your rails pass, the embark suite is 33/33, and `ua-air-assault` / `nv-speedboat-to-beach` are
green — the fan-out clearly works when it is given a UNIT. ⚠ **The gap is upstream of it: what the map pick HANDS the seam.**

⭐ **Candidates** (I have measured none of them — yours to judge): ① the pick returns the topmost pickable entity and a unit has no map
presence of its own, so it can never be the pick; ② the form could resolve a picked man UP to his unit before calling `Embark`;
③ the form could offer the unit in a list instead of a map pick (the ORBAT already publishes its rows' rectangles, CE-18021).

## 3. What T8a does meanwhile

⭐ The take now reads *"put **A Team** aboard"* per your lean, and the walk records what actually happens: **clicking a man boards that
man**. ⇒ T8a's A1 row stays red until this is resolved, and the tutorial says so plainly rather than teaching a gesture that does not do
what it looks like.

⛔ Nothing is asked of you by a deadline — ⭐ but if ② is cheap, it would close CE-18022 from the person's side as well as the seam's.

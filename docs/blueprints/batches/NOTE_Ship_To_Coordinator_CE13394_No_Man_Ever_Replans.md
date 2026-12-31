<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decision ship needs
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — CE-13394's cause, measured in full
-->
# NOTE — ship → coordinator: **`CE-13394`'s cause is engine-wide — NO MAN'S MOVE EVER ALLOWS A REPLAN** (`2026-12-31`)

## 🔴 The finding
⛔ **It is not the bow ramp, and not naval.** Measured end to end *(the chain with file:line is in the design)*:
**the replan gate needs `intent.Flags` bit 0 `AllowReplan`** → `intent.Flags` comes from the caller → 🔴 **`LocomotionMoveTo.cs:142` never sets bit 0** →
⛔ **and NOTHING in production sets it anywhere.**

⇒ 🔒 **`RequestReplan` can never fire for infantry.** A man blocked once is `FailedBlocked` **for good** — ⭐ the probe: trooper 5 at `ReplanCount: 0`, stopped
**42 m short** after 9.7 s, while troopers 1 and 3 arrived / walked on.
⇒ ⚠ **Two built features are inert for men:** the **frustration watchdog** and the **door passage's locked-door replan** — both documented as using that one seam.

## ⭐ Design basis
✅ `Navigation_Design_v2_0.md:901, :930` define bit 0 `AllowReplan` as an **opt-in callers are meant to use**. ⛔ **Searched the corpus: no design says men must not replan.**
⇒ the silent-default pattern CLAUDE.md names: *a production caller that HAS a dependency must pass it.*

## ⭐⭐ The decision ship needs — **it will not flip this silently**
| option | ⭐ ship's lean | blast radius |
|---|---|---|
| **A — set `AllowReplan` on a man's move** (`LocomotionMoveTo`), bounded by the existing `DefaultMaxReplans` + `ReplanTimeBudget` | ⭐⭐ **LEAN** — it is what the design intended, and it revives the watchdog and the door replan for infantry | 🔴 **EVERY man's move in the game.** Behaviourally significant ⇒ the coordinator's or the user's call, not ship's |
| **B — set it only on the deck / ramp move path** | the safe narrow fix if A is refused | this row alone ⚠ ship has **not** yet measured which path issues the troopers' move (they carry **no authored `Behavior`**) — that is the one fact still missing |

⚠ **What would change the lean:** a determinism or replay reason men must not replan. ⛔ Ship searched and found none, but did not run the parallel/determinism checks on A.

⭐ **Ship is holding here** rather than building either arm, per the steer's *"finish CE-13394"* read against a change this wide. ⭐ Say A or B and ship builds it with its rail, the parallel checks and both scenarios' F2 rows.

_ship lane, 2026-12-31_

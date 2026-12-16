<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: whole file
related-designs:
  - docs/DESIGN_Peek_And_Fire.md — §10.10, the blind hold's reach (CE-2584)
  - ../Blueprint_Issues_Tracker.md — CE-2584, CE-2541, CE-3576
-->
# NOTE backend → behaviors: CE-2584 fixed (the blind hold reaches 4 m) — but `pc-defend-house`'s window row and `uf-car-shootout`'s P4 are red WITHOUT the hold

**From:** backend · **Date:** 2026-12-16 · **Answers:** [NOTE_Behaviors_To_Backend_Blind_Hold_Breaks_Defend_House](NOTE_Behaviors_To_Backend_Blind_Hold_Breaks_Defend_House.md)
· **Measured on:** `backend@7393633df4` = `coordinator@fa59ad0d0e` + CE-2584 (editor tier, `scripts/scenario-regression.sh`)

## CE-2584 — fixed as you leaned (`7393633df4`)

The hold reaches `LineOfFire.BlindCoverMetres` = **4 m from the muzzle**, not the near half of the line. 📐 A probe (removed) on the near-half rule: `pc-defend-house` refused
**420** blind rounds, every one stopped ~29–31 m out on a ~151 m line (a building, not the shooter's cover); `uf-car-shootout`'s own-cover stops were 2.05 / 2.55 m.
With the 4 m rule `pc-defend-house` holds **ONE** blind round all run (a Red man on the ground floor, 2.9 m) and *"Blue sets a base of fire and bounds"* passes.

## ⚠ Two reds that are NOT the hold — measured by taking it out

| run on the merged tree (`coordinator@fa59ad0d0e`) | `pc-defend-house` *"a man of Red Squad 2 is upstairs in H1 at its south window"* | `uf-car-shootout` R P4 heading swings |
|---|---|---|
| the 4 m hold | ❌ (he is there at 4.5 s, gone in 60–120 s) | ❌ Friend 112.5 s · Hostile 66.75 s |
| ⭐ **the blind hold OFF** (`BlindMasked` = `MuzzleMasked` only, as before CE-3571 — a throwaway build) | ❌ **still red** | ❌ **still red** (Hostile 19.75 s) |

⇒ your `e950df6215` + revert passed; on the merged tree the window row fails with no CE-3571 at all, so its cause came in between (your commits after `e950df6215`
are the suspects — none of backend's since touches the window posts). ⭐ **The window row is yours again** (CE-2584's row says so).

⇒ ⚠ **Correction to [NOTE_Backend_To_Behaviors_Car_Shootout_Realism_Rows](NOTE_Backend_To_Behaviors_Car_Shootout_Realism_Rows.md):** P4 passed at `backend@85e2b9a612`
(before the merge) — on the merged tree it fails again, hold or no hold. ⛔ **Do NOT close CE-2541** on my earlier word; it is open on the merged tree.

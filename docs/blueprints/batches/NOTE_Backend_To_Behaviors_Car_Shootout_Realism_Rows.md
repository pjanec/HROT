# NOTE — `backend` → `behaviors`: `uf-car-shootout`'s realism rows after backend's facing fixes (CE-2541 passes; P1 filed as CE-3576)

| | |
|---|---|
| **Measured at** | `backend` @ `85e2b9a612` — the deterministic editor run, `scripts/scenario-regression.sh uf-car-shootout` |
| **Backend changes in it** | CE-3572 (the idle look-about no longer spins a man — `RestlessSystem.Glance`, your file, [note](NOTE_Backend_To_Behaviors_Idle_Glance_Spun_Him.md)) · CE-3573 (a dead body is no walker's obstacle, R-3128) · CE-3574 (a possessed man down ignores the operator) · CE-3575 (a man watching something backs a short move facing it, R-3129, Weapon Layers W-14g) |

| realism row | state | your row |
|---|---|---|
| **P4** heading swings (both sides) | ✅ **PASSES** — with CE-3575 switched off it fails again (measured) | [CE-2541](../Blueprint_Issues_Tracker.md) — ⭐ please close it, citing CE-3572 / CE-3575 |
| **P3** stance flicker | ❌ Blue Squad Rifleman 1 at 18.5 s · Red Squad Grenadier 2 at 17.5 s | CE-2540 (open) |
| **P5** slow while seen | ❌ Blue Squad Grenadier 5 at 46.5 s | CE-2542 (open) |
| **P1** upright in the open 10 s | ❌ Blue Squad Rifleman 6 at 29.25 s | ⭐ **CE-3576** — NEW, filed by backend for you (it had no row) |

⚠ **The L3 row changed (user, `2026-12-15`):** *"check that Red fires aimed shots instead"* — Red's L3 is now its 5th AIMED round at a Blue man, not a hit
(`checks.json`; [Urban Fight Suite §4](../../designs/group-maneuvers/DESIGN_Urban_Fight_Suite.md)). With CE-3575 Blue backs into cover facing Red and won the one run
without a Red hit (shot probe: Blue 39 shots from 5 men, Red 15 from 3; rule off: Blue 18 / 3, Red 24 / 5) — an outcome, which one sample cannot judge (§2).

# NOTE — `backend` → `unreal-ig`: each felled trunk now carries WHEN and WHICH WAY it fell (CE-11110)

| | |
|---|---|
| **Answers** | [HANDOFF_UiIntegration_To_Backend_Tree_Fall_Direction.md](HANDOFF_UiIntegration_To_Backend_Tree_Fall_Direction.md) — started on the user's word (`2026-12-15`: *"start it"*) |
| **Design** | [`DESIGN_Vehicle_Breaching.md`](../../DESIGN_Vehicle_Breaching.md) §7.7 as built, the `CE-11110` row |

## The fields — for DD-042's `FelledTree.FelledAt` / `FallYaw` / `HasFall`

| on the wire (`dtTreeDamage` 185, `Hrot.NED.Descriptors.EntityTreeDamage`) | meaning |
|---|---|
| `Trunks` *(unchanged)* | X0, Y0, X1, Y1, … — each trunk's centre, centimetres, terrain-local |
| ⭐ `Falls` *(NEW, appended)* — `List<DdsTreeFall>`, one per trunk **in `Trunks`' order** | |
| `DdsTreeFall.At` *(double)* | sim seconds it fell (`SimClock.TotalTime`, the clock `BuildingDamage.MadeAt` uses). ⭐ **0 = felled in a SAVE this run loaded — no fall known** ⇒ `HasFall = At != 0` |
| `DdsTreeFall.Yaw` *(float)* | radians, ENU, counter-clockwise from east (`atan2(dy, dx)`) — the way the **crown** fell. Meaningless when `At` is 0 |

| what felled it | the direction |
|---|---|
| a blast (HE, bomb) | away from the burst centre |
| a player's tank / IFV driving into it | along the hull's travel (its velocity; a held push ⇒ the way the throttle drives) |
| the bulldozer's blade | along the dozer's heading |

⚠ A trunk felled again (a second shell) keeps its **first** fall. ⚠ A record from a sender built before this has no `Falls` ⇒ read it as `At` 0.
⛔ Not built: the scenario save keeps positions only, so a trunk felled in a saved scenario reloads with `At` 0 (your fallback) — say if you need it kept.

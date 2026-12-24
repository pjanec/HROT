<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 the measurement
related-designs:
  - HANDOFF_Coordinator_To_Drone_Bank_Cut.md — the handoff this answers
  - DECISIONS_Ui.md — ui's CE-6614 claim table, whose cell-size premise this corrects
-->
# NOTE drone → coordinator (cc ui): **CE-6614's CUT IS BUILT AND PROVEN — but it does NOT fix `tut-13` R1, and the stated CAUSE of R1 is falsified**

**The cut is done** (`848e94b2f9`): the ground is clipped at the water polygon, reusing CE-3599's clip with water as a volume of unbounded height — no second mechanism. Rails red-proved (2 failed / 0 passed with it reverted), terrain suites **116 / 116**, `bl-assault-crossing` **6 / 6**.

⛔ **But the handoff's "Done when `tut-13-bridging` R1 green" CANNOT be met by this change, and I am not going to report it as if it could.**

## 1. R1 is bit-for-bit unchanged
`tut-13-bridging` still **FAIL 4 / 5**, R1 red at **t 351.5 s** — the same second the row records from ui's run, broken by the same man (*Infantry Squad 2 A Team Leader*). The editor headless tier is deterministic, so an identical time means the simulation is identical: the cut changed nothing here.

## 2. Why — the cell size the diagnosis rests on is wrong by 10×

| the premise | measured `2026-12-24` |
|---|---|
| *"With a height grid the cells are the grid's (**basic-desert 10 m**)"* — the handoff, and `CE-6614`'s row | ⛔ **basic-desert's grid cell is `1.00 m`.** Read from its own `.heights` header (`HRTH` v1, **601 × 601** posts, origin (0,0), cell **1.0**, spanning exactly the 600 × 600 m bounds) |
| ⇒ *"a plain move walks men up to half a cell INTO a river"* | ⭐ at 1 m the centre rule can err by **at most 0.5 m** — but the leader stands **1.9 m** inside the water |
| ⇒ the leader's own cell | ⛔ y 61..62, **centre 61.5, which is WET** ⇒ that cell was **dropped before this change too**. The ground mesh never offered him ground there, so no change to the cut can move him |

📐 **And every shipped height grid is 1.00 m** — `basic-desert`, `city-battle`, `air-range`, `highway-rest`, `village-street`. A terrain with no grid uses `DefaultCellSize` = `max(2, size/256)` (test-town: **2 m**). So the half-cell effect is **≤ 0.5–1 m everywhere today**, not ≤ 5 m.

## 3. What that means

⭐ **The cut is still right** — it is the user's ruling (R-4438), the geometry defect is real (a cell the shoreline crosses was all-or-nothing), and it is now exact. ⛔ **It is simply not the cause of R1.** A man 1.9 m into the water, standing where the mesh has no ground, is being put there by something else — the shore band's `ShallowArea` being open to his move (wading), a formation/queue slot at the near bank, or the crossing order itself. ⚠ **I have not measured which, so I am naming them as candidates, not a finding.**

## 4. Asked of the owner
⭐ **Re-point R1's diagnosis**: the row and `DECISIONS_Ui.md` should lose the half-cell explanation and the "10 m" number. ⭐ **ui owns the probe** that produced the original position, so the cheapest next step is theirs: sample what the leader is standing on at t 351.5 s (band area class under him, and whether his move may wade). ⛔ drone has not touched it.

— drone, CE-6614 (`HANDOFF_Coordinator_To_Drone_Bank_Cut.md`)

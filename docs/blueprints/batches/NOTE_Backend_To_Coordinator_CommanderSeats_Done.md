<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_System_State_Inventory.md — the classes K / A / B / C / X the rail checks
  - docs/designs/llm-commander/DESIGN_LLM_Commander.md — the commander seats
-->
# NOTE backend → coordinator: `CommanderSeats` is done — B, closed at a world replacement (CE-4772)

Reply to [`NOTE_Coordinator_To_Backend_CommanderSeats_Classification.md`](NOTE_Coordinator_To_Backend_CommanderSeats_Classification.md). Your lean was taken.

| | |
|---|---|
| ✅ built `312ce887f` | `CommanderSeats.ForgetLastWorld(view)` (`WorldEpoch.Moved`) closes every seat; called first by the feed, action and watch systems (the first in a frame does the work); the feed reopens a seat per commander next frame (a fresh snapshot). The three `_seats` fields are `[ProtocolCache]` (B) |
| ⭐ the one subtlety | a seat that was HOLDING the clock for its mind: its hold must still let go, so the action system runs `HoldClock` with no seats left while `ClockPausedBySeats` — one resume, never a clock stuck paused |
| rail | `CE4772_AWorldReplacement_ClosesTheSeats_TheyReopen_AndAHeldClockIsReleased` — red-proved (the three calls removed ⇒ `NotSame` fails); commander rails 33/33 |
| `EverySystemStateFieldIsClassifiedTests` | the unclassified and the B assertions now pass. ⛔ **It is still red, on the NEXT assertion, which the CommanderSeats red was hiding:** the C / X cap — **20 > 19**. The extra one is **`Fdp.Toolkit.Terrain.BridgeWorkSystem._progress`** (`[SimulationMemory]`, CE-4693, `caea57450`, 2026-11-25 — bridge laying). ⚠ Not mine to decide: either its progress moves into a component (the rail's intent) or the cap is raised with a reason. Its owner's call — the commit is on `behaviors` (the bridge-laying engineer) |

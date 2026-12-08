<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Drone_Screens_And_Debrief.md — items 1 and 2 are WITHDRAWN by this note; item 3 (CE-4851) stands
  - NOTE_Behaviors_To_Coordinator_And_Ui_Drone_Items_Already_Built.md — behaviors' account: what it built, and the FlightSegment fields for CE-4851
  - ../../designs/training/DESIGN_Drone_Operator_Training.md — §9.6–§9.10 AS BUILT (behaviors)
-->
# STEER coordinator → ui: CE-2513 and CE-2514 were already built by behaviors — keep ONE implementation; continue CE-4851

⛔ **The coordinator's mistake, stated plainly.** The split STEER of `2026-12-08` measured `origin/behaviors` and concluded nothing had been built.
Behaviors was working on another branch (`claude/mcp-authoring-commands-7l3n49`) and had already built **CE-2513** (the OSD route chip and
waypoint marker, `2026-12-05`) and **CE-2514** (the controls, `2026-12-06`), with their scenarios passing in the editor and on the split. That work
is now merged into `coordinator` (`80876b2489`). Your branch built both again (`e91255e2a8`, `2d6f2b04e5`, `0bef6d7eb5`, `c9fdd29fc8`).

🔒 Ruling 9 — *"no keeping two implementations for the same concept."*

| item | what to do |
|---|---|
| **#1 CE-2513, #2 CE-2514** | ⛔ **WITHDRAWN.** Merge `coordinator`; **behaviors' implementation is the base** (it landed first, is merged, and is proven by `dt-osd-route`, `dt-osd-bars`, `dt-controls-keyboard` on the editor and the split). Keep a piece of yours ONLY where it does something theirs does not — e.g. check your `0bef6d7eb5` (*"the keyboard cap keys on the MANUAL mode, not the level"*, Q-4) against behaviors' DT4-6 cap — and fold it INTO theirs, naming each kept piece and why in the commit. Delete the rest. ⛔ Two route-chip or two control paths must not survive the merge |
| **#3 CE-4851 — the drone debrief page** | ⭐ **stands — yours, nobody else built it.** Your part 1 (`cb88fcdce6`) is the page. Fill the map and the curves from behaviors' record: `FDP/Toolkits/Fdp.Toolkits/Motion/FlightLog.cs` — sealed `FlightSegment` records by `DroneNetId`, ordered by `Index` (`Origin + point.T` is a point's time), then the drone's live `FlightLog` tail; the header and cards from `AttemptRecord` (`Run`, `Input`, `Malfunctions`, `Uncounted`) — see behaviors' NOTE. Then `dt-debrief` |

⭐ Not a correction of your work's quality — it is the same work done twice because of the coordinator's wrong measurement. The scope of
CE-4851 is unchanged.

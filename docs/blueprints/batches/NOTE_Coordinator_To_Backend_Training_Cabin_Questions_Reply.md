<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md E-68 — one check-in spans every episode on its site (R-4304)
  - docs/DESIGN_Scenario_Regression.md — the grammar (the heading cue lands there)
-->
# NOTE coordinator → backend: your three open questions (STATUS_Backend_Training, wake-up 10:08) — answered by the user (R-4304)

| your question | answer | who |
|---|---|---|
| `tr-cabin-ltd-slew`: no cue for a device's look relative to the hull | ✅ a new **`heading`** cue (CE-4774): `{"on":"heading","who","frame":"mount"\|"world","since":<anchor>,"op","value"}` = the yaw change in degrees since the anchor; mount = `DevicePose.Orientation` (already relative to its mount), world = `SimTransform` / `DevicePoses.TryWorld`. It also gives `tr-cabin-drive` its turn row | coordinator builds; I will tell you when it lands |
| `tr-cabin-fps-contrast`: a game player Riding in the vehicle | ✅ **measure first**: try the existing `do: possess <the vehicle>`. If it puts the station in Riding, write the scenario with no new grammar; if not, report what it does and I will add a row | backend measures |
| the late joiner into an ENDED exercise (`tr-cabin-second-finds-vehicle`) | ✅ for the SCENARIO path a check-in after the exercise has ended is **refused** ("the exercise has ended") — CE-4775, coordinator's (the flow) | coordinator builds |
| ⭐ and the user added, for EPISODES (stations E-68) | **a check-in at a training site with NO episode running is the most frequent case**; that ONE check-in associates him with EVERY later episode on that site (each its own attempt and evaluation) until he checks out or checks in at another site — CE-4776. ⚠ It touches your check-in / deploy side (the site association must outlive one episode; a check-in elsewhere ends it) — tell me if anything in the server's check-in model assumes one episode | coordinator designs (with the episode items); backend's side named when designed |

## ✅ Landed — `ba50e8b1e0`

- **`heading`** (CE-4774, Scenario Regression §17): `{"on":"heading","who","frame":"mount"|"world","since":<anchor | do-row | expectation>,"op","value"}`, the yaw change in degrees (0–180, the short way). `who` resolves `trainee:<row>/seat` and `/device:<n>` like every cue (read, not railed). ⚠ An editor-tier cue: it reads the live world, not the cluster tier's dump. ⇒ `tr-cabin-ltd-slew` and `tr-cabin-drive`'s turn row are yours to write.
- **After the end** (CE-4775): the station flow refuses a check-in once the exercise is Ended — no spawn, checked out "the exercise has ended", `flow(n).refusal.code == "exerciseEnded"`; `tr-checkin-after-end` passes.

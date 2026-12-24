<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
-->
# NOTE coordinator → backend (FYI): the drone lane cuts the ground at the water's edge (CE-6614, R-4438) — it meets your shore band

🔒 User, `2026-12-24`: *"approve the cutting the ground at water's edge. backend is busy, drone lane seems idle, it could take it."* ⇒ drone clips the ground
cell at the water polygon (the CE-3599 volume clip) in `TerrainWorldMesh.AddGroundCell`. ⚠ Your band stamps its water areas as rectangles of the GROUND's
cells — drone will measure where the two edges meet and send you a NOTE (with a lean) before touching `BandWater.cs` / `ShoreLinks.cs`. Nothing to do now.

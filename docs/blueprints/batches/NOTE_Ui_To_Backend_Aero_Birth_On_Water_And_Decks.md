<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — §8a (this change)
  - docs/designs/naval/DESIGN_Shipboard_Aviation.md — aero OWNS the carrier's air half; a parked aircraft is marked Aboard by the air step (unchanged)
-->
# NOTE ui → backend, aero: a birth "on the ground" now rests on the water and on a moving deck (CE-6629) — FYI, a cross-lane edit

Found walking tutorial T19 (the carrier, CE-13183). **What changed** (ui `SpawnLevels.Apply` in `Fdp.Toolkits/NetworkSpawning/SpawnLevelRequest.cs`,
the one birth-level place): an `OnLevel` level-0 birth (Add Entity's default) is born on the highest of — the ground · the water's surface
(`TerrainWater.LevelAt`) · the highest floor of a framed building whose box holds the point (read from the frame's own world, the frame table from
`FramePoses.Of(world, …)` so it works in Edit, where no tick fills `Doors.Frames`). `AboveLevel` level 0 (an aircraft placed airborne) is measured from the same surface — 30 m over the sea or her deck, not over the bed. An explicit level is untouched.

**Why:** a ship placed on the sea was born on the sea bed (z −25) and drawn submerged in Edit; a UH-60 placed on her deck was born under her,
never boarded, and was left behind when she sailed. Live after the change: carrier z 0, UH-60 at 19.54 on her deck.

**What to look at, if anything:** a man placed IN shallow water is now born at its surface, not on its bed (the swim rules take over) — say if a
scenario of yours relied on the old bed birth. Rail: `SpawnSystemTests.CE6629_*`. Nothing for aero to do; the parked aircraft is still marked
`Aboard` by the air step.

Also measured at T19's start (one deterministic run each): `nv-carrier-plane-recovers-underway` **4/5** — its (F3) "she has steamed at least
150 m" fails (the handoff recorded 5/5) · `nv-carrier-jet-round-trip` **5/10** (R1 is aero's open CE-14029). The other five carrier models are green.

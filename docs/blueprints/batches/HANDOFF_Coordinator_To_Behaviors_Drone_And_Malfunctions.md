<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — OWNS the drone slice: §9 (round 10, the reconciled build design and its tracked slices), §13 the drone's malfunctions, §13.10 the split rule applied
  - docs/designs/malfunctions/DESIGN_Malfunctions.md — OWNS the generic malfunction model (MF-1 … MF-5)
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §26 the split rule (training logic on the brain; the muscle reports what physically happened), being built by backend (CE-3533)
  - NOTE_Coordinator_To_Backend_Descriptor_Ordinals_Reserved.md — the other half of the ordinal reservation
-->
# HANDOFF coordinator → behaviors: start the DRONE + MALFUNCTIONS slice in parallel with backend's split work

**Dispatched at:** `32c11ebc6f` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** asked *"is that backend brain-muscle split work far enough to allow starting the malfunctions and drone stuff in parallel on behavior lane?"*, then *"yes, write the reservation and the handoff"*.

⭐ The design is yours and READY-TO-BUILD (drone §9 round 10, malfunctions MF-1…MF-5) — this handoff adds no design. It sets the ORDER, the one item to hold, and the two guardrails that let you build beside backend.

## Why now — measured

| the lean rests on | code | design |
|---|---|---|
| the split rule you must follow is settled | ✅ backend has moved the marksmanship systems and the shot record to the brain (CE-3533 S1–S3, merged on `coordinator`) | ✅ marksmanship §26; your §13.10 already adapted to it |
| CE-3533 touches no drone code | ✅ every code file in its commits is combat / course / target / marksmanship, or a shared registration list | ✅ §26's INVENTORY names only `CombatModule`'s three training systems |
| the split harness your rails need exists | ✅ `scripts/cluster-verify-split.py` (backend uses it daily) | ✅ Scenario Regression §11.6 |

## The order — each DONE only when its scenarios pass (R-4277), as your §9.5 table states them

| # | item | why here |
|---|---|---|
| **1** | **CE-2502** DT-0b — the station ↔ drone topics, `FlightContact`, ⭐ the FIRST rail pins one ordinal ≥ 256 end to end on a split | a defect of the BUILT drone; and every later topic rides on the ≥ 256 proof |
| **2** | **CE-2508** DT-0a — ATTI + wind in the rotorcraft | independent of the wire; can run beside 1 |
| **3** | **CE-2503** MF-1a → **CE-2504** MF-1b → **CE-2505** MF-1c | the generic registry, its grammar, then the registry on the wire + the split proof |
| **4** | **CE-2506** MF-2 · **CE-2507** MF-5 | after 3, in either order (CE-2507 is UI ground — say so in the commit) |
| ⏸ | **CE-2509** MF-3 and what needs it (**CE-2510** MF-4, DT-5) | ⛔ HOLD until CE-3533 has landed on backend: `AirframeCondition` is the same "brain decides, muscle applies" shape backend is still settling in §26; starting later costs little |

## The two guardrails

| | |
|---|---|
| ⭐⭐ **descriptor ordinals 256 … 263 are RESERVED for you** | recorded in `Hrot/Network/Hrot.Network.NED/AllDescriptors.cs` beside the retired 254 / 255 (this commit). Allocate your seven topics inside it as you build them; one is spare. ⛔ Every other lane takes 264 up (backend told in the NOTE). Still re-measure free at build time, as your §13.9 says |
| ⭐⭐ **merge `backend` before each slice; regenerate the composition snapshots at merge, never by hand** | you share append-only registration lists with CE-3533: `SimDescriptors.cs`, `AllDescriptors.cs`, `SharedTranslatorPack.cs`, `HrotOwnershipGroups.cs`, `NedOwnershipGroupBinding.cs`, `CgfLogicPack.cs` and `Hrot.ClusterRunner.Integration.Tests/CompositionSnapshots/*.json`. A conflict there keeps both sides; a snapshot conflict is regenerated |

## Rules that bind it

The parallel rule (every behaviour rail under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · training logic on the brain, the muscle reports physical facts (§26) · hot path 0 B · recorded components unmanaged · ids from your block · fold the as-built back into drone §9 / malfunctions.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha (known on `coordinator`: CE-4822, two CH-2 measure rails, backend's); golden movement as a diff shape; every split rail through `cluster-verify-split.py` with its row counts; the ordinals you allocated.

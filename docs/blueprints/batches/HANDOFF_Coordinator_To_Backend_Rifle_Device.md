<!--STATUS
state: LIVE
updated: 2026-12-01
current-answer: whole file
related-designs:
  - docs/designs/devices/DESIGN_Simulated_Devices.md — OWNS the rifle device: §3.13g (D-185…D-200), §3.13g-R (the review — WINS over D-185…D-192), §3.13g-B (the three slices, this handoff)
  - docs/designs/devices/DESIGN_Device_Clock_And_Pause.md — OWNS what a device does in a pause (DCP-3) — NEWER than D-198's "a press in pause is dropped"; where they differ, DCP wins
  - docs/designs/training/DESIGN_Marksmanship_Training.md — the course type the rifle serves (TR-S1a is this; TR-S1b the scoring faces stays coordinator's)
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md — E-3 (one rifle-device type per weapon kind) and the replica registry
  - docs/DESIGN_Simulated_User_Input.md — the `ui` do-row (§11) for the windowed scenario
-->
# HANDOFF coordinator → backend: the RIFLE DEVICE — R-1, R-2, R-3 (CE-4783 … CE-4785)

Dispatched at `d9587f2956` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-01`:** *"lifted, give it to backend, go ahead"* (R-4307 — the marksmanship design's *"no implementation yet"* is lifted for the rifle device). The user's original ask (`2026-11-28`, devices §3.13g): *"… for easy testing without the physical weapon replica the rifle-device inputs could be taken from operator's FPS view center (aiming cross) … no shortcuts here, the shooting path should go the whole chain even in the test mode, just the physical rifle replica will use different device input adapter than the player's FPS aiming HUD one."*

## The design — read it first, end to end

[`DESIGN_Simulated_Devices.md` §3.13g](../../designs/devices/DESIGN_Simulated_Devices.md): the classDiagram + the two sequenceDiagrams, D-185…D-200, **§3.13g-R** (the review: its findings and D-193…D-200 WIN over D-185…D-192 where they differ), and **§3.13g-B** (the slices). ⚠ The design's code findings are dated `2026-11-28` — `FireControl` (SD-S4c/S4d), the device clock (DCP-S2) and the simulated input (TI-1…TI-5) have landed since. ⇒ **re-measure every finding you build on** (file:line) before step 1 and fold any that moved into the design.

## The slices

| slice | build | ⭐ done when |
|---|---|---|
| **R-1** CE-4783 | **Step 0 — the MOCKUP** of the rifle's weapon mode on the device HUD (R-4143: no UI built without one): the weapon-mode indicator, safety / selector state, `Steadiness`; the chips that are NOT clickable in weapon mode; the key back to point mode — house style over `scripts/mockup_kit.py` (`scripts/gen-devices-rifle-mockup.py`), the SVG beside the other device mockups, its scope named in the caption. **Then:** D-185 (no `MagRelease`, D-196) · D-186 one fire path · D-190 `Steadiness` · D-193 `WeaponFireIntent.Human` (APPENDED + its NED wire field), σ = 0, no lock, no `SightPoint` · D-195 the shot leaves from the device's WORLD pose · D-196 the selector (Safe · Single · Auto; Single = one shot per press) · D-197 the crosshair = a WEAPON MODE of the existing virtual panel (⛔ no new adapter class) · D-198 declared brain reads, `WeaponDeviceAim` from creation | `dv-rifle-crosshair` passes (`scripts/scenario-regression.sh`) with expect rows for the hit and its zone, `Steadiness`, *safety on ⇒ nothing fires*, *Single ⇒ one shot per press*; ⭐ a WINDOWED twin driving the REAL station through `ui` rows (`"windowed": true` — `DESIGN_Simulated_User_Input.md` §11: the weapon-mode key + LMB) — the path CE-1993 hid in; each decision's rail red-proved by a compiling mutation; the weapon-mode frame rail against the mockup (under `xvfb-run -a`, the side-by-side in your report); `stepped-hash.py --threads 1,4,8` equal on `dv-rifle-crosshair` |
| **R-2** CE-4784 | D-194: a point-mass trajectory for `Ballistic`-flagged (human-aimed) rounds — gravity + drag from the ammo's G7 coefficient and muzzle velocity (TKB), integrated every tick in the EXISTING flight (the arc round's), the segment ray-test unchanged; the ZERO solved by the same integrator (one angle, in the weapon's frame) · D-199: AI small-arms rounds stay straight (the stated necessary difference) | a ballistics rail: drop and time of flight at 100 / 300 / 500 m against the ammunition's published G7 data within a tolerance you state; an uphill and a canted shot come out right; AI rounds byte-identical (their existing rails + goldens unmoved); `dv-rifle-crosshair` gains a target past flat fire |
| **R-3** CE-4785 | D-200: the `Magazine` element (rounds left, magazines carried; counted when no replica senses it) — the man's brain READS it and reloads HIS weapon through the `Magazine` rule; ⛔ the device never writes the weapon | `tr-device-magazine` passes (CE-4738's scenario) ⇒ close CE-4738 with it |

Order: R-1 → R-2 → R-3 (R-3 needs only R-1; take it before R-2 if R-2 stalls).

## Decided — do not reopen

| | |
|---|---|
| ⭐ ONE fire path | the device writes ITSELF (`WeaponDeviceAim`); the man's brain reads it in `OperateWeapon` and fires through `AimAndFireParams` → the one weapon task. ⛔ no fire event from the device, ⛔ no write into the weapon |
| ⭐ the crosshair is the test mode AND a product mode | the FPS station's look ray IS the bore line; `ScriptedStation` stays the scenarios' adapter (it now publishes through the presentation world, R-4305) |
| ⛔ not in these slices | the replica adapter (D-187 / D-189: tracked position, stance bands — `dv-rifle-replica` later) · the marksmanship scoring faces (TR-S1b, coordinator — use the EXISTING archery target face, `ArcheryScoring` / `ArcheryTargetDto`, for the zone) · SD-S8 (the weapon sight and cockpit as view sources — renamed from the second "SD-S7", CE-4786, not dispatched) |
| ⚠ pause | DCP-3 (`DESIGN_Device_Clock_And_Pause.md`, R-3120) is NEWER than D-198's *"a press in pause is DROPPED"* — follow DCP-3 (a world effect in pause is refused or kept in the device) and fold the as-built into D-198 |
| ⚠ TKB ids | stations E-3's ids (rifle 650, pistol 651 …) are STALE — 650 is your driver device (CE-4748). Allocate free ids; fix E-3 to the as-built |

## Rules that bind it

- **The parallel rule** (CLAUDE.md "BEHAVIOUR CODE RUNS IN PARALLEL"): the rifle's tick and `OperateWeapon` run per entity in parallel — every rail with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`.
- **Hot path**: the device tick, the steadiness history and the per-tick ballistic step — no LINQ, no steady-state allocation; a `GC.GetAllocatedBytesForCurrentThread()` rail on a steady frame.
- **New components** recorded ⇒ unmanaged structs (`WeaponDeviceAim`, the magazine state).
- **Feature done = its scenarios pass** (R-4277); list the expect rows in your report.
- Allocate component / TKB ids from your block; the tracker rows are these four (CE-4783…CE-4786) — new findings from your own block.
- Fold the AS BUILT into §3.13g (and §3.13g-B) before you report; the diagrams stay in the design.

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column (build the TEST project). Every red proven pre-existing at a named base sha. Golden movement as a diff SHAPE. The working tree clean after each suite. ⭐ The integration row: the weapon / fire / ballistics suites and every scenario that fires small arms (a JOBS=3 sweep of the combat scenarios compared to the base — AI rounds must not move). `tracker-counts.py --check`.

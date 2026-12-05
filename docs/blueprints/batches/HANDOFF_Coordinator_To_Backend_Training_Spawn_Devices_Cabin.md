<!--STATUS
state: LIVE — dispatched, not started
updated: 2026-11-29
current-answer: the whole file
related-designs:
  - ../../designs/training/PLAN_Training_Build.md — ⭐ THE plan: stages 5, 6 and 8 are yours; every item's success conditions are there
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — ⭐ THE design: check-in, spawn, devices, cabins; §19 (TST-1…TST-17) and §20 (E-59…E-61) WIN over earlier sections
  - ../../designs/training/DESIGN_Training_Feature_Scenarios.md — ⭐ the scenarios that decide DONE: §4.2 (stage 5), §4.3 (stage 6), §4.5 (stage 8)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — the service (ITrainingService, §12) you consume; coordinator builds it
  - ../../designs/devices/DESIGN_Simulated_Devices.md — the devices you mount and equip (§3.10b DeviceEquip, your S5e; §3.13d the designator)
  - ../../DESIGN_Player_Join.md — the deploy server, roles, spawn areas and kits you extend
  - PROTOCOL_Autonomous_Lanes.md — how you work
-->

# HANDOFF — coordinator → `backend`: TRAINING stages 5, 6, 8 — check-in and spawn, devices with parameters, the cabin

**For:** backend. **From:** coordinator. **Dispatched at the commit that adds this file**; ⛔ scope FROZEN there; documents that change after it are
FYI only. A later document that invalidates an item ⇒ STOP that item, do the rest, report it (R-106).

🔒 User, `2026-11-29`: *"read PLAN_Training_Build.md - this is what we will be following. suggest how to delegate across 2 lanes"* → *"approved, write the
backend handoff"*. The split: **coordinator** builds the service, the scenario grammar, navigation and the episodes (stages 1–4, 7, the 9 host + web app);
**you** build what happens in the world (stages 5, 6, 8); ui keeps CE-4754 / CE-4755.

## ⭐ How to work
Status in a new `STATUS_Backend_Training.md`; decisions to `DECISIONS_Backend.md`; push per item. Your hourly self-wake-up stays (R-4291). The tracker
rows below are yours for the batch (rule 6) — their lane is now `backend`. Merge `coordinator` before each wave: the service and the grammar land there.

## Read first
Stations §19 (the review — it WINS) and §19.1's module diagram (everything that writes the world runs on the deploy server's node; the station only asks,
operates and plugs in), then §20 for the cabin. The plan's §3 says how an item closes.

## ⭐ Your items, in waves

**Wave 1 — needs nothing from coordinator; start here.**

| item | builds (design) | done when |
|---|---|---|
| **CE-4731** | the deploy message fields (stations TST-5 — the house `[DdsManaged]` pattern, all APPENDED) | an IDL-generation rail round-trips every field; the game deploy scenarios unchanged |
| **CE-4728** | point spawn points (TST-1) | the plan row: the exact-point rail; `tr-checkin-two-sites`, `tr-checkin-point-taken`; game area spawns unchanged |
| **CE-4729** | authored `DeployRole`s in training scenarios (TST-2) | `tr-checkin-authored-role` |
| **CE-4747** | `ManualDrive` Brake + Gear (TST-10) | the kinematics rails in the plan row |
| **CE-4748** | the driver device `DriveControl` (§17 E-50 as revised by TST-10) — ⭐ HUD mockup FIRST (R-4143), fidelity checked by you (R-4146) | `tr-cabin-drive`, `tr-cabin-reverse`, `tr-cabin-only-driver-drives`; the HUD frame matches its mockup |
| **CE-4749** | the designator position (§20 E-59–E-61): the built designator (TKB 643) in a device station the gunner seat operates; the handles adapter turns rates into its look. ⛔ no change to `DesignatorBehavior` | `tr-cabin-ltd-slew`, `tr-cabin-ltd-marks`; `dv-ltd-procedure`, `dv-ltd-linked` goldens SAME |

⚠ Wave-1 scenarios that need the training grammar (`checkIn`, `station: n`) can be AUTHORED now but pass only after H-2; the row stays open until they pass.

**Wave 2 — after H-1 and H-2.** CE-4730 (the check-in command, `stations.json` / `replicas.json`) → **CE-4732** (the server stamps `TraineeOf`,
authenticates the check-in, dedups — TST-4, TST-7, TST-8) → **CE-4733** (check-out and station loss — TST-6, TST-15). ⭐ When 4732 and 4733 are pushed,
send **H-3**.

**Wave 3.** CE-4734 (`DeviceEquip.EquipAtSpawn`, TST-3) → CE-4735 (parameters, TST-14), CE-4736 (kit by weapon mount, TST-12), CE-4737 (the fake
replica and `DeviceInputBinding`, TST-16). Then the cabin: **CE-4750** (cabin check-in, TST-9 / TST-10 — needs H-2's CE-4724) → **CE-4751** (the shared
vehicle view, TST-11).

⛔ **CE-4738 is NOT in this batch** — it reads the RIFLE device's magazine, and the rifle device (devices SD-S7) is not built. Held in the plan.

## ⭐⭐ The three hand-over points

| | from → to | what | how you learn of it |
|---|---|---|---|
| **H-1** | coordinator → you | `ITrainingService` (data-and-rules §12): the interface and an in-memory fake first, then the embedded client (CE-4720) — what CE-4730 / 4732 / 4733 call to validate a check-in and report a departure | a `NOTE_Coordinator_To_Backend_Training_Service.md` naming the assembly and the fake |
| **H-2** | coordinator → you | the training grammar (CE-4723: `training` do with checkIn / checkOut, `who` by role) and stations 2…N in the editor tier (CE-4724: `station: n`) | a NOTE naming the commit |
| **H-3** | you → coordinator | `TraineeOf` stamped at creation (CE-4732) and the training check-out (CE-4733) — coordinator's CE-4743 / CE-4745 wait on them | `NOTE_Backend_To_Coordinator_Training_TraineeOf.md`: the component, its id, where it is written |

⭐ You OWN `TraineeOf` (stations TST-4 — the design owns it, you build it); its component id comes from your block (R-2056). ⛔ Do not build anything of
H-1 or H-2 yourself; if a wait would stall you, take the next wave-1 / wave-3 item and say so in the status file.

## ⛔⛔ DONE = THE SCENARIOS PASS (R-4277)

Every scenario each row names is already specified in the catalogue (`description` What / Judge + `expect` rows): stage 5 in §4.2, stage 6 in §4.3, stage 8
in §4.5. ⛔ A row is NOT done until `scripts/scenario-regression.sh <name>` passes for EVERY scenario it names (deterministic editor run); green rails alone
are not done. A scenario the grammar cannot yet say ⇒ the row waits for H-2, the reason in the status file. A row that needs the design changed ⇒ fold the
as-built into the owning stations section (§3 of the plan).

## ⛔ Not in this
Stages 1–4, 7, 9 · CE-4738 · the gun control unit (devices §3.13f SD-S4c — out of the training plan, R-4302) · the station screens (ui) · real USB adapters
(the fake replica proves the path).

## Gates (CLAUDE.md rule 8 — the report carries these rows)
- The touched suites + each changed seam's suites: the deploy server and spawn (`DeployProcessorSystem`, `SpawnPoints`, Player Join rails), `DeviceEquip`,
  the designator / rangefinder / device-link rails, the car kinematics rails — and the existing game deploy scenarios, unchanged.
- ⭐ CE-4731 changes the wire: name the integration suite that crosses nodes with the new fields, or say with evidence why it cannot gate (row 8).
- Behaviour code (the driver device, the handles adapter, any server step): its rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` and
  `HROT_WORLD_GUARD=1`; `stepped-hash.py --threads 1,4,8` on `tr-cabin-drive` and `tr-checkin-spawn`.
- HUD / view rails under `xvfb-run -a` (a skip is not a pass).
- `tracker-counts.py --check`; every id you allocate (components, TKB, events) listed in the report.

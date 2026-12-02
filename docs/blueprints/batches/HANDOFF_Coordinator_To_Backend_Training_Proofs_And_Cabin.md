<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md — OWNS check-in, spawn, devices, cabins (§19 TST-1…TST-17, §20, §22)
  - docs/designs/training/DESIGN_Training_Feature_Scenarios.md — §4.2 / §4.3 / §4.5: the scenarios and their expect rows
  - docs/designs/devices/DESIGN_Simulated_Devices.md — §3v-B (your SD-S8 view sources), which CE-4751 now builds on
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §19–§20 your courses; M-5 positions (CE-4813)
  - HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — the earlier batch these rows came from (its "scenarios wait for H-2" — H-2 has landed)
-->
# HANDOFF coordinator → backend: the training PROOFS, the CABIN, and live-episode determinism

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-02`:** *"yes write the handoffs"* (after the coordinator listed what is left of the self-training path). ⭐ Why you: these rows are yours from the earlier batch — the code is built, the proof scenarios were waiting for the coordinator's check-in grammar (H-2 of that batch), which has landed (`checkIn` / `checkOut` do-rows, `station: n`, `trainee:` / `device:` / `cabin:` names — Scenario Regression §12 / §13).

## The items — each DONE only when its scenarios pass `scripts/scenario-regression.sh <name>` (R-4277); then tick its tracker row

| # | ids | build | ⭐ done when |
|---|---|---|---|
| **P-1** | [CE-4728](../Blueprint_Issues_Tracker.md), [CE-4729](../Blueprint_Issues_Tracker.md), [CE-4730](../Blueprint_Issues_Tracker.md), [CE-4732](../Blueprint_Issues_Tracker.md), [CE-4733](../Blueprint_Issues_Tracker.md) | the check-in PROOF scenarios the rows name (Feature Scenarios §4.2; the code is built) | `tr-checkin-two-sites` · `tr-checkin-point-taken` · `tr-checkin-authored-role` · `tr-checkin-unseen-replica` · `tr-checkin-unauthenticated` · `tr-checkin-retry` · `tr-station-lost` · `tr-game-leave-unchanged` pass; the already-green `tr-checkin-spawn`, `-replica-busy`, `-replica-inactive`, `-no-kit`, `-after-end`, `tr-checkout-despawn` still pass |
| **P-2** | [CE-4734](../Blueprint_Issues_Tracker.md), [CE-4735](../Blueprint_Issues_Tracker.md), [CE-4736](../Blueprint_Issues_Tracker.md), [CE-4737](../Blueprint_Issues_Tracker.md) | the device PROOF scenarios still missing (Feature Scenarios §4.3) | `tr-device-replica-input` · `tr-device-linked-pair` pass; the green `tr-device-equip-at-spawn`, `-params-layers`, `-params-typo`, `-params-range`, `-replica-drop`, `-magazine`, `tr-checkin-no-kit` still pass ⇒ tick the four rows |
| **P-3** | [CE-4748](../Blueprint_Issues_Tracker.md), [CE-4749](../Blueprint_Issues_Tracker.md), [CE-4750](../Blueprint_Issues_Tracker.md) | the CABIN rows: the driver device's HUD (mockup first, R-4143) and the remaining `tr-cabin-*` rows each names | the scenarios each row names (Feature Scenarios §4.5) pass, with the HUD's frame rail against its mockup (R-4146) |
| **P-4** | [CE-4751](../Blueprint_Issues_Tracker.md) | the SHARED VEHICLE VIEW — now unblocked: your SD-S8 view sources (CE-4786, devices §3v-B) give the vehicle-eyepoint source; the cabin's display channels; the gunner's own monitor; the `view` cue (FS-G7). ⭐ Design it in §3v-B first (the module diagram: who draws which source where) | `tr-cabin-shared-view` · `tr-cabin-own-monitor` · `tr-cabin-replay` |
| **P-5** | [CE-3516](../Blueprint_Issues_Tracker.md) | LIVE EPISODES are not thread-count deterministic (`mk-qualification` differs at 1 / 4 / 8 and at 4,4 against itself — `AimHistory`, `AimedShot`, `BehaviorState`, `BrainJournal`, `Restless`; `tr-episode-late-join` at 4,4 too). Root-cause first (`stepped-hash.py --verify --rows <Type> --bytes` + `HROT_VERIFY_HASH_ROWS` name the entity); ⚠ coordinate with the coordinator's [CE-4794](../Blueprint_Issues_Tracker.md) (an off-frame result landing at a wall-chosen step) — if the cause is CE-4794's, say so and stop: the coordinator fixes it | `python3 scripts/stepped-hash.py --verify mk-qualification --threads 4,4` then `1,4,8` STATE EQUAL; the same for `tr-episode-late-join` (R-4309: parallel safety is a run setting) |
| **P-6** | [CE-4813](../Blueprint_Issues_Tracker.md) | the STANCE RECORD for M-5 positions: per-position `Steadiness` needs the shooter's stance at each shot (your report §5) — on the `AimedShot` record (one byte, appended) from the man's logical stance | `mk-positions` gains rows: the prone block's steadiness better than the standing block's (a scripted sway per stance), each shot's stance as authored |

**Order:** P-1 → P-2 (proofs of built code — fast) → P-5 (determinism blocks claiming parallel safety for every course) → P-3 → P-4 → P-6.

## Decided — do not reopen

| | |
|---|---|
| ⭐ a missing cue is a GRAMMAR extension, never a log read (R-4277) | ⭐ extend Scenario Regression §3 in the same commit |
| ⭐ the cabin is not `Riding` (stations TST-10) | each position OPERATES its seat device; the shared view is a vehicle eyepoint (TST-11) |
| ⭐ parallel safety is a run setting (R-4309) | never a copied scenario |
| ⛔ not yours | `CE-4794` / `CE-4792` (coordinator) · the Player's station screens (ui, CE-4812) · engagement `CE-4809`, later courses `CE-4810` (not dispatched) |

## Rules that bind it

The parallel rule (every rail with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · hot path 0 B · recorded components unmanaged · invariant output under `cs-CZ` · ids from your block · ⚠ CE-4797: copy a changed `training/` file into the git-ignored `data/shared/training` by hand · fold the AS BUILT into the owning designs · [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md).

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · `--no-build` column (build the TEST project). Every red proven pre-existing at a named base sha. Golden movement as a diff SHAPE. ⭐ Every scenario named above with its expect rows. ⭐ The integration row: every `tr-checkin-*`, `tr-device-*`, `tr-cabin-*`, `tr-episode-*`, `mk-*` scenario. `tracker-counts.py --check`.

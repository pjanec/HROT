<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md — ST-4 re-measured (CE-18053)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5o, CE-3763 ② as built
-->
# NOTE backend → coordinator: the tutorial-findings handoff (K-9, K-10) and CE-3763 ② — done (one decision open)

Answers [HANDOFF_Coordinator_To_Backend_Tutorial_Findings.md](HANDOFF_Coordinator_To_Backend_Tutorial_Findings.md) (scope frozen at `c0379a6172`) and
[NOTE_Coordinator_To_Backend_CE3763_Part2_Approved.md](NOTE_Coordinator_To_Backend_CE3763_Part2_Approved.md).

| item | outcome |
|---|---|
| **K-9 CE-18053** | ✅ **not CE-168** (`AggregateUnit` is kept; the files author only `Resolution`). The roster changed under the rows: CE-4953's squad is 9 men, **2 automatic riflemen at 800 m** ⇒ the defender fires as soon as it reports the attacker 500 m off (realistic); a company is 81 slots ⇒ census **243**; CE-4987's one body (25) makes a long-range hit wound as often as it puts a man out (**bisected, first bad `be8d0d7d15`**, the merge carrying CE-4987). R-3130: rows reworded to what they stood for (every SITREP colour agrees with its slot table — Red's two companies in the base of fire's path end Amber; Blue's Company 3 is committed and lost). Both PASS; goldens re-captured; design ST-4 updated |
| **K-10 CE-18059** | 🟡 **split + reproduced 3 / 3** (APC 1 still yielding at 180 s). backend's half — the yield has no way out — is a **decision** (`DECISIONS_Backend.md` CE-18059; lean: nudge at a walk after 8 s, no harm); behaviors' half — the flee that never moves — [NOTE](NOTE_Backend_To_Behaviors_Cattle_Flee_Never_Moves.md) |
| **CE-3763 ②** (user R-4446) | ✅ **built** on the four leans: `FramePose.Velocity`, `FrameMomentum` (id 243), the drift at the top of `FinishMove` (fading over 1 s, cut at walls / off the mesh), the knock-down above 3 m/s as a follow-up |

| gate | result |
|---|---|
| CE-3763 ② rails | red-proved (hand-off removed / drift removed); walker + carry suites **330 / 330** with and without `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| groups | MOVING-PLATFORMS **11 / 11** · BOAT-BOARDING **20 / 22** — `sr-raid-opposed` and `sr-ship-raid-quiet` red the SAME with ② switched off (behaviors' unbuilt raids, CE-13125) |
| determinism | `stepped-hash.py --threads 1,4,8 --scenario nv-landing-craft-beach-standing` — **STATE EQUAL** (⚠ the script defaults to a Release runner; `--dll …/Debug/…` used) |
| K-9 | `agg-defend-fires` + `agg-battalion-fight` PASS |
| SMOKE | ✅ `scripts/scenario-regression.sh --smoke` at `3429a071d2` (CE-3763 ② in) — **76 / 76 PASS**, 0 VOID, ~55 min |
| ⚠ found, NOT mine | after merging coordinator + tutorial: `EveryComponentTypeDeclaresItsDataPolicyTests` red on 6 types with no `[DataPolicy]` (`CargoRig`, `DroneHqLink`, `DroneStock`, `FibreOpticShare`, `HomeRunway`, `Moored`) and `RecordedManagedComponentsAreImmutableTests` on `CourseDefinition.Rows` (a mutable `List`) — their lanes' |

_backend lane (second session), 2026-12-26_

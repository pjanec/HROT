<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — START HERE. The live batch and its exact next step. Everything below §1 is context you only need if §1's step is blocked
stale-below: §5 and §6 are HISTORY (finished work, kept for its lessons) — do not read them to find what to do next
known-rot: none
known-conflict: none
related-designs:
  - ../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §22 is THIS BATCH's design (CE-13319 / CE-13320), READY-TO-BUILD
  - batches/HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md — the dispatch; scope FROZEN at its sha
  - ../designs/naval/DESIGN_Fast_Craft_Racing_And_Pursuit.md — aero's own open design (R2 pursuit), evidence committed
  - ../designs/naval/DESIGN_Piracy_And_Ship_Defence.md — handed to ship; they BUILT the mechanism (CE-3801)
  - ../designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — handed to backend; they BUILT all four items
-->
# RESUME — the **aero** lane *(branch `aero`)*

## 1. ⭐⭐⭐ START HERE — the live batch

🔒 **Living City S4's police cordon**, dispatched by coordinator (R-4456), **started** at coordinator `fb48bd364` (rule-1b marker pushed).
📄 **The handoff**: [`HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md`](batches/HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md) — ⚠ **scope FROZEN at its
dispatch sha**; later documents are FYI, and one that invalidates a row ⇒ STOP that row and report, never adapt silently.

| row | what | state |
|---|---|---|
| **CE-13319** `SecureScene` | the rings, a post on every road crossing, `scene secure` reported | ✅ **DESIGNED** ([§22.1](../designs/urban-incident/DESIGN_Urban_Incident_Response.md)) — ⏳ **NOT BUILT** |
| **CE-13320** inside the cordon | SUMO closed through `IRoadClosureSource`, warnings, a warned civilian disperses | ✅ **DESIGNED** (§22.2) — ⏳ **NOT BUILT** |

### ⭐ The exact next step

🔒 **Build the ONE genuinely new mechanism first: `RoadCrossingsGenerator` + the `FindRoadCrossings` EQS template.** Everything else in CE-13319 composes
things that already exist.

| ⭐ what to reuse — **measured, do NOT rebuild** | where |
|---|---|
| a man holds a post **facing out** | `HoldTheLineBehavior.cs` (+ its Params / Blackboard / State / JsonDto / test) |
| posts whose views **cover** an area (the gap filler) | `CoveragePosts.cs` (`CE-2373`), **6 in-edges** |
| the SUMO closure seam — ⛔ **never a second writer** | `IRoadClosureSource` → `BridgeClosureSystem.cs:146`; 📌 its own test already writes `new IRoadClosureSource[] { cordon }` |
| the road network | `Navigation/RoadGraphIndex.cs` |
| the generator PATTERN to copy | `Spatial/Eqs/CoverPointsGenerator.cs` |

⚠ **`FormationType.Ring` does NOT exist** and is a **vehicle** formation anyway (`FormationEnums.cs:6`) — §3.3's assumption is recorded false. **Posts come from
the query; no formation is involved.**
⚠ **R-3151**: a brain never reads terrain — the crossings are an **EQS answer solved on the SimHost**.

### ⭐ The scenarios that prove it *(R-4277; on `living-town`, minimal data)*

`ir-police-cordon` (posts half, then inside half) · `ir-no-run-over` (no SUMO car enters the ring). ⭐ Rows are in the handoff.

### ⛔⛔ Before writing ANY checks.json row — read these two, they cost me real work today

| | |
|---|---|
| ⛔⛔ **the ONCE-ROW TRAP** | 📄 [`DESIGN_Scenario_Regression` §3a](../DESIGN_Scenario_Regression.md). **A row true at `t 0 s` passes for ever.** A *"never exceeds"* must be a **`never` cue**; a bare cue asks *"did it EVER"*. 📌 I wrote the wrong one **three times in one day**; two reported figures were worthless and **backend caught the third** (`CE-3905`) |
| ⛔⛔ **a `do` row is NEVER the story** (`CE-2618`, now in CLAUDE.md) | only `--verify` plays it ⇒ **in Unreal nothing moves**. 📌 My showcase scenarios passed while being **inert when watched**. The story goes in the scenario (mission plans, Trigger entities) |

## 2. ⭐ Gates this batch owes at every push

build the TEST project · `wire-id-check.py` · `tracker-counts.py --check` · `rulings-check.py` if a ruling-bearing doc changed · display rails under `xvfb-run -a` ·
`touch` sources after a mutation batch · **`mermaid-check.mjs` on every design edited** *(⚠ needs `mkdir -p /tmp/mm && cd /tmp/mm && npm install mermaid@11 jsdom`
first, then `MERMAID_PREFIX=/tmp/mm`)* · parallel checks (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) on new behaviour rails ·
**before handing back**: `scripts/scenario-regression.sh --smoke` once, its row in the report.

### ⚠ Two gate facts measured `2026-12-29`, so the next session does not misread them

| | |
|---|---|
| ⛔⛔ **`design-digest.py --check` exits 1 on this repo ALREADY** | 📐 verified at the sha **before** any of my edits: **exit 1**, on **53 pre-existing documents with no INVENTORY block** (`Architect_Question_13`, `UX_Seam_Inventory`, …). ⭐ **None of aero's documents are in any failing list.** ⇒ report it as *"exit 1, pre-existing at the base sha, none of mine"* — ⛔ do not chase it, and ⛔ do not read it as *"my design failed the gate"* |
| ⛔ **`cmd \| tail` returns TAIL's exit code** | 📌 I reported *"digest exit 0"* earlier from `python3 … \| tail -2; echo $?` — ⭐ **that was tail's 0, not the script's 1.** Check a gate's status **unpiped**, or with `${PIPESTATUS[0]}` |

## 3. ⚠ Carried, NOT in this batch's scope — do not lose them

| | |
|---|---|
| **`ar-speedboat-duel`** — the user watched it in Unreal: *"the ships do not move, just stand and fire… I would expect the ship to manoeuvre"* | ⭐ `CE-2618` made its orders play live; ⚠ **the content question is open** |
| **`ar-airshow-over-the-bay`** — committed RED | the user: *"it simply jump-rotates… no coloured smoke… misses the point"*. 📄 Its `$doc` holds my diagnosis and an explicit **"do not try another scale factor"** |
| **R2, a boat PURSUIT** | 📄 [`DESIGN_Fast_Craft_Racing_And_Pursuit`](../designs/naval/DESIGN_Fast_Craft_Racing_And_Pursuit.md). ⭐ **Proven needed**: `ar-speedboat-chase` is committed red, four distance/speed combinations, and `DX1` shows the pursuer **perceives her at 4.75 s and still never comes** ⇒ not perception, the behaviour. ⏳ **Undispatched** — the user may want it sent to behaviors |
| **R1, a boat CORNER-SPEED model** | same design §1 — a boat has none (flat 3 m/s past 60° off course); an aircraft flies `v²κ ≤ g·tan(bank)` slowed for the curve **ahead**. §4 measures the consequence: a full-throttle 180° becomes a **3 m/s pivot** |

## 4. ⚠ The hourly self-wake-up is **PAUSED**

`trig_0118K5A3N32mQ7eBxFHrBmUa`, cron `31 * * * *`, into this session. 🔒 **The user paused it** (`2026-12-27`). ⛔ **Never delete it** (R-4292); ⭐ re-enable only
if the user asks.

## 5. ⛔ HISTORY — what aero finished, and who has it now

| handed to | state |
|---|---|
| **backend** — water jets and fire | ✅ **BUILT** (`CE-3900`…`CE-3904`): the ballistic stream, dousing, the fire engine + firefighter + both water munitions, **and fire SPREAD** — *"any house burns room by room through its doors and up its stair; a hose at a door holds it"* |
| **ship** — piracy | ✅ They **closed my open caveat** (the `Aboard` was dropped at load, by design ⇒ my parented-ladder probe said nothing, exactly as flagged) and found the mechanism **already built** (`CE-3801`: a man in the water gets a crossing in the frame's own coordinates, retargeted as the craft moves) |
| **behaviors** — firefighting crew + callout | ⏳ dispatched `2026-12-28` |

⭐ **Shipboard aviation** (the lane's earlier programme) is complete: rotary and fixed wing, launch and recovery, moored and under way. `nv-carrier-jet-round-trip`
green end to end.

## 6. ⛔ HISTORY — the lane's measured traps, kept because they recur

| | |
|---|---|
| **a terrain build voids a run** (`CE-14034`) | a first generation is ~170–220 s against the harness's **30 s** no-progress kill ⇒ **generate a cut ONCE, deliberately**, never first inside a scenario run |
| **the scenario frame is NOT the input frame** | the import re-origins a terrain (e.g. `+8162, +391`); a log line says the grid's real extent |
| **`ForceId`** is `Neutral` / `Friend` / `Hostile` | ⛔ not "Enemy" — the loader throws and the run goes VOID |
| **a rotorcraft does NOT take `MoveToLocation`** | 📌 it flew into the sea. It flies a **route entity under a `FollowRoute` Behavior** (`ua-air-assault`, the air show) |
| **`BoatDuel` is a DUEL, not a pursuit** | its band is 600–900 m and **inside it the pursuer OPENS the range** — it will never close to 400 m, by design |
| **the entity-to-entity distance cue** | `{"on":"close","who":X,"from":Y,"m":N}` — ⛔ `of` belongs to aboard / throughwall / window / bearing cues |

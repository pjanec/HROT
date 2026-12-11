<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: §1 the message · §5 evidence · §6 gaps — the takes and subtitles are in SCREENPLAY_HROT_CGF.md; — §1 the message · §2 the video, sequence by sequence · §3 stills · §4 how to make each asset · §5 every claim and its evidence · §6 gaps to close before the pitch
stale-below: none
related-designs:
  - ../TECHNICAL_OVERVIEW.md — OWNS the architecture this pitch summarises (§3 distributed nodes, §5 the separable brain)
  - ../CAPABILITIES.md — OWNS what the simulation can do and the scenario that proves each item
  - ../RUNBOOK_Filming.md — OWNS how to film a scenario with the director (and through Unreal)
  - ../DESIGN_World_Query_Seam.md — OWNS the world-query seam drawn in diagram 03
-->

# Pitch — HROT as the next computer-generated-forces engine

🔒 User, `2026-12-11`: *"help me … sell the HROT system to the internal customers, which are technically oriented and looking for a replacement for
their own computer-generated forces system … the muscle implementation in HROT is just the reference implementation, but it is possible to replace
it completely with the customer provided implementation … That's basically the mandatory part for this customer."*

**Audience:** engineers who run a CGF today — a pre-allocated, fixed-size entity system and simple hierarchical state machines that make
autonomous, many-event behaviour hard. **Final form:** a video (≈ 9 min) built from diagrams, one animation, stills and filmed scenarios;
the same diagrams make the slides.

## 1. The message — three things to remember

| # | message | the proof they will see |
|---|---|---|
| **1** | ⭐ **Keep your environment, take our brain.** The brain talks to the world only through a small replicated contract; HROT's muscle is a reference — yours replaces it | diagrams 01, 03, 04 + the animation |
| **2** | **A modern core.** Entities and components that grow with the scenario, no allocation on the frame, deterministic at any thread count, one process or a cluster | diagram 02, the determinism shot |
| **3** | **Behaviour you do not have to write.** A tested library — infantry, vehicles, air, air defence, house clearing and defence — and a real command chain, editable in three graphical forms, live | the filmed scenarios |

## 2. The video — sequence by sequence

⛔ **SUPERSEDED `2026-12-11` by [SCREENPLAY_HROT_CGF.md](SCREENPLAY_HROT_CGF.md)** — the takes with subtitles and the capability reel; the table below is the first draft.

Each row: what is on screen, the narration (≈ 130 words a minute), and its source. *Film* rows are recorded with the director through Unreal
([RUNBOOK_Filming.md](../RUNBOOK_Filming.md)); every scenario named passes its machine checks today.

| # | sequence (time) | on screen | narration (voice-over) | source |
|---|---|---|---|---|
| **S1** | The problem (0:00–0:40) | text on dark: *fixed-size entity pools · state machines that cannot keep up · behaviour that breaks on the unexpected*; then cut to a busy battle | "Your forces engine was built for yesterday's scenarios: a fixed number of entities, and state machines that grow brittle as the behaviour grows. HROT starts from today's needs." | text card · *film* `uc-urban-battle` |
| **S2** | Brain and muscle (0:40–1:40) | diagram **01**; highlight one row at a time | "HROT splits the work in two. The brain decides. The muscle acts and reports. They share no code — only components: the brain writes an intent, the muscle answers with a status. One writer per component, every component replicated." | `diagrams/01-brain-muscle-contract.svg` |
| **S3** | An order, end to end (1:40–2:10) | the **animation** (10 s, play twice) | "A behaviour asks for cover, then moves. It writes a navigation intent. The muscle finds the path, moves the soldier and writes its progress — until it arrives, and the behaviour goes on." | `diagrams/06-intent-status-animated.svg` → MP4 (§4) |
| **S4** | The four seams (2:10–3:00) | diagram **03**; zoom into each column | "Everything the brain needs from the world comes through four seams: what can I see and hear; find me a good place; how do I get there; move me this way. Each is a small contract with a reference implementation behind it." | `diagrams/03-four-seams.svg` |
| **S5** | ⭐ Bring your own environment (3:00–3:50) | diagram **04**; the purple box slides in | "And that is the point. HROT's muscle — its terrain, physics, pathfinding and sensors — is a reference. Replace it with your own simulation host. The brain, the behaviour library and the command chain run unchanged on your environment." | `diagrams/04-bring-your-own-muscle.svg` |
| **S6** | One process or a cluster (3:50–4:30) | diagram **02**, then the editor with brain and muscle in one window | "The same nodes run in one process — the editor on a laptop — or spread across machines over DDS, with no broker. A node can join mid-exercise and catch up." | `diagrams/02-one-process-or-cluster.svg` · *film* the editor |
| **S7** | Middleware, any image generator (4:30–5:10) | diagram **05**, then a director film rendered by Unreal | "HROT is middleware. Its own maps are engineering views for building scenarios fast. The pictures your trainees see come from your image generator, through the SimNetGateway — proven with Unreal, open to DIS and HLA." | `diagrams/05-middleware-any-ig.svg` · *film* any take through Unreal |
| **S8** | The behaviour library (5:10–6:40) | quick cuts, 8–10 s each, title chip per clip | "A library you do not have to write: a squad clears a house room by room; a platoon defends one; a tank picks the round for the target; aircraft fight and evade; air defence engages; drones search and dive; soldiers under fire take cover, break or hold." | *film* `bc-house-clear` · `pc-defend-house` · `pc-attack-dry` · `ua-tank-ammo` · `ac-dogfight-1v1` · `ua-drone-shelter` · `ts-fire-discipline` |
| **S9** | The command chain (6:40–7:30) | ORBAT panel with NATO symbols; reports going up, orders coming down | "Commanders command. Reports go up — contact, spot, sitrep, requests for fire. Orders come down. The headquarters answers with the right asset, and a fallen leader hands over command." | *film* `uc-request-chain-dry` · `cc-battalion` |
| **S10** | Everything editable, live (7:30–8:10) | the behaviour editors (tree · state machine · blueprint), the Add-Entity picker into a running scenario, control measures on the map | "Behaviours are graphs: behaviour trees, state machines or visual blueprints — edited graphically and swapped into a running exercise. Add units and draw control measures while it runs, in the editor or on a live cluster." | *film* the editor |
| **S11** | Record, review, branch (8:10–8:40) | pause a live run, rewind, resume; open a recording; go live from a moment | "Every run is recorded. Pause, rewind to show what happened, and resume live — or open the recording later, or branch a new exercise from any moment." | *film* a review in the editor |
| **S12** | Trust (8:40–9:00) | three numbers, then the closing line | "Deterministic at any thread count. Twenty-seven thousand tests and over five hundred scenarios judged by machine. An HTTP API an AI agent drives end to end. Keep your environment — take our brain." | text card (§5) |

## 3. Stills — for slides and as video inserts

| still | what it shows | how |
|---|---|---|
| T-1 | diagram 01 | SVG as is |
| T-2 | diagram 03 | SVG as is |
| T-3 | diagram 04 ⭐ the customer slide | SVG as is |
| T-4 | diagram 02 | SVG as is |
| T-5 | diagram 05 | SVG as is |
| T-6 | a behaviour tree open in the editor beside the running unit, its live node highlighted | editor screenshot |
| T-7 | the ORBAT with NATO symbols beside the map | editor screenshot, `cc-battalion` |
| T-8 | a house-clearing still through Unreal | director still, `bc-house-clear` |
| T-9 | the review timeline paused mid-run | editor screenshot |
| T-10 | the numbers card: 1 / 4 / 8 threads · 27 539 tests · 556 judged scenarios | text |

## 4. How to make each asset

| asset | command / steps |
|---|---|
| the five diagrams + the animation | `python3 scripts/gen-pitch-diagrams.py` → `docs/presentation/diagrams/*.svg` (16:9, 1600 × 900; open in a browser or drop into slides) |
| the animation as MP4 | load the SVG in a headless browser, `pauseAnimations()`, step `setCurrentTime(i/30)` for 300 frames, screenshot each, then `ffmpeg -framerate 30 -i f%04d.png -c:v libx264 -pix_fmt yuv420p out.mp4` (10 s, ~200 KB). ⛔ Rendered video is not committed (no binaries in git) |
| a richer animation | the same SVG imported into After Effects / Keynote "Magic Move": three layers — the brain box, the wire, the muscle box — with the intent card moving right at 1.5 s and the status card moving left at 7 s |
| filmed scenarios | the director with Unreal: `POST /director/play {reel, capture:{frames:"client", sound:"client"}}` from a live run or the editor's replay ([RUNBOOK_Filming.md](../RUNBOOK_Filming.md)) |
| editor shots | screen-record the editor (it runs on the same Windows host) |

## 5. Every claim and its evidence

⭐ A technical audience will ask "where is that in the code?" — each line has an answer.

| claim | evidence |
|---|---|
| brain and muscle share only components | `NavigationIntent` / `NavigationStatus` (`FDP/Toolkits/Fdp.Toolkits/Navigation/NavigationComponents.cs`), `StanceIntent` / `StanceStatus`, `EqsResult`, `WeaponTaskStatus`; topics `dtNavigationIntent`, `dtEqsResult`, `dtPathRequestBatch` … (`Hrot/Network/Hrot.Network.NED/AllDescriptors.cs`) |
| four seams | `IWorldQuery`, `IRaycastBackend`, `INavmeshProvider`, `IMotionModel` (`FDP/Toolkits/Fdp.Toolkits/…`); [Technical overview §5](../TECHNICAL_OVERVIEW.md) |
| a seam already has a second implementation | `Stride/Hrot.Stride.Core/StrideRaycastBackend.cs` — the raycast seam on another engine's physics |
| one process or a cluster | the editor composes every role; the cluster runs them as nodes ([Technical overview §1, §3](../TECHNICAL_OVERVIEW.md)) |
| no fixed entity pool, no allocation per frame | [Technical overview §2](../TECHNICAL_OVERVIEW.md); zero-allocation rails (`GC.GetAllocatedBytesForCurrentThread`) |
| deterministic at 1, 4, 8 threads | `scripts/stepped-hash.py --threads 1,4,8` |
| tests | 27 539 test methods in 67 test projects; 556 scenarios with machine-checked `checks.json` (counted `2026-12-11`) |
| an AI agent drives it | the HTTP debug API on every node (`GET /help`) and an MCP server ([CAPABILITIES §1](../CAPABILITIES.md)); this codebase is developed that way |
| Unreal proven | films and stills rendered by the linked Unreal client ([CAPABILITIES §1e](../CAPABILITIES.md)) |

## 6. Gaps to close before the pitch — said plainly

| gap | why it matters | lean |
|---|---|---|
| ⭐⭐ **no customer-built muscle exists yet** — the contract and the seams exist, one seam has a second backend, but no whole simulation host has been replaced | it is THE mandatory point for this customer; "you can" is weaker than "here it is" | build a small **demo host** — a minimal non-HROT muscle that answers the intent / status contract for one unit (move, stance, a sensor) — and film S5 with it running. One lane, about a week |
| the brain ↔ muscle contract is not written down as ONE document | engineers will ask for the interface spec | write `docs/CONTRACT_Brain_Muscle.md`: every intent / status pair, its topic, who writes it, its units |
| the LLM commander is experimental 🧪 | it impresses but is not product | leave it out of the video, or one line marked experimental |
| scale is town-sized with the reference muscle | they may ask | that is exactly what their own muscle solves (§1 message 1) |

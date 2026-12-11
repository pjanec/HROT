<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: the whole file — the index of every presentation material
stale-below: none
related-designs:
  - SCREENPLAY_HROT_CGF.md — the video, take by take, with subtitles (the storyboard)
  - PITCH_HROT_CGF.md — the message, the evidence for each claim, the open gaps
  - mgmt/README.md — the management deck, one sentence per slide
  - ../CAPABILITIES.md — OWNS every capability and the scenario that proves it
-->

# HROT presentation materials: an index

This is for anyone building the final presentation or video, a person or an authoring system. The materials sell **HROT** (a simulation engine for military training and analysis) to internal customers who will replace their current CGF (computer-generated forces) with it.

## 1. What exists

| deliverable | audience | what it is | where |
|---|---|---|---|
| **Detailed deck**: 32 infographics | engineers: integrators and CGF developers | architecture, interfaces, behaviour library, data model, capabilities | [`diagrams/`](diagrams/) |
| **Management deck**: 10 infographics | technical managers | the [README](../../README.md) told visually, one idea per slide | [`mgmt/`](mgmt/), indexed in [`mgmt/README.md`](mgmt/README.md) |
| **Screenplay / storyboard** for the video | engineers (the detailed story) | every take in order: its type, what is on screen, and the subtitle cards | [`SCREENPLAY_HROT_CGF.md`](SCREENPLAY_HROT_CGF.md) |
| **Pitch brief** | the presenter | the three messages, the evidence behind each claim, the gaps to close first | [`PITCH_HROT_CGF.md`](PITCH_HROT_CGF.md) (its §2 is superseded by the screenplay) |
| **Generators** | whoever edits a slide | Python that writes every SVG; change it here, never hand-edit the SVG | [`scripts/gen-pitch-diagrams.py`](../../scripts/gen-pitch-diagrams.py) · [`scripts/gen-mgmt-slides.py`](../../scripts/gen-mgmt-slides.py) |
| **Renderers** | whoever needs PNG or MP4 | headless-browser render to PNG, and frame export for the animated slide | [`scripts/render-slides.js`](../../scripts/render-slides.js) · [`scripts/render-svg-animation.js`](../../scripts/render-svg-animation.js) |

## 2. The source images

- **Format.** Every slide is an **SVG at 1600 × 900 (16:9)**. It is vector, so it scales to any size. Text is real text in the Inter font, with fallbacks to Segoe UI, Roboto and Arial. Icons are emoji, so they need a colour-emoji font when rendered.
- **Not in git.** PNG renders, screenshots and video are kept out of the repository by rule. Make them with the renderers in §4.
- **One animation.** `diagrams/06-intent-status-animated.svg` animates in a browser (SMIL). Export it as video with §4.

### Detailed deck: `diagrams/`

| # | file | slide |
|---|---|---|
| 01 | `01-brain-muscle-contract.svg` | Brain and muscle: the contract (intent out, status back) |
| 02 | `02-one-process-or-cluster.svg` | One process or a cluster |
| 03 | `03-four-seams.svg` | The brain's four seams (world query, raycast, navmesh, motion) |
| 04 | `04-bring-your-own-muscle.svg` | Bring your own muscle: the customer's environment, our tactics |
| 05 | `05-middleware-any-ig.svg` | Middleware for any image generator |
| 06 | `06-intent-status-animated.svg` | An intent goes out, a status comes back (**animated**) |
| 07 | `07-capabilities-at-a-glance.svg` | Capabilities at a glance |
| 08 | `08-command-chain.svg` | The command chain |
| 09 | `09-record-review-branch.svg` | Record, review, branch |
| 10 | `10-three-ways-to-author.svg` | Three ways to write behaviour |
| 11 | `11-editor-three-modes.svg` | One editor, three modes |
| 12 | `12-numbers.svg` | Trust, in numbers |
| 13 | `13-centralized-player-stations.svg` | Centralized mode: one server, many player stations (DPS) |
| 14 | `14-flexible-deployment.svg` | Flexible deployment: thin seats, full nodes, or both |
| 15 | `15-network-is-a-plugin.svg` | The cluster network is a plug-in |
| 16 | `16-behaviour-library.svg` | The behaviour library |
| 17 | `17-behaviour-catalogue.svg` | The behaviour catalogue |
| 18 | `18-dynamic-terrain.svg` | The world changes while the simulation runs |
| 19 | `19-tune-with-sliders.svg` | Tune a unit without programming |
| 20 | `20-standing-orders.svg` | Standing operating procedures |
| 21 | `21-utility-decisions.svg` | Utility decisions |
| 22 | `22-composed-behaviours.svg` | Behaviours composed down the chain |
| 23 | `23-aggregated-units.svg` | Aggregated units 🧪 |
| 24 | `24-ai-agent-loop.svg` | An AI agent can run the whole loop |
| 25 | `25-objectives-and-evaluation.svg` | Objectives, measures, evaluation |
| 26 | `26-self-training.svg` | Self-training and training management |
| 27 | `27-llm-commander.svg` | An LLM commands, the game AI executes 🧪 |
| 28 | `28-observability.svg` | Built to be watched: every value visible and editable |
| 29 | `29-terrain-from-osm.svg` | A terrain from any place on OpenStreetMap |
| 30 | `30-sumo-traffic.svg` | Living roads: SUMO traffic in the battle |
| 31 | `31-component-catalogue.svg` | The entity components, by family (441 types) |
| 32 | `32-component-model.svg` | How a component is stored and used |

The numbers are file order, not show order. The show order is the screenplay's (§3).

### Management deck: `mgmt/`

Ten slides in **show order**, `01` to `10`. Each slide's one spoken sentence is in [`mgmt/README.md`](mgmt/README.md).

## 3. The screenplay is the storyboard

[`SCREENPLAY_HROT_CGF.md`](SCREENPLAY_HROT_CGF.md) is the shot list, with each take described in order.

| column | meaning |
|---|---|
| **#** | take number, e.g. `4b.3` |
| **type** | 🖼 infographic (a file from `diagrams/`) · 🎬 3-D clip of a named scenario · 🖥 editor screen recording · 📷 still |
| **on screen** | what the viewer sees: for an infographic, how it builds; for a clip, what happens |
| **subtitles** | the subtitle cards, separated by `·`; one card is about 3 s |

Its sections:

1. Opening
2. Architecture, including 2.12, the data model
3. Middleware
4. The editor
4b. The behaviour library, including 4b.14, the LLM commander
5. The capabilities reel (5.1–5.10)
6. Trust and close

The [section "Making the assets"](SCREENPLAY_HROT_CGF.md#making-the-assets) says how each kind of take is produced. 🎬 clips are filmed from the named scenarios with the built-in film director through Unreal; see [`../RUNBOOK_Filming.md`](../RUNBOOK_Filming.md). Every scenario named passes its machine checks, except where a take says it is shown live.

## 4. Regenerate and render

```bash
python3 scripts/gen-pitch-diagrams.py                 # writes docs/presentation/diagrams/*.svg
python3 scripts/gen-mgmt-slides.py                    # writes docs/presentation/mgmt/*.svg
node scripts/render-slides.js docs/presentation/diagrams out/diagrams      # PNG 3200x1800 (add "1" for 1600x900)
node scripts/render-slides.js docs/presentation/mgmt     out/mgmt
node scripts/render-svg-animation.js docs/presentation/diagrams/06-intent-status-animated.svg out/frames 30 10
ffmpeg -framerate 30 -i out/frames/f%04d.png -c:v libx264 -pix_fmt yuv420p out/06-intent-status.mp4
```

The renderers need Node with Playwright's Chromium.

## 5. Rules the materials keep (keep them when adapting)

- **Every claim is real.**
  - Type names, counts and scenario names were measured in this repository on 2026-12-11.
  - Each slide's footer names its source file or design document.
  - [`PITCH_HROT_CGF.md`](PITCH_HROT_CGF.md) §5 lists the evidence for each claim.
- **Status marks mean something.**
  - ✅ means built and proven by its scenarios, 🚧 means in development, 🧪 means experimental.
  - The full list is in [`../CAPABILITIES.md`](../CAPABILITIES.md).
  - Do not drop a 🧪 or 🚧 mark when restyling.
- **The current-CGF column holds only what is known.** On management slide 5, the "current CGF" side states only what the customer told us: a fixed-size ECS and simple state machines. Do not invent its weaknesses.
- **Colours carry meaning:**
  - blue: brain and AI;
  - orange: muscle, world and terrain;
  - green: proven, judged, the record;
  - purple: the customer's own system, people, experimental;
  - grey: wire and integration.

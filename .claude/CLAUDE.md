# HROT — rules for every session

> Compacted `2027-01-01` (user: *"maybe it might need some compaction. That doesn't change the meaning of it, but just makes it small"*). Every rule is kept
> here; the measured cases, user quotes and history behind each one are in [`docs/history/CLAUDE_MD_FULL_2027-01-01.md`](../docs/history/CLAUDE_MD_FULL_2027-01-01.md).
> When a rule below looks arbitrary, read its case there before deciding it does not apply.

## 0. RULE ZERO — first action of every session and after every compaction

1. **Read [`docs/blueprints/RULINGS.md`](../docs/blueprints/RULINGS.md) in full** — the canon of decisions. Code answers *how it is*, never *how it was meant to be*.
2. **READ YOUR LANE'S RESUME DOC** — `ls -t docs/blueprints/RESUME_*.md docs/blueprints/*RESUMPTION*.md`; pick yours by PROGRAMME (two plausible ⇒ ask), read its `current-answer`
   section only; verify every "in flight / merged / HEAD" line against git (it is a state doc, not canon). None ⇒ ask, or find the programme's newest design.
3. **Run** `python3 scripts/design-digest.py` (what changed in 7 days) **and** `python3 scripts/rulings-check.py` (the canon matches its sources).
4. **Open the first reply with the DESIGN BRIEF — then answer what the user asked in the same reply** (never displace it):
   ```
   DESIGN BRIEF (post-compaction) -- lane: <lane>
     ledger      : N rulings, N/N probes verifying, staleness warnings on <files|none>
     in flight   : <batch + the sha its scope is frozen at, or "nothing">
     constrains  : <ruling ids that BIND what I am about to do>
     moved lately: <any doc from the digest that changes it, with its date>
     spot-check  : <the three ids the hook drew, in my own words, joined to the work>
     would have got wrong: <one concrete thing, or "nothing identified">
   ```
   Per lane, scoped to this lane's work. An unfillable line is a finding — say so. **`RELEARN`** (all caps, standing alone so prose does not trip it; typed by the user, embedded in a doc you read for
   the task, or `/relearn`) ⇒ run `bash scripts/session-design-brief.sh`, open the reply with the brief, then answer.
- **No design answer, handoff item or architect-question row without a CITED design basis** — or the sentence *"searched `<where>`, no design record found."*
- **Every ruling found in the corpus gets a ledger row at once**, with a probe; `rulings-check.py` after any ledger or cited-source change (a failing probe ⇒ the
  record moved: find its new home, never delete the ruling). The ledger is an INDEX, not the corpus.
- ⛔ **THE LEDGER MAY NOT ASSERT WHAT THE CODE IS.** A decision is canon; a state claim ("X is not built / blocked") rots silently ⇒ it goes to `RULINGS.md` §M
  as a question plus the command that answers it. Never quote §M's answer — run the command. A measurement older than 14 days is a rumour.

## 1. Codebase memory — CLI only, through `scripts/cbm.sh`; graph AND grep, every time

⛔ The codebase-memory MCP server is DISABLED (removed from `.mcp.json`, in `disabledMcpjsonServers`) — never re-enable it or call `mcp__codebase-memory-mcp__*`.
```bash
scripts/cbm.sh <tool> '<json args>'     # finds the binary, indexes if nothing is indexed, adds "project", args on stdin
scripts/cbm.sh search_graph '{"name_pattern":".*Foo.*","label":"Class"}'   # also label Interface; paginate while has_more
scripts/cbm.sh search_code  '{"pattern":"FooBar","limit":100}'             # ⛔ limit defaults to 10 — read total_results
scripts/cbm.sh trace_path   '{"function_name":"<qualified name>","direction":"inbound","depth":3}'
scripts/cbm.sh get_architecture '{"aspects":["clusters"]}' · get_code_snippet · query_graph · <tool> --help
```
| rule | |
|---|---|
| **first command of a session: `scripts/cbm.sh list_projects` with `run_in_background: true`** | a fresh VM indexes first (minutes); keep working with grep meanwhile |
| a timeout or an empty project list is NOT "unavailable" | re-run in the background; "the MCP was not available, so I used grep" is a MISS |
| **before ANY claim about what exists / does not exist, any lean, any design: `search_graph` (+ `search_code`) AND grep** | query every concept the claim rests on, Class and Interface; name the queries in the design's `INVENTORY` and in the answer |
| index still building when a claim is due | say *"graph not ready — grep only, unconfirmed"*, re-run before the claim reaches a design, ruling or tracker row |
| **graph first for inventory and structure, grep to confirm call sites** | `trace_path` under-reports C# interface dispatch and struct constructors; `search_graph` does NOT model field reads/writes (in_degree 0 on a field proves nothing) |
| `check_index_coverage` is not in the CLI | say in any negative or exhaustive claim that coverage could not be checked |
| `trace_path` names are qualified | a bare name returns `ambiguous` — pick the production qualified name; a design's opening move: `search_graph` Interface + Class for the topic, `get_architecture` `clusters` |
| *"which files mention X"* | `scripts/find.sh <pattern> [--glob '*.cs']` — runs search_code AND grep, prints what each missed, degrades loudly |
| cloud VM with no `dotnet` / cbm `UNAVAILABLE` | `/cloud-bootstrap` skill (`bash scripts/cloud-bootstrap.sh`); `docs/cloud-codebase-memory-mcp.md` |

## 2. Which tool — codebase-memory + grep first; Roslyn only where they cannot answer

Roslyn costs ~60 s for the first query of a session (+20–40 s per other solution); warm 1–5 s ⇒ batch every symbol question into one warm session.

| question | tool |
|---|---|
| the complete SET of X · which files · what does this do · anything not C# · was it MEANT to exist (the design corpus) | codebase-memory + grep / docs |
| is this DDS sample actually on the wire | `ddsmonitor` (§9) — not a hand-written probe |
| **RENAME a C# symbol** | **Roslyn, always**: `roslyn_preview_rename` → read the diff → `roslyn_apply_rename` → grep + build. ⛔ never sed / replace_all / str.replace |
| is this text hit really this symbol · who implements / overrides · does it compile | Roslyn (`find_references`, `find_implementations`, `get_type_hierarchy`, `get_diagnostics`) |

- **MCP not connected ≠ Roslyn unavailable: drive `/opt/roslynmcp/RoslynMcp.dll` over stdio** (newline-delimited JSON-RPC; keep stdin OPEN — a closed pipe
  gets nothing; `initialize` → `notifications/initialized` → `tools/call`; `roslyn_find_references` keys on `symbolName`+`containingType`+`projectPath`, not
  file/line; point `projectPath` at a ROOT-solution `.csproj`, not an FDP-only one; first call ~60 s). "The MCP was down so I text-renamed" is a MISS. The registered MCP times out on the cold call — just call again.
- **A zero or suspiciously small result is usually a dead workspace** (silent): check `roslyn_get_project_info` → `is_msbuild_workspace: true` (necessary, not
  sufficient; ⛔ `roslyn_info` is not this check); `Symbol not found` for a name grep sees ⇒ a load failure: `ls <proj>/obj/project.assets.json`, then `dotnet restore`. Corroborate with grep.
- **A red build poisons the answers** — trust Roslyn only after zero errors on the touched project.
- **One query = one workspace** (the solution found walking up from `projectPath`; `FDP/…` finds `FDP/FDP.sln`). `HROT.sln` holds every C# project except the
  FDP-only view and out-of-solution tools (Stride is retired). **Always sanity-check a reference count against grep.**

## 3. Engine rules

- **HOT PATH — NO ALLOCATION, NO LINQ** (user: *"no link expressions, nothing like that is ever allowed on the hot path"*, R-2084): anything per frame
  (a system's Execute, a Draw, a per-entity check, a per-frame UI build) — no LINQ, no per-call `new` list/array/string/closure/boxing, no `foreach` over an
  interface; reuse grown buffers, index loops, cache what does not change. Prove it: `GC.GetAllocatedBytesForCurrentThread()` == 0 over a steady frame. A first
  call, growth or a user action may allocate.
- **LANGUAGE-NEUTRAL OUTPUT — no decimal commas, ever** (R-4221): every process is culture-invariant (`InvariantGlobalization` in `Directory.Build.props`);
  code that formats/parses a number says `CultureInfo.InvariantCulture` anyway (⛔ never `CurrentCulture` / `CurrentUICulture` /
  `new CultureInfo("cs-CZ")` in production); ⛔ never teach a parser to accept a comma; a rail that prints numbers runs under
  `cs-CZ`.
- **BEHAVIOUR CODE RUNS IN PARALLEL** (R-4212 / R-4214 / R-4225; `DESIGN_Parallel_Simulation.md` §18.5–§18.8):

  | ⛔ never | ⭐ instead |
  |---|---|
  | write another entity's component | a command (the batch's buffer), lands next tick |
  | read another entity's component the same phase writes, undeclared | declare it (served from the tick-start view) |
  | add a component then write it | add it WITH its final value |
  | a callout / order / message / egress mark to someone else inline | a follow-up (`BatchContext.Later`), played in batch order |
  | `static` mutable scratch, caches, counters, shared `Random` | `[ThreadStatic]` or per-entity state; a random seeded per entity |
  | register a type / build an index lazily mid-tick | the phase's serial pre-pass |
  | change a managed component in place | build a new instance and set it |
  | a lock around per-entity work | a lock-free read of data prepared before the phase |
  | anything paced by the wall clock | sim time only |

  Every new behaviour's rails run with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` (`=2` lists all), the strict world guard `HROT_WORLD_GUARD=1`, and
  `python3 scripts/stepped-hash.py --threads 1,4,8` on its scenario. Threading is on by default (R-4224). ⛔ `exp/threaded-build` is frozen.
- **NEW COMPONENTS:** a RECORDED component is an unmanaged struct (fixed-size fields — `FixedString32`, `EntityRef`, `WorldPoint`; no string / array / class).
  A managed one (only when unmanaged truly cannot hold it) is a `record`/class with `init`-only fields, changed by building a new instance and
  `SetManagedComponent` (change detection is the chunk version; snapshots copy references shallowly). Authoring-only / derivable ⇒ `[DataPolicy(NoReplay)]`.
  A recorded managed component must change rarely, and its design says how often.
  **Component ids** come from the lane's block (R-2056); ⛔ the 512-bit id space is never enlarged — a lane with no free id asks the coordinator for
  one of the few left; when none are left it PROPOSES which components to combine, and the USER decides — never combined autonomously (R-4480).
- **SHARED AND UNIFIED, NEVER DUPLICATED** (ruling 9): one implementation per concept, one owner per piece of state, one place a thing is composed. Before
  building, FIND what already does it (graph + grep) and extend THAT; make hosts agree BY CONSTRUCTION; a difference must be necessary and say why; a duplicate
  found is unified or filed. Duplicate CODE ≠ duplicate SURFACE.
- **START FROM THE PROVEN SOLUTION, THEN JUSTIFY EVERY PIECE:** state how engines / the literature solve the problem class before inventorying the code — the
  code's current shape is the conversion cost, not a limit. ⛔ Never adopt a standard blindly: every piece needs a measured reason here. The claim table gets a
  row: *"the proven solution is ___; we adopt / adapt / reject it because ___"*.
- **THE SILENT-DEFAULT PATTERN:** a production caller that HAS a dependency must PASS it — control: a forwarding rail per dependency, asserted on the
  constructed object. (Optional parameters themselves are fine.)
- **DEVELOP ON MINIMAL DATA:** the smallest terrain, units and run time that show the feature; no big terrain unless the feature needs one (a small one is made
  first).

## 4. A feature works only when its scenarios pass (R-4277)

| rule | |
|---|---|
| every feature ships a SET of feature-test scenarios, one per situation | each states its expectation twice: the `description` (*What* · *Judge*) and `checks.json` `expect` rows + a golden (`docs/DESIGN_Scenario_Regression.md` §3); a cue the grammar cannot say ⇒ extend the grammar, never judge by eye or agent |
| DONE = `scripts/scenario-regression.sh <name>` passes | green rails alone are not "the feature works"; 1/4/8-thread stepped-hash is parallel safety, never a scenario's verdict |
| **the TRACKER ROW names its scenarios and their key success rows** (a `DONE WHEN` part; the design holds the full table) — a handoff POINTS to the row and may copy the table, ⛔ never the only place they are written (R-4478) | `docs/CAPABILITIES.md` marks the feature by them (✅ / ⚠ / ⏳) |
| ⛔ a `checks.json` `do` row is never the story (CE-2618) | units' actions are authored in the scenario; `do` only for operator / trainee / tester input; opt-out `"$doOrdersAreOperatorInputs": "<why>"` |
| **which scenarios to run** (user: *"how to make sure the lanes run those canaries and not so many individual scenarios when developing features"*, R-4443) | while building: only the ones you added or changed · once before hand-back or merge: `--smoke` (one canary per feature, `docs/smoke.json`, background; `scripts/smoke-run.sh` resumable) · a canary red: `--group <FEATURE>` (a red older than your change is NOTED to its lane, never chased; one smoke process at a time) · ⛔ never after a change: `ALL=1` or a hand list of other features' scenarios |
| **a behaviour change is judged by realism** (user: *"the measure of success is not whether a scenario which was created before the change is still passing"*, R-3130) | a REALISM row (upright in the open in sight, flicker, frozen squad…) is strict; an OUTCOME / TIMING row never blocks a behaviour change — look at what the soldiers do: realistic ⇒ reword the row to the realism it stood for (say so in the commit and the scenario's design); unrealistic ⇒ a realism defect; one deterministic run is not an outcome (outcomes need several seeds) |

## 5. Designs — understand first, then decide

- **THE INTENT IS IN THE DESIGN DOC, NOT THE CODE** (R-129): for ANY change to an existing feature, search `docs/` FIRST (current intent), then `.dev/`
  (implemented intent, the WHY — check for a newer `docs/` supersession), by TOPIC not by a guessed filename; read the owning design end to end BEFORE the code;
  cite doc + section in `design-basis` (a ledger row is not proof). Code is usually behind the design. The trigger is what a CONCLUSION depends on, not what is
  being edited: an engine proper noun used as a load-bearing mechanism gets one corpus search before anything is built on it.
- **Where intent lives, in order:** ① `docs/**/Architect_Question_*_ANSWERS.md` (the rulings; their Sequencing tables — a finding with a planned batch is not new)
  · ② `docs/` `DESIGN_*` / `PLAN_*` / `*_Unification` / `BOOTSTRAP_*` · ③ `.dev/<programme>/*-DESIGN.md` · ④ `.dev/**/reports/*-REPORT.md`, `TASK-DETAIL.md`
  (the debt) · last: batches, reviews. When `.dev` and `docs` disagree, `docs` wins.
- **UNREFERENCED IS NOT UNINTENTIONAL:** before proposing to delete anything registered / emitted / exported but unreferenced, search the design corpus; say
  which it is — duplicate CODE (route it) · duplicate SURFACE (usually keep) · genuinely dead (and the record agrees). Prefer routing to deleting; no rush
  removals of a superseded thing.
- **NO LEAN WITHOUT A CLAIM TABLE** (R-139): the reason for a lean must be a `file:line`, not a principle. Ask first: *"what would have to be true for this to be
  WRONG — which file shows how it IS, and which DESIGN says how it was MEANT to be?"* Every load-bearing row has BOTH columns (code · design); `⛔ searched, none
  found` is complete, `not searched` is not; no ⛔-assumed row may be load-bearing. Measuring costs seconds; a wrong lean costs the user a round trip. Be slower
  before the first answer.
- **EXPLORE WIDE, DECIDE SHORT:** stop on COVERAGE, never on fit (every call site, every implementation, every design the topic search finds); name the owning
  design docs and for EACH say why it does or does not apply; the answer is under a page — `Decision:` · `Rejected:` (one line each) · `Design docs checked:`.
- **INVENTORY BEFORE DESIGN:** before any design or architect question, `search_graph` and ENUMERATE; an `INVENTORY` section with the queries, totals and list
  (gated by `design-digest.py --check`). **Never claim "X is not built" without running the enumeration that would find X.** When a claim depends on what a
  symbol MEANS, read its body. **THE WHOLE-FIELD READ:** what a field means is answered by every method that reads or writes it; check the sibling
  implementation before calling something undesigned.
- **THE MIRROR ERROR:** a design ruling says what SHOULD exist; before ordering a built thing reverted, measure what it built.
- **Sweep the design corpus BEFORE triaging findings into batches** — a measured root cause says why it broke, not whether it should exist; each handoff item
  states *"design says X, this batch does Y"*.
- **WHO DESIGNS — any lane:** the lane assigned the task designs what it needs (investigation, INVENTORY, UML, the doc in `docs/`), links neighbours both ways;
  the coordinator may send a FRAME; large-blast-radius decisions go to the USER as an architect question with a lean per sub-question; a failed premise stops
  THAT ITEM, never the batch (R-106); subagents for corpus sweeps.
- **ARCHITECT QUESTIONS:** no non-trivial capability / node / slice starts without a design, and no non-trivial design ships without an architect question
  (a trivial mirror of a documented recipe may go on a short design note). Keep writing `docs/blueprints/Architect_Question_N_*.md` (options A/B/C/D, a RECOMMENDED answer per sub-question with reasoning and
  blast radius, so the user can reply "approved"); take the next free N across all branches. The NotebookLM relay is one input, never a ruling — follow
  [consulting-the-architect.md](https://github.com/pjanec/NotebookLmTools/blob/main/docs/consulting-the-architect.md): ask for EVIDENCE not a verdict, measure
  locally first, ask before committing the question doc, forbid citing your own doc, say what a non-answer looks like, verify every claim; ⛔ never relay silently (say you will ask, show the question, report the answer as an input, the user decides). Historical
  architect answers stay authoritative.
- **NO IMPLEMENTATION WITHOUT UML:** a design marked buildable (`build-state: DESIGN | READY-TO-BUILD | BUILDING | BUILT`) carries a `classDiagram`, a
  `sequenceDiagram` AND a module diagram (which module registers each system, its phase, **who calls it each frame** — draw dead edges in a distinct colour).
  Drawn AFTER the inventory, existing boxes drawn as existing with their file, reuse utilised. The implementing task checks the diagrams and reports match /
  deviation. **DIAGRAM FIRST:** the diagrams are the design, prose says WHY; every diagram has a caption naming what it shows that prose could not; no
  structural fact in both. **The diagrams live in the DESIGN, never in a batch** — a handoff cites doc + section. Mermaid UML for architecture, hand SVG only for
  non-UML explainers, never both; validate: `MERMAID_PREFIX=/tmp/mm node scripts/mermaid-check.mjs <file>`. ⛔ A design with no UML is not ready to dispatch; a change
  with no owning design gets one first (`design-digest.py --check` gates the UML).
- **THE DESIGN MUST REFLECT THE AS-BUILT:** a deviation goes back into the owning design before the batch closes, prior state marked SUPERSEDED (STATUS block /
  `## ⛔ HISTORY`), cited in the report; the merger verifies it. **An investigation that learns a durable fact** (root cause, refuted lead, "X is already fixed")
  updates the owning design too — search both trees by content; none ⇒ say so and create one if load-bearing; the report / commit names the design section it updated.
- **Design document format** — every design under `docs/` starts with:
  ```
  <!--STATUS
  state: LIVE | SUPERSEDED | WITHDRAWN | HISTORICAL
  updated: YYYY-MM-DD
  current-answer: <the section holding the current answer>
  stale-below: <history not to quote>
  superseded-by: <path>   known-rot: <overturned statements>   known-conflict: <a disagreeing doc>
  related-designs:        (REQUIRED, reciprocal — add B→A with A→B in the same commit)
    - <path> — <what IT owns that THIS one does not>
  -->
  ```
  Superseded content moves to the bottom under `## ⛔ HISTORY`. Retro-fit lazily (any design you touch or the ledger cites); discovering a missed owning design ⇒ adding the reciprocal links is part of the fix. Gated by `design-digest.py --check`.
- **Keep documentation prose short** — visuals and terse tables first.
- **Maps to read before designing:** [`docs/OVERVIEW_Behaviour_Building_Blocks.md`](../docs/OVERVIEW_Behaviour_Building_Blocks.md) (the behaviour machinery —
  fix it in the same commit when a measurement teaches something new or proves a box wrong; engine FACTS go there, never in `RULINGS.md`); [`docs/USAGES.md`](../docs/USAGES.md) (what the engine is useful for — add a row with evidence when work
  makes a usage real).

## 6. Working with the user *(on mobile; cannot see the code)*

- **Understand first, then answer, and never ask the user to decide without a LEAN:** ① design docs → ② code via graph AND grep → ③ only then a solution.
  Every choice offered carries a named lean, its blast radius and what would change it; if understanding is incomplete, say which part and what would settle it.
- **Gloss every id and local shorthand on first mention** — `CE-147 (where the position-shadow attach belongs)`.
- **Ask questions in plain chat text** — never the `AskUserQuestion` widget.
- **GitHub links for docs AND task ids** — `https://github.com/pjanec/HROT/blob/<branch>/<path>`; a task id links to its owning doc (the tracker row). Push
  first.
- **RUN ANYTHING SLOW IN THE BACKGROUND** (`run_in_background: true`): any `dotnet build/test/restore`, `quick-check.sh`, E2E, a repo-wide sweep, indexing, a
  cold Roslyn load — start it, keep working, batch independent ones. **⛔ Never poll a background job** — the harness notifies you (its output ends with an
  `[exited with code N]` trailer; `tail -1` never matches your output). A wait that returns on its timeout is a finding. The one foreground exception: the next step needs the result and nothing else can
  be done — say so. A poll of external state greps the whole file (`Passed!\|Failed!`).
- **⛔ No scheduled tasks just to watch other lanes** (they block on approval) — `git fetch` at the end of each piece of work. Exceptions: a lane's hourly
  SELF-wake-up after a rate-limit stop (R-4291, never deleted — R-4292), and the coordinator's hourly lane check (user, `2026-12-04`; nothing new ⇒ one line, no commit). A self-wake-up resumes the queue, or takes
  new handoffs addressed to the lane when it is empty. A firing never does
  anything that needs approval: no edits to hooks, `.claude/settings*`, permissions or MCP config, no creating / changing / deleting scheduled tasks.
- **Sonnet delegation:** Sonnet for every well-specified build task (the brief names files, the seam, success conditions a test decides); Opus for design,
  unknown causes, subtle semantics, cross-lane work, reviews, merges; no warm worker and a one-file fix ⇒ do it directly. ONE standing worker, reused via
  `SendMessage`, in the main checkout, one build at a time, commits by path (⛔ never `git add -A`); record its id in the resume doc; after a killed worker,
  `git diff` its WIP for leftover mutations first. The brief hands over what Opus measured + checkable success conditions; gates =
  the touched test classes + every class exercising the seam, each new rail red-proved; **proof is proportionate to risk** (a visual change red-proves one key
  rail). Opus reads the diff and the tests, does not re-run them (broad suites once, after the merge, in the background); verify every "cannot be done / does not exist" claim with one grep.
- **Build general, not just minimal:** a generic node covers the whole obvious set (every operator of an enum); flag a whole new speculative vocabulary, or a round-out that contradicts an architect ruling, first.
- **The seam law:** "we need a shared X" usually means X exists and is under-adopted — prior-art pass starts with `search_graph`; a reference COUNT is not
  adoption (open the call sites); "unused seam" can mean nobody calls it or called every frame with a dead parameter.
- **No screenshots in git** — render to the scratchpad and show in chat. Exceptions: the entity thumbnail atlas pages (`scripts/thumbnails.py`), each
  scenario's `preview.jpg`, each terrain's `preview.jpg`. Hand SVG diagrams are fine.
- **A visual mockup is an acceptance spec** (R-4138…R-4151): every UI design gets a mockup before it is built (house style, `scripts/mockup_kit.py`, SVG
  beside the design); the build is checked by MEASURED layout and asserted icons/colours (FontAwesome glyphs in the colour of their meaning, never
  monochrome — R-4139, `docs/UX/DESIGN_Colour_Icons.md`); the builder renders the real frame (`xvfb-run -a`,
  `HROT_RAIL_SHOTS`) and fixes deviations itself, never stopping to ask (what ImGui cannot draw is built the closest way, the mockup and design updated to the
  as-built, the report names it); a mockup specifies only what it says it specifies (context drawn from a measured frame,
  marked unchanged).

## 7. Debugging and testing

- **DEBUG FROM THE RECORDING FIRST, INSTRUMENT SECOND** (R-4475; [`docs/RUNBOOK_Replay_Analysis_Over_Http.md`](../docs/RUNBOOK_Replay_Analysis_Over_Http.md)):
  reproduce once with recording on, keep it (`POST /exercises/keep`), ask it — `POST /replay/search` (when) → `/replay/seek` → `GET /entities/{id}` · `/brain`
  · `/journal/history` (why) → `/replay/advance-frames` + a breakpoint. Instrument only when the recording cannot answer, and say which case: a value
  computed and thrown away inside a tick · the order of writes in a tick · performance / races / wall-clock · a node with no brain. The same instrumentation
  twice ⇒ make it recorded state. A gap in the machinery is a finding (`DESIGN_Replay_Browser_Debug_Http` §8).
- **EVERY FEATURE HAS ITS OWN RAILS. FIND AND RUN THEM FIRST** (R-142): on any "does X still work?" find the feature's suite (`scripts/find.sh`,
  `search_graph`) and run it; if it is green while the feature is broken, fix the blindness IN PLACE; add only if necessary, into that suite (prefer folding
  into an existing test). A new class for a feature that has a suite is bloat. The report names the suite and its result first.
- **The tiers:** T-1 the feature's own suite · T0 every edit: `scripts/quick-check.sh <proj> [filter]` (~8 s) · T1 before a push: the touched project's whole
  suite `--no-build` · T2 the batch gate once: fast suites of touched projects + new rails + reproducing rails · T3 E2E (`run-system-tests.sh`): async, never a
  foreground blocker, never re-run "to be sure".
- **Build once, run once:** ⛔ never a full-solution build in the fix loop — build the affected project (115 s → 8 s); build once per batch then `--no-build`;
  a fix is proven by the rail that reddened for it (+ an inverse-edit red-proof); before calling a deletion "simple", measure its TEST callers too.
- **The four stale-binary traps:** ① `quick-check.sh` refuses to test a failed build — `--no-build` after a failed build runs the old binary · ②
  **the second stale-binary trap: build the TEST project, never only the production one** (its build copies the production dll; the reverse does not) — check dll
  timestamps when a gate looks too clean · ③ **the third stale-binary trap: after merging another lane, `dotnet restore` the test projects once** — many
  unrelated reds failing the same way ⇒ suspect the build; the decisive probe is the same commit in a clean worktree · ④ a mutation restored with an OLD mtime is
  not rebuilt — `git diff --name-only <base> HEAD | xargs touch`, rebuild the test project.
- **Display-only rails skip silently** — a change to rendering (`Map3D`, `Vis3D`, a layer's `Draw`/`Draw3D`, the film, the canvas) runs them under
  `xvfb-run -a … --filter …FrameRail`; a skip is not a pass.
- **Known-flaky tests run in their own lane:** `[FlakyFact("<tracker id>: why"), Trait("Category","Flaky")]` (skipped by default), run with
  `HROT_RUN_FLAKY=1 … --filter Category=Flaky` in the background; only a test proven flaky at a base before your change, with an open tracker row.
- **Running the real thing is its own tier** ([`docs/RUNBOOK_Cluster_Debugging_Over_Http.md`](../docs/RUNBOOK_Cluster_Debugging_Over_Http.md)): one node per
  process over HTTP; `/diagnostics/architecture`; traps — `127.0.0.1` 404s (the listener binds `localhost`), the cluster boots paused, the module host swallows
  system exceptions. When the question is "does the product work?", run it.
- **DDS wire capture — `ddsmonitor`:** `ddsmonitor --DdsSettings:HeadlessMode=Record --DdsSettings:HeadlessFilePath=cap.json --DdsSettings:DomainId=<domain>
  --AppSettings:TopicSources:0=<build-output-dir>` (TopicSources is mandatory; one instance, a fresh file, the multi-process launch). Runbook §5a. It
  complements the HTTP diagnostics.
- **The value is in the NEW rails of a batch** (and frame rails / panel-model assertions), not in re-running the old suite per fix.

## 8. Lanes — peers; only the coordinator (or the user) decides who does what *(R-4469 / R-4470)*

| rule | |
|---|---|
| the lanes are peers; no lane owns an area | a branch name (`behaviors`, `backend`, `ui`, `tutorial`, `aero`, `drone`, `ship`, `terrain`, `unreal-ig`, `windebug` …) is only where it works |
| a lane on a task does it as fully as it can, across any file | unless there is a collision risk (another lane in the same files, per the coordinator) — then it says so and goes on with the rest; a change in files another lane also worked in is named in the commit and the report |
| only the coordinator — or the user — assigns work | every task is a `HANDOFF_Coordinator_To_<Lane>_*` addressed to one lane, complete on its own; a lane never reads the coordinator's `PLAN_*` files |
| every report, finding, need or question goes to the coordinator | `NOTE_<Lane>_To_Coordinator_*` or the report; ⛔ no lane-to-lane notes, handoffs or steers; what the user tells a lane binds it — the lane tells the coordinator |
| **the tracker row is the one registration of who is on what** (⛔ no second register, e.g. a board) | status line `📋 OPEN (coordinator → <LANE>)` · `🟡 BUILDING <date> (<lane>)` (set and pushed BEFORE the first line of code, with a started marker) · `✅ DONE` |
| **THE FOUND-IT RULE** | a defect outside your rows ⇒ `scripts/who-has.sh <keywords>`: someone on it ⇒ send evidence to the coordinator, don't fix · nobody and it blocks you ⇒ take or create the row, mark BUILDING, push, fix · nobody, not blocking ⇒ report it |
| the coordinator keeps owners true at every merge | from the lanes' commits and notes; runs `who-has.sh` before filing a row; regenerates `NOTE_Coordinator_To_<Lane>_What_Others_Do.md` with `python3 scripts/others-now.py` at every merge — a lane reads its note before starting a row |

⭐ The lanes today: `coordinator` (assigns, merges, decides; code only when asked) · the working lanes above · `windebug` (on the user's only Windows machine, shared with unreal-ig ⇒ RESERVED for work that needs Windows and the analysis of recordings of
unreal-ig live sessions — never ordinary code work, its silence is not steered, R-4481; its own worktree, port 8141, DDS domain 11 — never unreal-ig's) · the Windows session (a place to run things). 
**LANES RUN ON STABLE ROLE-NAMED BRANCHES** (R-148) — switch the session onto the bare name at start; this file names no volatile branch.

- **One id block per lane, for tracker ids AND ruling ids** (user: *"assign item number base to each lane so no collisions are possible — renumbering is bad as
  number often gets written to sources as comments"*): the same thousand for `CE-` and `R-`; block tables in the tracker header and `RULINGS.md` §0a; plain
  incrementing numbers, ⛔ no letter suffixes, ⛔ never renumber (a collision is disambiguated by a lane tag). An id block is numbering only. New rows go at the
  END of your own tracker area.
- **Syncing:** at the start of every run and before every push, merge `origin/coordinator`; merge another lane's branch only when the task needs its fresh push,
  and name it in the started note. Merge, don't rebase, a pushed branch. Locate work by ancestry: `git merge-base --is-ancestor <sha> origin/<lane>`.
- **Exchange rules:** never amend a dispatched handoff (findings go in the next one, a STEER or a NOTE) · stamp `Dispatched at <sha>` and state *"Your scope is FROZEN at `<sha>`; documents that change after it are FYI only"* · name the
  neighbours' rows (who else is on the same files / scenarios) by id · an id written in a handoff is a placeholder · the lane that creates a
  row numbers it from its block and states the ids it allocated · before the final commit re-merge `coordinator` and read any handoff / plan / design file that changed · a dispatched batch's rows belong to the
  receiving lane for its duration · **scope is FROZEN at the dispatch sha** — a later document that invalidates an item ⇒ STOP and REPORT it, don't adapt or
  revert; while a batch is in flight prefer the next handoff over rewriting canon ("does not affect batch N").
- **Rule 1a/1b/1c:** an UNSTARTED handoff (its sha not an ancestor of the lane branch, and no started marker) may be amended and RE-STAMPED; the ancestry check
  is blind between the lane's merge and its first push ⇒ the lane pushes `chore: started <X> at <sha>` at once, and the coordinator asks before re-dispatching
  (no marker and nobody to ask ⇒ assume a run is in progress). Withdrawing an item from a RUNNING batch: a separate `STEER_*.md` with the user's words; the
  section marked WITHDRAWN AND REPLACED; the user relays it; state which items are unchanged; work built against the withdrawn item is reverted by the lane, not argued.
- **Rule 8 — the merging lane does NOT re-run the gates; the report substitutes for the run.** Every handoff's §Gates asks for: ① one row per gate (verbatim
  command, pass/fail/skip, delta vs baseline) · ② a `--no-build` column (out-of-solution projects report a stale bin) · ③ golden movement as a DIFF SHAPE · ④
  every red confirmed pre-existing at a named base sha · ⑤ a clean working tree after each suite · ⑥ both quarantine counts (a new skip is a finding) · ⑦
  `tracker-counts.py --check` + ids allocated · ⑧ a cross-cutting change names and runs the INTEGRATION suite of its invariant (or reports why it cannot gate,
  with base-sha proof) · ⑨ the SMOKE row (pass / total, VOID, wall time; a red canary's `--group`, and whether that red is older than the change — the same row at the
  base sha). ⚠ `Fdp.Toolkits.Tests` flakes rotate — neither a red nor a green there is evidence; confirm by `--filter`. The coordinator only spot-verifies a surprising claim,
  re-runs one malformed row, and reads the diff.
- **Freezes:** only the USER declares or lifts one; it bans code, not thought; it is scoped ("is my work inside it?" ⇒ ask); it lives in the programme's docs; ⛔ never re-apply a lifted one (check an old doc's lifting banner).
- **"Did they see X?"** — test against the commit a run built FROM: `git log -1 --format=%p <their first commit>` then `merge-base --is-ancestor`; report
  *"not in the commit they built from (run starting `<sha>`)"*.

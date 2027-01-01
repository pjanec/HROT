<!--STATUS
state: HISTORICAL
updated: 2027-01-01
current-answer: none — the live rules are .claude/CLAUDE.md; this is its full text before the 2027-01-01 compaction, kept for the measured cases, user quotes and history behind each rule
-->

# CLAUDE.md — the full text before the compaction of 2027-01-01

> The user, `2027-01-01`: *"check the size of the Claude.md … maybe it might need some compaction. That doesn't change the meaning of it, but just makes it small."* ⇒ `.claude/CLAUDE.md` keeps every RULE; the cases (📌), the measurements and the HISTORY that explain WHY each rule exists live here, unchanged.

## Codebase Memory — **CLI ONLY, through `scripts/cbm.sh`** *(user, `2026-10-20`)*

> 🔒 **User, verbatim:** *"pls disable codebase memory MCP server as its use keep asking for permission blocking your autonomous
> operations; and update claude.md to always use CLI version only."*

⛔⛔ **The codebase-memory MCP SERVER IS DISABLED** — removed from `.mcp.json`, listed in `.claude/settings.json`
`disabledMcpjsonServers`. ⛔ Do NOT re-enable it and do NOT call `mcp__codebase-memory-mcp__*` tools (they are gone, and any
that reappear still prompt). ⭐⭐ **Every graph query runs through Bash:**

```bash
scripts/cbm.sh <tool> '<json args>'          # finds the binary, indexes the repo if nothing is indexed, adds "project", passes args on stdin
scripts/cbm.sh search_graph '{"name_pattern":".*Foo.*","label":"Class"}'
scripts/cbm.sh search_code  '{"pattern":"FooBar","limit":100}'
scripts/cbm.sh trace_path   '{"function_name":"<qualified name>","direction":"inbound","depth":3}'
scripts/cbm.sh <tool> --help                 # the tool's own flags
```

⭐ **The rules below are unchanged — only the CALLING CONVENTION changed.** Wherever this file says `search_graph(…)`,
`trace_path(…)`, `get_code_snippet(…)`, `query_graph(…)`, `get_architecture(…)` or `search_code(…)`, it means
`scripts/cbm.sh <that tool> '<json>'`. ⇒ ⛔ **"the MCP was not available, so I used grep" is a MISS** — the CLI always is.

**MANDATORY: use the codebase-memory graph (via `scripts/cbm.sh`) FIRST — before reading files, before making code
changes, and before asserting anything about what exists in this codebase.**

This rule applies to every request involving this codebase.

### ⛔⛔⛔ IMPERATIVE — graph AND grep, every time; a slow index is NEVER a reason to skip *(user, `2026-10-25`)*

> 🔒 **User, verbatim:** *"pls update cloude.md to make you really use the codebase memory in addition to grep and an imperative, not
> just a free choice, and not giving up easily if indexing takes a while"*

📌 **The miss that produced this, `2026-10-25` (ui, Brain View design):** the first `scripts/cbm.sh` call ran in the FOREGROUND on a fresh
VM, hit the 120 s tool timeout while the repo was still indexing, and **every later question in the session went to grep alone.**
Cost, measured the same day: a design proposed a NEW `BehaviourStateReader` beside the existing **`OccurrenceSlotCatalog`** (CE-2288), and
a reply told the user *"there is no C# hot reload for behaviours"* while **`AiHotReloadCoordinator` + `FbtAssemblyHotReloader`** swap
`Hrot.AI.Behaviors.dll` live. ⇒ both were one `search_graph` away; the user caught them.

| ⭐ the rule — no exceptions | |
|---|---|
| ⭐⭐⭐ **FIRST command of every session: `scripts/cbm.sh list_projects` with `run_in_background: true`** | ⛔ never in the foreground — on a fresh VM it indexes first (minutes) and the foreground timeout kills it. ⭐ Keep working with grep while it runs; the notification says when the graph is up |
| ⭐⭐⭐ **a timeout or an empty project list is NOT "unavailable"** | ⭐ re-run it in the background and keep going; ⛔ never conclude "the graph does not work here" from one cold call |
| ⭐⭐⭐ **BEFORE any claim about what EXISTS / does not exist, any lean, any design: run `search_graph` (+ `search_code`) for the topic AND grep** | ⛔ grep alone is a defect, not a choice. ⭐ Query by every concept the claim rests on (e.g. *reader*, *writer*, *reload*, *history*), `label: Class` and `Interface` |
| ⭐⭐ **if the index is still building when a claim is due: say so in the reply** (*"graph not ready — grep only, unconfirmed"*) **and re-run the graph queries when it is up, BEFORE the claim reaches a design or a commit** | ⛔ a grep-only claim must never be written into a design, a ruling or a tracker row |
| ⭐⭐ **the checkable artefact: name the graph queries you ran** in every design's `INVENTORY` and in any chat answer that asserts existence or absence | ⭐ an answer with no graph query in it is the tell that this rule was skipped |

### 🔴 Why this keeps failing — read before deciding it does not apply

The rule used to say only *"before reading files or making changes"*, so during **design and prior-art
research** — where nothing is being edited — it read as inapplicable, and grep felt sufficient. **That is
the failure mode.** It has recurred across sessions.

**The trigger is not editing. It is the shape of the claim you are about to make.**

| Claim shape | Tool | Why grep cannot do it |
|---|---|---|
| *"There are N of these"* · *"these are all the implementations / levels / hosts"* | 🔴 **`search_graph`** | grep answers *"does X exist"*. It **cannot** answer *"what is the complete set of X"* — you only ever see what your pattern happened to match |
| *"Nothing implements / reads / writes this"* — the seam-law claim | 🔴 **`search_graph`**, then open the sites | an absence claim from grep is an absence *in your pattern*, not in the repo |
| *"What is the overall shape here?"* | **`get_architecture`** (try `aspects:["clusters"]` — it surfaces de-facto modules that cut across the folder layout) | — |
| *"Who calls this?"* | ⚠ **`trace_path` AND grep** — see the caveat below | — |
| *"What does this function do?"* | **`get_code_snippet`**, then `Read` for exact lines | — |

⚠ **Measured, 2026-08-13, on the TKB stack** — both directions matter:

- **Graph found what grep missed.** Three rounds of grep produced a **four**-interface inventory;
  a single `search_graph(name_pattern=".*Tkb.*", label="Interface")` returned **five**. The missed one
  (`ITkbHotReloadEvents`) was load-bearing — a cache-invalidation contract with a live subscriber and no
  publisher.
- **Grep found what the graph missed.** `trace_path` on `ITkbDatabase.TryGetByType` reported **3 callers**
  (all tests/examples) where grep found **9+ production sites**. **C# interface dispatch defeats the call
  resolver.**

🔒 **So: graph first for inventory and structure, grep to confirm call sites, and never rely on either
alone for an exhaustive claim.** Coverage is best-effort and is never proof of completeness.

> ⛔⛔ **CLI GAP, measured `2026-09-02`: `check_index_coverage` is NOT available through the CLI** *(→ `unknown tool`)*, and the
> CLI is now the only way in. ⇒ ⭐⭐ **in any negative or exhaustive claim, SAY that coverage could not be checked** rather than
> implying it was. ⚠ **And `trace_path` returned an EMPTY caller set for a struct constructor** *(`NetworkAuthority`)*, so
> ⛔ **it does not substitute for grep on "who writes this"** — the warning about C# interface dispatch is narrower than the real
> limitation.

> **Cloud / Claude Code on the web:** if `dotnet` is missing or `scripts/cbm.sh` reports `UNAVAILABLE`, this is a fresh cloud
> VM — run the `/cloud-bootstrap` skill (or `bash scripts/cloud-bootstrap.sh`): it installs the .NET 8 SDK and the
> codebase-memory binary, and the CLI works at once (no session-start timing — that was the MCP server's). Details:
> `docs/cloud-codebase-memory-mcp.md`.

### Workflow

0. **The graph is not persisted on a cloud VM** — `scripts/cbm.sh` indexes the repo on its first call when nothing is
   indexed (tens of seconds), **without asking**, and fills in the project name itself.
1. `scripts/cbm.sh list_projects` — only when you need to see what is indexed.
2. `scripts/cbm.sh get_architecture '{}'` to understand the codebase structure.
3. Use `search_graph` to find relevant symbols, `trace_path` for call chains.
4. Use `get_code_snippet` to read specific function implementations.
5. Only use `Read` when you need exact raw content to edit a specific line.

**Opening move for any design / prior-art task** — cheap, and it is the step that keeps getting skipped:

```
search_graph(project, name_pattern=".*<Topic>.*", label="Interface")   # the complete seam inventory
search_graph(project, name_pattern=".*<Topic>.*", label="Class")       # the implementations
get_architecture(project, aspects:["clusters"])                        # the de-facto modules
```

⚠ **`trace_path` names are qualified.** A bare name returns `status:"ambiguous"` with suggestions —
pick the production `qualified_name` from them (the list will be mostly test doubles; that is expected,
not a signal).

### The tools — **all through `scripts/cbm.sh <tool> '<json>'`**

**Indexing:**
- `index_repository(repo_path)` — Index a repository into the knowledge graph
- `list_projects` — List all indexed projects with node/edge counts
- `delete_project(project)` — Remove a project and all its graph data
- `index_status(project)` — Check indexing status
- ⛔ `check_index_coverage` — **NOT available through the CLI**: say so in any negative or exhaustive claim

**Querying:**
- `search_graph(query | name_pattern | semantic_query, label, file_pattern, …)` — 🔴 **the inventory tool.** Three independent modes: `query=` BM25 full-text, `name_pattern=` regex, `semantic_query=[...]` vector. Paginate while `has_more` is true — a truncated page is not the answer
- `trace_path(function_name, direction, depth, mode)` — call chains; `mode` also does `data_flow` and `cross_service`. ⚠ under-reports C# interface dispatch
- `detect_changes(project)` — Map git diff to affected symbols + risk
- `query_graph(query)` — Execute Cypher-like graph queries (read-only)
- `get_graph_schema(project)` — Node/edge counts, relationship patterns
- `get_code_snippet(qualified_name)` — Read source code for a function
- `get_architecture(project, aspects)` — Overview; `clusters` finds the real seams, `cycles` is opt-in
- `search_code(pattern, project, limit)` — ⭐⭐ grep-like text search over the indexed files, **sub-second, and it reaches further than Roslyn** *(out-of-solution projects, `Stride/`, `docs/`, `.dev/`)*. ⛔⛔ **`limit` defaults to 10** — a truncated page looks exactly like a small answer; pass a real limit and read `total_grep_matches` / `total_results`. ⚠ It is TEXT: it cannot tell a real reference from a comment or a same-named symbol ⇒ **escalate to Roslyn only for that** *(see the WHICH TOOL section)*
- ⛔⛔ **`search_graph` does NOT model field reads/writes** — 📌 measured: **1 node** *(the declaration, `in_degree: 0`)* where Roslyn found **30 references**. ⚠ **An `in_degree` of 0 on a field is evidence of NOTHING**
- `manage_adr(action)` — CRUD for Architecture Decision Records
- `ingest_traces(traces)` — Ingest runtime traces to validate HTTP edges

## ⭐⭐⭐ WHICH TOOL — **codebase-memory FIRST; Roslyn only where it is NOT ENOUGH** *(user, `2026-09-02`)*

> ⭐⭐⭐ **User, verbatim:** *"roslyn is extremely slow so use it only where codebase memory is not good enough."*

📐 **The cost that decides it, measured on this repo:**

| tool | cost |
|---|---|
| ⭐⭐ `search_graph` · `search_code` *(codebase-memory)* | **sub-second** |
| ⭐⭐ `grep` | **sub-second** |
| ⛔⛔ **Roslyn, first query of a session** | 🔴 **~59–66 s** *(the MSBuildWorkspace load)* |
| ⛔ **Roslyn, first query against a DIFFERENT solution** | 🔴 **another ~20–40 s** — a second workspace |
| ⭐ Roslyn, warm, same session, same workspace | 0.8–5 s |

⇒ ⭐⭐⭐ **Default to codebase-memory + grep. Reach for Roslyn only when the question is one they CANNOT
answer — and when you do, batch every symbol question into that one warm session.**

### ⭐⭐ ① The routing table

| the question | ⭐ the tool | why not the other |
|---|---|---|
| ⭐⭐ *"what is the complete SET of X?"* | **`search_graph`** | ⛔ Roslyn answers *"where is THIS symbol"*; it cannot enumerate. **The `INVENTORY`-before-design rule is untouched** |
| ⭐⭐ *"which FILES mention this name?"* | ⭐⭐⭐ **`scripts/find.sh <pattern> [--glob '*.cs']`** — runs **`search_code` AND grep** and prints what each one MISSED *(added `2026-09-03`: the rule kept losing to the fact that grep is simply cheaper to type; this makes the cheapest thing to type the correct thing)*. ⛔ It **degrades loudly** — *"UNAVAILABLE"*, never an empty result that reads like an absence | ⭐ **it beats Roslyn on reach** — 📌 measured: 33/33 C# files **including `Stride/` and out-of-solution projects**, plus 13 design `.md` and 3 `.dev` files. ⚠ **pass `limit`** — the default is **10**, which silently looks like a small answer |
| ⭐ *"what does this function do?"* | **`get_code_snippet`** → `Read` | — |
| ⭐ anything **not C#** — `.csproj`, `Directory.Build.props`, JSON/config, scenario assets, SQL, Razor, shell, markdown | **grep / `search_code`** | ⛔⛔ the Roslyn workspace holds **C# only** |
| ⭐ *"was this MEANT to exist?"* | **the design corpus** *(`R-129`)* | ⛔ no compiler answers intent |
| ⭐⭐ *"is this DDS sample actually SENT / what crossed the wire?"* | ⭐⭐ **`ddsmonitor`** *(installed, on PATH — recipe in the T-tiers section, "DDS WIRE CAPTURE")*; point `--DdsSettings:DomainId` at the cluster's domain **or a test harness's per-test domain** | ⛔ **do NOT hand-write a throwaway `DdsReader` probe first** — 📌 `2026-10-02` (S8) I did exactly that to learn CGF published `EntityDamage 1:2975`. ⚠ It answers *"did it leave?"* only — a sample on the wire that the receiver DROPS needs the receiver instrumented next |
| ⛔⛔ **RENAME a C# symbol** | 🔴 **Roslyn — always** | see the ban below |
| ⛔ *"is this text hit REALLY this symbol?"* — overloads, interface dispatch, aliases, partial classes, same name on two types | 🔴 **Roslyn** | ⛔ `search_code` is TEXT: 📌 **131 text matches vs 30 real references** on the same field — the rest were `<see cref>`, comments and markdown prose |
| ⛔ *"who implements / overrides this?"* | 🔴 **Roslyn** `find_implementations` · `get_type_hierarchy` | ⚠ `trace_path` **under-reports C# interface dispatch** *(measured: 3 vs 9+)* |
| ⛔ *"does it still compile?"* without a build | 🔴 **Roslyn** `get_diagnostics` | — |

⛔⛔ **What codebase-memory canNOT do, so do not try:** ⭐ **`search_graph` does not model field reads/writes.**
📌 Measured on `EntityCreationRequest.OwnerAppInstanceId`: `search_graph` returned **ONE node — the
declaration, `in_degree: 0`** — where Roslyn found **30 references.** ⚠ **An `in_degree` of 0 on a field is
NOT evidence of anything.** ⇒ for *"where is this field touched"*, `search_code`/grep for the set, Roslyn to
tell which hits are real.

### ⛔⛔⛔ ② NEVER rename a C# symbol with text search-and-replace

⛔ Not `sed`, not `Edit --replace_all`, not a Python `str.replace`. 📌 **Measured, `2026-09-02`:**
`roslyn_find_references` on a field returned **30 references across 5 projects**; `roslyn_preview_rename` on
the same symbol produced a diff touching **13 files across 7 projects** — including `Hrot.Network.NED` and
`Hrot.SimHost.Integration.Tests`, which the reference list never named. ⇒ ⭐⭐ **even the semantic reference
list UNDERSTATES a rename's blast radius.** A text replace understates it further **and silently hits
comments, strings and unrelated same-named symbols.**

⭐ **The flow:** `roslyn_preview_rename` → **read the diff** → `roslyn_apply_rename`.
⚠ **And still grep afterwards** — ⑤ below: the rename cannot reach projects outside the opened solution.

⭐ **Server: `roslyn`** *(`MadQ.RoslynMcp`, at `/opt/roslynmcp/RoslynMcp.dll`; installed by
`scripts/cloud-bootstrap.sh`)*. It opens the real **`MSBuildWorkspace`** and answers from the **semantic
model**. 📐 Chosen by measuring it against `RoslynMcp.Server`+`Cli` *(JoshuaRamirez)* and **Serena** on this
solution; the two losers are unregistered and the rejection reasons are in `install_roslynmcp()`.

### ⛔⛔⛔ ②a — **MCP NOT CONNECTED ≠ ROSLYN UNAVAILABLE: DRIVE THE DLL OVER STDIO** *(user, `2026-09-15`)*

> 🔒 **User, verbatim:** *"you use roslyn via CLI stdio if MCP not available."*

⛔⛔ **When the `roslyn` MCP tools are NOT connected this session, that is NOT licence to fall back to a text
rename.** 📌 Measured `2026-09-15`: the MCP was down, I did a *qualified* text rename instead — it happened to
be correct *(0-error full-solution build + later Roslyn agreed: `SaveScenario` → 13 refs, old name "not
found")*, but it **violated the never-text-rename rule and was luck, not method.** ⭐ **`RoslynMcp.dll` is the
SAME MCP server — drive it directly over stdio** *(exactly the codebase-memory CLI story: the binary is there
even when the tool isn't)*.

⭐ **The working invocation** *(measured; `madq-roslynmcp v0.8.1-beta`)* — `dotnet /opt/roslynmcp/RoslynMcp.dll`
speaks **newline-delimited JSON-RPC (MCP) on stdio**; a pipe that CLOSES stdin gets no answer — keep it open:

```python
# /tmp/roslyn_cli.py — spawn, hold stdin open, read newline-delimited replies on a thread
p=subprocess.Popen(["dotnet","/opt/roslynmcp/RoslynMcp.dll"],stdin=PIPE,stdout=PIPE,stderr=DEVNULL,bufsize=0)
send({"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"cli","version":"1"}}})
send({"jsonrpc":"2.0","method":"notifications/initialized"})
send({"jsonrpc":"2.0","id":2,"method":"tools/list"})                       # 40 tools: roslyn_preview_rename, roslyn_apply_rename, roslyn_find_references, …
send({"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"roslyn_find_references",
     "arguments":{"symbolName":"SaveScenario","containingType":"StorageOpType","projectPath":"<root-solution .csproj>","take":100}}})
```

| ⚠ the traps, all measured | |
|---|---|
| ⛔ **stdin must stay open** | a `printf … \| dotnet …` one-shot returns NOTHING — the server sees EOF and exits before answering. Use a client that holds the pipe *(python `Popen`, reader thread)* |
| ⛔ **`roslyn_find_references` keys on `symbolName`+`containingType`+`projectPath`**, NOT file/line/column | wrong params ⇒ *"An error occurred"*. Point `projectPath` at a **root-solution** `.csproj` *(union rule ⑤)*, not an FDP-only one |
| ⚠ **cold `MSBuildWorkspace` load is ~60 s on the FIRST tool call** | the process survives; over your own stdio you set the timeout *(150 s+), so no 60 s-MCP-timeout dance* |
| ⭐ **the rename flow is unchanged** | `roslyn_preview_rename` → read diff → `roslyn_apply_rename`, then grep + build. Renaming ONE enum member of an N-member enum is per-symbol; a wire enum's IDL regenerates on build |

⇒ ⛔⛔ **"roslyn MCP was not connected, so I text-renamed" is now a MISS** — the stdio path was available; use it and say so.

### ⛔⛔⛔ ③ A ZERO RESULT IS USUALLY A DEAD WORKSPACE — **and the failure is SILENT**

⛔⛔ **The workspace failing to load does not raise.** 📌 That is exactly how candidate A was disqualified: our
NuGet audit warnings made `MSBuildWorkspace` treat the solution as unloadable, it opened **zero projects**, and
it then answered find-references with a **confident empty list.** ⚠ **An empty answer and "genuinely unused"
are indistinguishable from the output.**

⭐⭐ **So: before you trust ANY zero-or-suspiciously-small result, prove the workspace is real:**

```bash
roslyn_get_project_info(projectPath: "<the .csproj you queried>")   # must report  "is_msbuild_workspace": true
```

⛔⛔ **`is_msbuild_workspace: false` means it fell back to an `AdhocWorkspace`** — ⭐ **no project references, no
cross-project resolution ⇒ every reference/implementation answer is worthless.** ⚠ **`roslyn_info` is NOT this
check** — it returns only version/pid/uptime/MSBuild-discovery and says nothing about whether YOUR project
loaded. ⭐ Second corroboration when a zero still looks wrong: **grep for the bare name.** ⛔ Graph and grep
disagreeing with Roslyn is a signal to re-check the workspace, never to shrug.

### ⛔⛔ ④ A BROKEN BUILD POISONS THE ANSWERS — **get green first, then ask**

⭐ The semantic model is built from a **compilation**. ⛔ **Mid-refactor, with the build red, symbols that fail
to bind simply are not there** — ⇒ references vanish, implementations go missing, and a rename preview
under-reports. ⚠ **This looks identical to a correct small answer.**

⇒ ⭐⭐ **After any edit that breaks the build, treat every Roslyn answer as UNRELIABLE until
`roslyn_get_diagnostics` on the touched project reports zero errors** *(or `quick-check.sh <proj>` is green)*.
⛔ **Never conclude *"the last N references are gone, the refactor is complete"* from a red tree** — ⭐ that is
the compiler agreeing with your mistake.

### ⛔⛔ ⑤ ONE QUERY = ONE WORKSPACE — **the repo has 8 solutions; a query sees ONE** *(measured `2026-09-02`)*

⭐⭐ **`SymbolFinder` walks the projects of the ONE `Solution` the workspace opened.** ⛔ A project outside it
has no compilation loaded, so its call sites **do not exist** for the search — silently, with no warning and
a healthy `is_msbuild_workspace`.

📌 **Measured three ways on `EntityCreationRequest.OwnerAppInstanceId`** *(grep: 37 in-solution lines + 44
lines across 17 `Stride/` files)*:

| `projectPath` | workspace | result |
|---|---|---|
| `Hrot/Engine/Hrot.Core/Hrot.Core.csproj` | ✅ true | **30 refs** — engine + every in-solution test, ⛔ **zero `Stride/`** |
| `Stride/HrotStrideApp.Game/…csproj` | ✅ true | **20 refs** — engine + ⭐ **all 12 Stride Game sites**, ⛔ no `Game.Tests` |
| `Stride/HrotStrideApp.Game.Tests/…csproj` | ✅ true | ⛔ **`Symbol not found`** — ⭐ **CAUSE FOUND: the project was never RESTORED.** After `dotnet restore` *(9.5 s)* the same query returns **49 refs, 29 of them in `Game.Tests`** |

⛔⛔⛔ **`2026-12-17` — STRIDE IS RETIRED AND DELETED (R-1070, CE-6561).** ⇒ the Stride rows below are HISTORY; ⭐ **`HROT.sln` now holds
every C# project of the repo except the FDP-only `FDP/FDP.sln` view and out-of-solution tools** — the union rule's Stride target is gone.
⚠ **The MECHANISM still holds** (a workspace is the solution found walking UP from the project — `FDP/…` finds `FDP/FDP.sln`), so the
"sanity-check a reference count against grep" rule stands.

⛔⛔ **SUPERSEDED `2026-09-13` — `Stride/` IS IN THE ROOT SOLUTION NOW.** 📐 Measured during the `CE-212`
rename: `HROT.sln` holds **156** projects and **six** Stride entries — `Hrot.Stride.Core(.Tests)`,
`Hrot.Stride.Animation(.Tests)`, `HrotStrideApp.Game(.Tests)`. ⇒ ⭐ **one workspace opened from any
root-solution project now covers Stride too** *(verified: a rename from `Hrot.IG.csproj` found all 31
references including `Stride/HrotStrideApp.Game.Tests`, and the full 156-project build was clean)*.
⚠ **The union rule still has ONE target left:** ⛔ **`HrotStrideApp.Windows` is in `Stride/HrotStrideApp.sln`
ONLY** — it is the single project outside the root solution, so a symbol query must still check it
separately. *(For `CE-212` it was measured clean: one `.cs` file, zero `NodeRole` references.)*

⚠ **The paragraph below is the ORIGINAL finding and its MECHANISM is still true** — a project's workspace is
the solution discovered by walking UP from it. 📌 That bit me on `CE-212`: pointing at
`FDP/Engine/Fdp.Core/Fdp.Core.csproj` discovered **`FDP/FDP.sln`** *(41 projects, no Hrot)* and
`find_references` returned **3** where grep saw **31** — a silent, plausible, WRONG answer.
⇒ ⭐⭐⭐ **ALWAYS sanity-check a reference count against grep before acting on it**, and point renames at a
project inside the solution you actually mean.

⛔ **HISTORY:** *"`Stride/` is NOT inherently invisible — it just is not in `HROT.sln` (149
projects, zero `HrotStrideApp` entries). Point the query at `Stride/HrotStrideApp.Game.csproj` and the
Stride references come back."* ⚠ *(An earlier version of this section said Stride was invisible to the tool. That
was true of the query, not of the tool — SUPERSEDED.)*

📐 **The observed scoping rule** *(inferred, not measured directly)*: it opens the solution discovered at the
server's working directory — the repo root's `HROT.sln`. A project **inside** it gets the whole
149-project solution *(hence downstream test hits)*; a project **outside** it gets that project **plus its
`ProjectReference` closure only** — which is why `HrotStrideApp.Game.Tests` was absent even though
`Stride/HrotStrideApp.sln` contains it.

| ⭐ the working rule | |
|---|---|
| ⭐⭐⭐ **for a rename or blast-radius on anything in `Hrot.Core` / `Hrot.Common`, run the query TWICE and UNION** | once at an in-solution project, once at `Stride/HrotStrideApp.Game.csproj` |
| ⭐⭐⭐ **RESTORE an out-of-solution project before querying it** | ⛔⛔ **`obj/project.assets.json` missing ⇒ MSBuildWorkspace loads the project with NO references resolved ⇒ `Symbol not found`, silently.** 📌 That — not any Stride weirdness — is why `HrotStrideApp.Game.Tests` looked unreachable. ⭐ `dotnet restore <proj>` costs ~10 s and the answer comes back complete. ⚠ Check the same for `NodeEditor.Core`, `NodeEditor.UI`, `Fhsm.Tests` |
| ⭐ **grep as the final corroboration** | ⛔ still cheaper than a third workspace, and it covers docs and non-C# files |
| ⛔ **do NOT "fix" this by adding the Stride projects to `HROT.sln`** | ⚠ they target `net8.0-windows`; folding them in changes what a full-solution build builds. ⭐ Two queries cost seconds; a broken solution build costs a session |

⛔⛔ **And row 3 weakens check ③: `is_msbuild_workspace: true` is NECESSARY, NOT SUFFICIENT.** ⭐ The
workspace was genuinely MSBuild and still had **no references resolved**, because the project had never been
restored. ⇒ ⭐⭐⭐ **`Symbol ... not found` for a name grep CAN see is a LOAD failure, never "the symbol is
unused" — and the FIRST thing to check is `ls <proj>/obj/project.assets.json`, then `dotnet restore`.**

### ⚠ Operational — **the registered MCP times out on the COLD call**

⛔ The `roslyn` MCP tool timeout is **60 s** and the cold workspace load is **~59 s** ⇒ 📌 **the first call
through the MCP reliably fails with `timed out after 60s`.** ⭐ **Just call it again** — the server process
survives the cancelled call and the second attempt answers warm *(measured: 4.9 s)*. ⭐ For a single long
query, drive the server over stdio with a longer timeout instead.

⭐⭐ **It stays warm, so KEEP THE SESSION** — the cost table at the top of this section is why. ⭐ Do not
restart it between questions; **batch every symbol question into one run.** ⛔ **A one-shot CLI invocation
pays the ~59 s every time.**

## ⛔⛔⛔ HOT PATH — **NO ALLOCATION, NO LINQ** *(user, `2026-11-04`, R-2084)*

> 🔒 **User, verbatim:** *"pay special attention on memory allocations causing the garbage collection pressure. This is what kills the
> smoothness. So no link expressions, nothing like that is ever allowed on the hot path."*

| ⭐ the rule — for anything that runs EVERY FRAME (a system's `Execute`, a gizmo's `Draw`, a per-entity check, a per-frame UI build) | |
|---|---|
| ⛔⛔⛔ **no LINQ** (`Where` / `Select` / `Any` / `OrderBy` / `ToList` / `ToArray` …) | ⭐ a `for` loop over an array or an indexed list |
| ⛔⛔ **no allocation in the steady state** — no `new` list / array / string / closure / boxed value per call; no `foreach` over an `IEnumerable<T>` / `IReadOnlyList<T>` *interface* (it boxes an enumerator) | ⭐ reuse a field buffer (grown, never shrunk); index loops; cache what does not change (📌 `EntityClassTable.Chain` built once per type, CE-2394) |
| ⭐⭐ **prove it in the rail** | `GC.GetAllocatedBytesForCurrentThread()` before/after a steady frame `== 0` (📌 the CE-2394 rails) |
| ⚠ allocation on a first call, on growth, or on a user action is fine | ⛔ every frame is not |

## ⛔⛔⛔ LANGUAGE-NEUTRAL OUTPUT — **no decimal commas, ever** *(user, `2026-11-13`, R-4221)*

> 🔒 **User, verbatim:** *"There should never ever be decimal commas, it needs to be language neutral"*

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **every HROT process is culture-INVARIANT** — logs, HTTP JSON, files, the UI, scripts' output | enforced ONCE for every executable (`InvariantGlobalization` in `Directory.Build.props`), so a new executable cannot forget it |
| ⛔⛔ **never teach a parser to accept a comma** | 📌 a Czech Windows machine printed `[FrameStats] mean 8,9 ms` and the measuring script read 8 — the fix is the OUTPUT, never a tolerant reader (it hides the defect) |
| ⭐ **code that formats or parses a number says so explicitly anyway** — `CultureInfo.InvariantCulture`, `ToString("0.0", CultureInfo.InvariantCulture)`, `double.Parse(s, CultureInfo.InvariantCulture)`; ⛔ never `CurrentCulture` / `CurrentUICulture` / `new CultureInfo("cs-CZ")` in production | ⭐ a library can run inside a host that is not ours (a test runner, a tool) |
| ⭐ **a rail for anything that prints numbers is run under `cs-CZ`** | 📌 the existing precedent: `TreeTests` / `EndToEndTests` (TerrainSynth), `TheEventDetailsViewTests` |

## ⛔⛔⛔ BEHAVIOUR CODE RUNS IN PARALLEL — **the per-entity rule, checked by machine** *(user, `2026-11-13`, R-4212 / R-4214 / R-4225)*

> 🔒 **User, verbatim:** *"for sure i would like to start developing the showcase in parallel, but how to prevent breaking the parallelism rules?
> there will be lots of new behavior work involved"*

⭐ Every brain, squad, staff, stress, callout, threat, weapon and movement step runs as a **per-entity parallel phase** (`DESIGN_Parallel_Simulation.md`
§18.5–§18.8). Any new behaviour code runs there too. ⭐ Each row below was a REAL defect found by the build — the shape repeats.

| ⛔ never | ⭐ instead | 📌 found as |
|---|---|---|
| write ANOTHER entity's component directly | a command (the batch's buffer) — it lands next tick (R-4212) | the core rule |
| read another entity's component that the SAME phase writes, undeclared | declare it — served from the tick-start view; a type nobody writes in the phase ⇒ a declared stable read | the weapon phase (M-D10) |
| add a component, then write it (`Add` default, then `GetComponentRW`) | add it WITH its final value | `Callouts.Say`, `UnderFire.Stamp` crashed (D-31) |
| a callout / order / message / egress mark to someone else, inline | a follow-up (`BatchContext.Later`), played in batch order | callouts, the order journal, rule messages (D-33, D-39) |
| `static` mutable scratch, caches, counters, a shared `Random` | per-thread (`[ThreadStatic]`) or per-entity state; a random seeded per entity | `MemberEvaluation`, `ObjectiveCensus`, the message id (D-27) |
| register a type or build an index lazily mid-tick | in the phase's serial pre-pass (`BrainPhase`) | D-26 |
| change a managed component in place | build a new instance and set it (CLAUDE.md "NEW COMPONENTS") | the traffic frame race (N-9) |
| a lock around per-entity work | a lock-free read of data prepared before the phase | the weapon dispatcher's line-of-fire lock, `PartIndex` (X-1, X-2) |
| anything paced by the WALL clock in a step | sim time only | the module timeout (F-3) |

| ⭐⭐⭐ the machine checks — every new behaviour's OWN rails run with them | |
|---|---|
| `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` | the rails run the behaviour as the parallel phase; an undeclared cross-entity read THROWS (`=2` lists them all — the survey) |
| the strict world guard (`HROT_WORLD_GUARD=1`) | a write off its owning thread throws |
| `python3 scripts/stepped-hash.py --threads 1,4,8` on the scenario the behaviour serves | the same world at every thread count, or a shared-state bug no review would see |

⛔ **Behaviour code written where these checks do not exist meets the rule only at merge — the worst moment.** ⭐ The parallel programme is MERGED
(`exp/threaded-build` → `coordinator` at `e4af862f6`, user `2026-11-14`: *"we are now out of experimental phase … continue developing in usual
lane-specific branches"*) — the checks exist on every lane once it has merged `coordinator`, so work goes on the lane branches (`coordinator`,
`behaviors`, `ui`, `backend`). ⛔ `exp/threaded-build` is FROZEN: no new commits there. Threading is ON by default in the product (R-4224:
the threaded node on the editor and the player, the parallel phases on every node, `-m all` serial; `View ▸ Settings ▸ Performance`; an explicit
`HROT_PARALLEL_SIM` / `HROT_THREADED_KERNEL` / `HROT_SIM_THREADS` overrides — Threaded Presentation §0a.1); the machine checks above are still run
on every new behaviour.

## ⛔⛔⛔ A FEATURE WORKS ONLY WHEN ITS SCENARIOS PASS — **judged by the machine, kept as regression tests** *(user, `2026-11-16`, R-4277)*

> 🔒 **User, verbatim:** *"Without the scenario passing, i don't believe that the feature works because in the past every such scenario development
> revealed a lot of issues. Those scenarios should work like a regression test - their description should clearly describe what they are all about
> and what is expected. Maybe event better if this is expressed as objectives so it is testable by machine (without the need of smart ai agent
> interpretting the results) as part of regression test suite"*

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **every feature ships a SET of feature-test scenarios** — one per situation it must handle, not one showcase | 📌 every scenario built so far found defects no rail had (`farm-under-fire` found four) |
| ⭐⭐⭐ **each states its expectation TWICE, the same way:** the `description` (*What* happens · how to *Judge* it) for people, and `checks.json` `expect` rows for the machine (`docs/DESIGN_Scenario_Regression.md` §3) + a `golden` | ⛔ never a verdict read from a log or judged by an agent; a cue the grammar cannot say ⇒ extend the grammar |
| ⭐⭐ **DONE = `scripts/scenario-regression.sh <name>` passes** in the deterministic editor run (and, once built, the nightly cluster run with replication) — ⚠ the 1 / 4 / 8-thread `stepped-hash.py` is a DIFFERENT test (parallel safety), kept under the parallel rule, never part of a scenario's verdict (user, `2026-11-16`) | ⛔ green rails alone are not "the feature works" |
| ⭐⭐ **the TRACKER ROW names its scenarios and their key success rows** (a `DONE WHEN` part; the design holds the full table) — a handoff POINTS to the row and may copy the table, ⛔ never the only place they are written (user, `2027-01-01`, R-4478); `docs/CAPABILITIES.md` marks the feature by them (✅ / ⚠ / ⏳) | the suite runs in the background (T3), never a foreground blocker |
| ⛔⛔ **a checks.json `do` row is NEVER the scenario's story** *(user, `2026-12-28`, CE-2618)* — only `--verify` plays it, so a live run (editor, cluster, Unreal) stands idle. ⭐ What the units do is authored IN THE SCENARIO (mission plans, Trigger entities); `do` only for what a scenario cannot express — an operator's / trainee's / tester's input (an operator order, a possessed body, a UI click, a malfunction) | ⭐ enforced: `ScenarioChecksTests.CE2618_NoScenarioCarriesItsStory_InTimedDoOrders`; opt-out `"$doOrdersAreOperatorInputs": "<why>"` when the order IS the test |



### ⭐⭐⭐ WHICH SCENARIOS TO RUN — **your own, then the SMOKE canaries; never a hand-made list of other features'** *(user, `2026-12-26`, R-4443)*

> 🔒 **User, verbatim:** *"how to make sure the lanes run those canaries and not so many individual scenarios when developing features?"*

| ⭐ when | ⭐ run | |
|---|---|---|
| ⭐ **while building** | `scripts/scenario-regression.sh <a> [b …]` — **only the scenarios you ADDED or CHANGED** | the R-4277 DONE proof; a tutorial's answer keys count as its own |
| ⭐⭐ **once, before handing back or merging into another lane** | `scripts/scenario-regression.sh --smoke` *(one canary per feature, `docs/smoke.json`; ~47 min, background, one process at a time; `scripts/smoke-run.sh` is the resumable form)* | ⭐ this replaces "run the other features' scenarios to be sure" |
| ⭐ **a canary goes red** | `scripts/scenario-regression.sh --group <FEATURE>` *(every scenario of that feature, `docs/capabilities.json`)* | ⛔ nothing wider; a red older than your change is NOTED to its lane, never chased |
| ⛔ **never after a change** | the full set (`ALL=1`, ~785 scenarios) · a hand-written list of other features' scenarios | ⭐ the full set runs overnight / weekly, split across sessions (R-4441) |

⭐ **By construction:** the script with NO names prints these tiers and stops — it no longer runs all 785 (`ALL=1` does). ⭐ **The checkable
artefact:** every report's gate table has a SMOKE row (*76 / 76, wall time*), plus the group of any red feature (gate contract row 9).
⚠ **A handoff that names 30+ scenarios outside the feature it builds is a smell** — name the tier instead. 📄 [DESIGN_Scenario_Regression §23](../docs/DESIGN_Scenario_Regression.md).

### ⭐⭐⭐ A BEHAVIOUR CHANGE IS JUDGED BY REALISM, NOT BY WHETHER AN OLD SCENARIO STILL ENDS THE SAME *(user, `2026-12-16`, R-3130)*

> 🔒 **User, verbatim:** *"the measure of success is not whether a scenario which was created before the change is still passing. What we
> should measure is whether the soldiers are behaving realistically, and then it is not important if the scenario takes longer to reach
> the desired state, or if it reaches the desired state at all. We need to reconsider those."*

| a check is… | e.g. | ⭐ treat it as |
|---|---|---|
| ⭐ **REALISM** — a soldier does what no real soldier would | upright in the open in enemy sight · stance / heading flicker · a whole squad frozen mid-fight · backing up a staircase · walking into his own cover's line of fire | ⛔ **strict** — a red is a defect to fix, whoever's change caused it |
| ⭐ **OUTCOME / TIMING** — what the fight produced, and when | "the line is taken within 420 s" · "Red hits a Blue man" · "the defender holds" · "a man is at the window between 60 and 120 s" | ⛔ **never blocks a behaviour change.** One deterministic run is not an outcome (DESIGN_Scenario_Regression · Urban Fight Suite §2: outcomes need several seeds) |

| ⭐ the habit, when a behaviour change turns an OUTCOME / TIMING row red | |
|---|---|
| ⭐⭐ **look at what the soldiers actually do instead** (a probe, the trace, the film) — is it realistic? | ⛔ never revert or bend a realistic behaviour to restore an old ending |
| ⭐ realistic ⇒ **reword the row** to the realism it was standing in for (📌 "Red hits a Blue man" → "Red engages: its 5th aimed round", CE-3575), or move it to an outcome band | ⭐ say so in the commit and the scenario's design |
| ⭐ unrealistic ⇒ it is a **realism defect** — fix it (or file it for the owning lane) | ⛔ "the scenario passes again" is not the proof; the realism row is |
| ⚠ R-4277 still holds for what a scenario PROVES a feature does | ⭐ every new feature still ships scenarios with machine-checked rows — written as realism rows wherever a realism cue exists |

## ⭐⭐⭐ NEW COMPONENTS — **UNMANAGED when recorded; a managed one is IMMUTABLE and REPLACED whole** *(user, `2026-11-02`)*

> 🔒 **User, verbatim:** *"when creating new components, we should prefer unmanaged ones, for those that are going to be saved into the
> recordings … because on every frame where the component was changed, we would need to reallocate it, which increases the garbage collection
> pressure."* · *"all managed components are best defined as csharp records or classes with immutable fields which disallows in place mutation
> by design."*

| ⭐ the rule | why — measured `2026-11-02` |
|---|---|
| ⭐⭐⭐ **a component that is RECORDED is an unmanaged struct** — fixed-size fields (`FixedString32`, `EntityRef`, `WorldPoint` …), no `string` / array / class | ⭐ the recorder copies unmanaged chunks as bytes; ⛔ a managed component is serialised per entity, and **every frame it changes, replay must ALLOCATE a new object** to restore it ⇒ GC pressure in replay, seek and the snapshot ring |
| ⭐⭐⭐ **a managed component (when unmanaged truly cannot hold it) is a `record` / class with `init`-only fields** — change it by building a NEW instance and `SetManagedComponent` | ⛔ change detection is the table's **chunk version**, bumped only by `Set` / `GetRW` (`ManagedComponentTable.cs:35-95, :153-205`) ⇒ a field mutated in place on a `Get` reference is **never recorded**. ⛔ And snapshots copy managed chunks **shallowly** (`ManagedComponentTable.cs:298-365`, `Array.Copy` of references) ⇒ an in-place mutation also rewrites every earlier snapshot holding that object |
| ⭐⭐ **a managed component that is authoring-only or derivable is `[DataPolicy(NoReplay)]`** (`DataPolicyAttribute.cs:41`) and rebuilt on load | ⭐ it then costs nothing in replay — 📌 `ParamBindings` (macros SR-165) |
| ⭐ **a managed component that is recorded must change RARELY** — and the design says how often | 📌 a trigger's `When`/`Do` (macros SR-166): written once ⇒ recorded at keyframes only |

## ⭐⭐⭐ SHARED AND UNIFIED, NEVER DUPLICATED — **the goal in EVERYTHING we build** *(user, `2026-10-26`)*

> 🔒 **User, verbatim:** *"our desire in everything what we do is to do it in a shared and unified way wherever possible instead of duplications."*
> ⭐ The standing rulings it generalises: *"no keeping two implementations for the same concept"* (ruling 9) · *"Best if the nodes cannot
> get different stuff by construction (unless really necessary)."* (`2026-10-26`)

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **ONE implementation per concept, ONE owner per piece of state, ONE place a thing is composed** | ⛔ a second copy — of an algorithm, a catalogue, a registration list, a per-frame step, a state owner — is a defect even when both copies work today; they drift |
| ⭐⭐⭐ **before building, FIND what already does it** (graph + grep, the seam law below) **and extend THAT** | ⭐ the usual answer to *"we need a shared X"* is *"X exists and is under-adopted"* |
| ⭐⭐ **make hosts agree BY CONSTRUCTION** | ⭐ put the behaviour where every host passes through it (the shared node frame, the one provider factory), so no host can lack it or differ — ⛔ not N hosts each remembering to wire it |
| ⭐⭐ **a difference must be NECESSARY, and say why** | ⭐ a host-specific variant states the measured reason it cannot share; ⛔ *"it was built first"* / *"it was easier"* is not a reason |
| ⭐⭐ **when you FIND a duplicate, unify it or file it** | ⭐ in the same piece of work when small; otherwise a tracker row naming both copies. ⚠ Duplicate CODE ≠ duplicate SURFACE — see *"no rush removals"* below |

📌 **The case that prompted writing it down:** the editor kept its live timeline in its own fields while every cluster node kept one on
`HrotNodeContext` — though the editor builds that same context. Nothing required two owners; it was build order.

## ⭐⭐⭐ THE MAP OF WHAT EXISTS — **read it before designing behaviours, squads or vehicles; extend it when you measure** *(user, `2026-10-11`)*

> 🔒 **User, verbatim:** *"I need the guide to serve every other future you so it does not need to rederive the stuff that is available."*

⭐ **[`docs/OVERVIEW_Behaviour_Building_Blocks.md`](../docs/OVERVIEW_Behaviour_Building_Blocks.md)** is the one explainer of the
machinery: decision slots and the gate, utility decisions and inputs, sensors and memory, EQS (and who may ask it — any unit,
a squad leader included), the library behaviours, groups (commanders, orders, the squad's shared contacts, manoeuvres) and
vehicles (passengers, formations). ⭐ **Read it before an INVENTORY**, so the inventory starts from what is known.
⛔ **When a measurement teaches you something it does not say — or proves a box wrong — fix the map in the same commit.**
⚠ It is a map, not canon: verify a box against code before building on it, and a FACT about the engine belongs here, never in
`RULINGS.md` (the ledger holds decisions people made).

## ⭐ USAGES — **record what the engine is USEFUL for** *(user, `2026-10-30`)*

> 🔒 **User, verbatim:** *"As I would like to sell the benefits of this engine to my superiors I would like you to create a markdown file
> where we will record such useful usages across the whole engine."*

⭐ **[`docs/USAGES.md`](../docs/USAGES.md)** — one row per usage (who gains, what it replaces, status with evidence). ⭐ **When your work makes
a usage real, or reveals a new one, add or update its row in the same commit.** ⛔ Never a status without an evidence link; ⛔ a feature list
belongs in `CAPABILITIES.md`, not here.

## ⛔⛔ UNREFERENCED IS NOT UNINTENTIONAL — **search `docs/` FIRST, then `.dev/`, before proposing any deletion** *(user ruling, `2026-08-15`; corpus order corrected `2026-08-17` and again `2026-08-21`)*

> ⭐⭐⭐ **User, verbatim:** *"what is not used does not mean it is existing without reason — a design doc
> gives answers."*

📌 **The case that produced this rule.** `CSharpEmitter` emits a standalone `BTreeTick@0` thunk
projecting at `paramIndex * sizeof(Params)` with no bound. Measured: **registered 20+ times, bound by
nothing.** ⛔ **The coordinator's lean was DELETE**, on the precedent of `BP-248`/`W3`'s counter stubs.
🔴 **Wrong.** The design record answers it directly:

| where | what it says |
|---|---|
| **`.dev/_DONE/btree-ai-action-binding/SLICE1-DESIGN.md:82`** | ⭐⭐ **names the expression verbatim**: *"the BTree generator **ignores** the blueprint's standalone `BTreeTick` (with its `paramIndex*sizeof` math)"* — architect ruling *"BTree owns layout, blueprint provides `TickCore`"* |
| **`.dev/_DONE/btree-ai-action-binding/SLICE2-DESIGN.md` §6.2** | *"(The blueprint's own `BTreeTick`/`Memory+8` path stays the **standalone** blueprint-as-behavior hosting.)"* |

⇒ ⭐⭐ **It is an opt-in capability** (`AiPrimitiveHosting.BTreeAction`/`BTreeCondition`), **not a
vestige.** ⛔ **Deleting it removes a capability, not a mistake.** ✅ **The right answer was ROUTE, not
delete** — project at a literal `0` in the same shape the bridge uses, which makes the `@0` key **true
by construction** instead of true by convention.

### ⭐ The rules that follow

1. ⛔⛔ **Before proposing to delete anything registered / emitted / exported but unreferenced, search
   the design corpus for a record — ⭐⭐⭐ `docs/` FIRST, `.dev/` SECOND.**
   🔒 **User, `2026-08-21`:** *"not just `.dev`, there is docs folder as the main source."*
   ⭐⭐ **`docs/` carries the CURRENT intent**; ⭐⭐ **`.dev/<programme>/*-DESIGN.md` carries IMPLEMENTED
   intent — the WHY behind a built feature, often more than the code says** *(coordinator ruling
   `8f950a83`, `2026-08-21`)*. ⚠⚠ **An earlier version of this line called `.dev/` "as-built" and told
   you never to read it for intent — that was too dismissive and is SUPERSEDED.** ⭐ **Read both**;
   ⚠ **check for a newer `docs/` supersession before quoting a `.dev/` one.** 🔴 **There are ~2900
   markdown files in `.dev/` and this programme had never searched them.**
2. ⭐⭐ **"Unreachable" and "dangerous" are TWO properties — do not collapse them.** `W3`'s stubs were
   unreachable **and harmful** *(last-writer-wins overwrite)* ⇒ delete. This one was **dormant**
   *(a unique key that overwrites nothing)* ⇒ route. ⚠ **The precedent applied to the wrong half.**
3. ⭐ **A grep over assets/call sites cannot see intent.** It answers *"is it used?"*, never *"is it
   meant to exist?"* ⇒ ⭐⭐ **the second question has a different source, and that source is `docs/`**
   *(with `.dev/` for "why is it like this")*.
4. ⭐ **When in doubt, prefer ROUTING to DELETING** — routing preserves the capability and still
   collapses the duplicate mechanism (ruling 9). Deletion is only right when the design record says the
   thing is dead, or nothing claims it.

### ⭐⭐ `2026-08-17` extension — **"no rush removals"** *(user ruling)*

⭐ **The rule above covers the UNREFERENCED.** ⛔ **This covers the SUPERSEDED**: a thing whose job a
newer surface now does is **still not a rush removal.**

📌 **The case:** the coordinator carried *"retire `InspectorWindow`'s STATIC PARAMETERS"* for five
batches **on a label it had never measured.** 📐 Measured: it is the **default-value editor for the
`ExpressionTargetField` variable**, its duplicate-CODE half was already resolved (`BP-267`), and what
looked like duplication is a **node-scoped affordance the asset-scoped table does not have.**
⚠ **And the binding it authors is one whose runtime `E7b` is only now building** ⇒ removing it would
have raced its own fix.

⇒ ⭐ **Before proposing a removal, state which of the three it is:** **duplicate CODE** *(route it)* ·
**duplicate SURFACE** *(usually keep — surfaces differ by context)* · **genuinely dead** *(and the
design record agrees)*. ⛔ **"Ruling 9 says one implementation" is about IMPLEMENTATIONS, not about
every place a user can reach one.**

### ⭐⭐ Where to look, in order — ⛔⛔ **`docs/` IS THE MAIN SOURCE, NOT `.dev/`**

> ⭐⭐⭐ **USER CORRECTION, `2026-08-17`, verbatim:** *"most designs are in the **docs** folder. in the
> `.dev` those named like 'design' or 'detailed design' describe **what was implemented**."*
> ⚠⚠ **An earlier version of THIS TABLE listed `.dev/*-DESIGN.md` as ① "the INTENT" — that was WRONG**,
> and it contradicted [`RULINGS.md` §4](../docs/blueprints/RULINGS.md) for four days.
> 🔒 **Restated by the user `2026-08-21`:** *"not just `.dev`, there is docs folder as the main source."*

| # | look here | it tells you |
|---|---|---|
| ① | ⭐⭐⭐ **`docs/**/Architect_Question_*_ANSWERS.md`** | ⭐ **THE RULINGS.** ⛔ the non-`ANSWERS` files carry only options |
| ② | ⭐⭐ **their §"Sequencing" tables** | ⛔ **a finding with a planned batch is NOT a new finding** |
| ③ | ⭐⭐ **`docs/` — `DESIGN_*.md` · `PLAN_*.md` · `*_Unification.md` · `BOOTSTRAP_*.md`** | ⭐⭐ **THE INTENT — the model as it is MEANT to be** |
| ④ | ⭐⭐ **`.dev/<programme>/*-DESIGN.md` · `*_Detailed_Design.md`** | ⭐⭐ **IMPLEMENTED INTENT — the WHY behind a built feature, often richer than the code** *(`8f950a83`)*. ⚠ **Check for a newer `docs/` supersession before quoting it** — ⛔ but do NOT dismiss it as mere as-built |
| ⑤ | **`.dev/**/reports/*-REPORT.md`** tails · **`TASK-DETAIL.md`** | ⭐ **the DEBT** *(`DEBT-*` ids are filed here and nowhere else)* · the authorising user decision, usually dated |
| ⛔ | `batches/*-INSTRUCTIONS.md`, `reviews/*` | **least useful — they restate the design** |

⚠ **The one caution that survives:** ⛔ **a document describing what was built can AGREE WITH THE CODE by
construction** — ⭐ so when a `.dev/` design and a newer `docs/` design disagree, **`docs/` wins**; ⛔ but
absence of a `docs/` record does NOT make the `.dev/` one worthless. 📌 **Measured `2026-08-21`:** searching `EditorTimeTransportFacade` returns hits in
**both** trees — `docs/blueprints/{DESIGN_Time_Architecture,PLAN_Time_System_Refactor,Q48}.md` *(the
live intent)* **and** `.dev/_DONE/main-toolbar-1/` *(the batch that built it)*. ⇒ ⭐ **searching one tree
answers half the question.**

📌 **Three findings this programme derived the hard way were already written down:** the standalone
`BTreeTick` hosting path (`SLICE1-DESIGN.md:82`) · the netstandard2.0/net8.0 wall duplicating whole
algorithms (**`BATCH-03-REPORT.md:100`**, `2026-06` — ⚠ **described as **`DEBT-AIB-012` (suggested)** and NEVER FILED**; that id belongs to a different, RESOLVED row. **Cite the report line**) · the `MarshalFromBytes` struct arm being *designed in
and never built* (`_DONE/blueprints-1/TASK-DETAIL.md:1840`).

## ⛔ THE SILENT-DEFAULT PATTERN — **a production caller that HAS a dependency must PASS it** *(`2026-08-16`)*

📌 **Found three times in three consecutive batches**, each time as a capability that looked built and
did nothing:

| instance | how it presented |
|---|---|
| `HsmValidator._isStatefulSubtree` / `_sharedScopeKeys` | `_ => false` / `_ => empty` ⇒ **rules 8/8b inert** |
| `BlackboardAuthoringWindow._actionSchemaExporter` | `null` ⇒ the DTO reflection **contributes nothing** |

⛔ **The fix is NOT "ban optional dependencies"** — they exist so tests and lightweight hosts need not
supply everything, and every one of these was **deliberately** optional.
⛔ **Nor a generic detector** — a sweep over every optional parameter flags dozens of correctly-defaulted
ones and gets switched off within a batch. *(One was tried and thrown away, `2026-08-16`.)*

⭐⭐⭐ **What distinguishes the three from the harmless majority is NOT the default — it is that the
CALLER HELD THE VALUE AND DID NOT PASS IT.** `PerspectiveWorkspaceRegistrar` handed the exporter to the
validator **two lines above** the window it did not hand it to.

⇒ ⭐⭐ **The checkable rule: a production caller that HAS a dependency must pass it.**
⇒ ⭐ **The control: a forwarding rail PER DEPENDENCY, asserted on the CONSTRUCTED OBJECT** — not on the
registrar's source. ⚠ **A silent default is only a defect when the caller could have done better.**

## ⭐⭐ WHO DESIGNS — **ANY LANE** *(user, `2026-10-02` — SUPERSEDES the coordinator-frames rule)*

> 🔒 **User, verbatim:** *"each branch is handling its own design of (usually) its own topics, although many times
> the designs are naturally cross-lane. So there is no longer any restrictions of who writes designs."*

| ⭐ the rule | |
|---|---|
| ⭐⭐ **the lane assigned the task designs what the task needs** — investigation, `INVENTORY`, UML, the design doc in `docs/` *(no lane owns a topic — the lane protocol, `2026-12-31`)* | ⛔ it still links every neighbouring design **both ways** *(`related-designs`)* |
| ⭐⭐ **when the coordinator hands work to a lane, it may send a FRAME** *(goal, fences, key decisions with leans, design basis, acceptance)* and let the receiver design the details as step 1 | ⭐ the receiver authors the UML in `docs/`, builds against it, folds the as-built; ⭐ the dispatcher verifies the design exists on return |
| ⭐⭐ **large-blast-radius decisions still go to the USER** — an architect question with a lean per sub-question | ⛔ never decided silently by whichever lane happens to touch it |
| ⭐ **when a premise fails mid-build: STOP THAT ITEM, NEVER THE BATCH** *(`R-106`)* | ⭐ do every item that is not blocked; only a genuine dependency may cascade, named in the report |
| ⭐ **subagents are the instrument for corpus sweeps** — parallel read-only `Explore` agents over `docs/` and `.dev/`, one per topic | ⛔ do not spend a build batch on a question one subagent pass answers |

⛔ **HISTORY — superseded `2026-10-02`:** `2026-08-15` *"you are doing the designs, not them"* (the coordinator
designs, implementation builds) → `2026-08-26` FRAME-DELEGATION (the coordinator frames, sessions design details).
⭐ What survives: the frame-handoff shape (row 2), R-106 (row 4), subagent sweeps (row 5).

## ⛔⛔⛔ NO LEAN WITHOUT A CLAIM TABLE — **and STAYING QUIET LONGER IS THE POINT** *(user, `2026-09-01`)*

> ⭐⭐⭐ **User, verbatim, on the third correction in one session:** *"we are constatly hitting the point
> from the beginning - your understanding is shallw before giving lean. hiw to improve?"* — then, on the
> proposal below: 🔒 *"staying quiet longer to give much better answer is exactly what i expect."*

⛔⛔ **THE DIAGNOSIS IS NOT "DIDN'T READ ENOUGH."** 📐 Plenty was read each time. ⭐⭐⭐ **The mechanism is:
the RECOMMENDATION WAS FORMED FIRST, and the reading went looking for support.** ⇒ every lean rested on
**one verified property plus several ASSUMED ones — and the assumed ones were always the ones that decided
the question.**

📌 **Measured on `CE-147` *(where the `NetworkTransform` position-shadow attach belongs)* — three leans,
three corrections, and EVERY ONE broke on a file that was NAMEABLE IN ADVANCE as load-bearing and never opened:**

| the lean | what broke it | had I opened it? |
|---|---|---|
| *"the consumer owns its cache"* ⇒ egress | `NetworkTransform`'s **own header** says **both** sides write it | ⛔ no — the egress *usage*, never the component |
| ⇒ `SpatialCoreTkbTranslator` | the translator loop sits **ABOVE** the authority branch ⇒ **replicas run it too** *(`NetworkSpawningSystem.cs:134`)* | ⛔ no — read the branch, not the ten lines above it |
| my own objection *"structural mutation mid-iteration"* | `EntityQuery` is an **INDEX walk, not a chunk walk** *(`EntityQuery.cs:133`)* | ⛔ no — **invented from ECS folklore** |

### ⭐⭐⭐ The tell — **a PRINCIPLE where a LINE NUMBER should be**

⛔⛔ **Every broken lean was justified by a DESIGN PRINCIPLE, not a measurement** — *"the consumer should
own its cache"* · *"the template is the right home."* ⭐⭐ **Principle-arguments feel strong and stay
UNFALSIFIABLE until the file is opened.** ⇒ 🔒 **when the reason for a lean is a principle rather than a
`file:line`, the work is NOT DONE.**

### ⭐⭐ The cost asymmetry that makes this indefensible

📐 **Measuring = 2–3 tool calls, ~30 s. A wrong lean = a full user round-trip, their attention, and the
risk they ACCEPT it.** ⇒ ⛔ **the threshold for "should I measure this" is NEAR ZERO.** ⚠ Measurement had
been treated as expensive. **It is not.**

### ⭐⭐⭐ The rule — **a CLAIM TABLE in the chat reply, in front of every lean**

| the lean rests on | code — how it IS | design basis — how it was MEANT to be |
|---|---|---|
| translators run for replicas too | ✅ `NetworkSpawningSystem.cs:134` | ✅ `Q65 §4` |
| the ownership path never attaches | ✅ `OwnershipIngressSystem.cs:75` | ⛔ **searched `docs/`+`.dev/`, none found** |
| nothing reads `NetworkTransform` authority | ⛔ **assumed** | ⛔ **not searched** |

| ⭐ | |
|---|---|
| ⭐⭐⭐ **NO ⛔-ASSUMED ROW MAY BE LOAD-BEARING** | ⇒ if it would flip the lean when false, **MEASURE IT BEFORE ANSWERING** |
| ⭐⭐ **an unmeasurable claim still gets its row, marked ⛔** | ⭐ that is the USEFUL case — the user pushes on **that row**, not on the conclusion |
| ⭐⭐⭐ **the generating question, asked BEFORE forming the lean** | 🔒 ***"what would have to be true for this to be WRONG — which file shows how it IS, and which DESIGN says how it was MEANT to be?"*** |
| ⭐⭐ **why a TABLE and not "be careful"** | ⛔ the user **cannot check the reasoning from a phone** — ⭐ but they CAN check *"four rows measured"* vs *"one."* **It exposes the SHAPE OF THE CONFIDENCE, not just the verdict** — the same reason the `INVENTORY` block and the gate-report contract stuck where *"be diligent"* never has |

#### ⛔⛔⛔ THE SECOND COLUMN — **a table full of CODE rows can still be WRONG** *(added `2026-09-03`, and it was measured on a live miss)*

📌 **The case.** Deciding whether IG may schedule `NetworkSpawningSystem`, the lean rested on *"ELM teardown
waits for acks, so it may stall on a non-owning node."* ⭐ A claim table was built and **every row cited an
implementation** — `EntityLifecycleModule.cs:277`, the hazard rail's own prose. 🔴 **The conclusion was still
wrong.** `FDP/Docs/projects/toolkits/FDP.Toolkit.Lifecycle.md` §2 says the acks are **local MODULE acks**
*(`DestructionAck` carries a `ModuleId`, "published by individual modules after cleanup")*, and
`.dev/_DONE/two-ack/TwoAck-DESIGN.md` §6 states the invariant *"the ELM and `NetworkSpawningSystem` remain
pure, generic ECS systems."* ⇒ **no authority dependency, no stall, and the whole option tree built on it was
scaffolding.**

| ⛔ why the EXISTING rules did not fire — both, precisely | |
|---|---|
| ⛔⛔ **`R-129` keys on the wrong TRIGGER** | it fires on *"before you TOUCH or design a change to an existing feature."* ⭐ ELM was not being changed — it was being **REASONED THROUGH**. ⇒ 🔒 **the design-read trigger must key on what the CONCLUSION DEPENDS ON, not on what is being EDITED** |
| ⛔⛔ **the claim table pointed at the wrong CORPUS** | its generating question said *"which **FILE** would show me?"* ⇒ ⭐ **it routed to code BY CONSTRUCTION.** The rule was obeyed and the table was full; it simply never asked for intent. ⚠ **That is a defect in the rule, not a lapse in following it** |

| ⭐⭐ the amendment | |
|---|---|
| ⭐⭐⭐ **every load-bearing row carries BOTH columns** | ⛔ a row with code and a blank design cell is **not finished** — it is *"how it is"* with no check on *"how it was meant to be"* |
| ⭐⭐ **`⛔ searched, none found` is a COMPLETE answer** | ⭐ it is the sentence `RULE ZERO` obligation 1 already demands. ⛔ **`not searched` is not** |
| ⭐⭐⭐ **THE PROPER-NOUN TRIGGER** | 🔒 **when an engine proper noun enters the reasoning as a LOAD-BEARING MECHANISM** — `ELM`, the pack, the bus, the entity map, the allocator — **it gets ONE corpus search before anything is built on it.** ⭐ The signal is *"I am about to explain how X works"*, ⛔ **NOT** *"I am about to edit X"* |
| ⭐ **it is sub-second** | 📌 measured: `search_code(pattern="EntityLifecycleModule")` returned **105 markdown files** in one call, including all three that decided the question. ⇒ ⛔ **it was never hard to find. It was never asked for.** ⚠ Search the TOPIC, never a guessed filename *(`R-129` obligation ②)* |

⭐⭐⭐ **CONSEQUENCE THE USER EXPLICITLY WANTS: BE SLOWER BEFORE THE FIRST ANSWER.** ⛔ The measured pattern
was *first lean wrong · third lean right*, **because the USER'S CORRECTIONS WERE DOING THE MEASUREMENT.**
⚠⚠ **That is the wrong division of labour — the user was acting as the test suite.** ⇒ ⭐ **spend the tool
calls first; a slower, measured first answer is the deliverable.**

## ⭐⭐⭐ START FROM THE PROVEN SOLUTION, THEN JUSTIFY EVERY PIECE — **the code's current shape is a cost, not a boundary** *(user, `2026-11-12`)*

> 🔒 **User, verbatim:** *"the rule 'consider standard proven solutions even if code is not yet there' is generic and should go to claude.md."* ·
> *"not even standard approaches can be adopted blindly, all decisions must have a strong reason"*

📌 **The miss that produced this:** for a day of threading / parallelism work every plan was derived from what the code did — brains write other
entities ⇒ "brains are hard, convert the self-writing systems"; determinism ⇒ "keep the serial order". The standard ECS discipline (write your own
entity, others by command, read last tick — deterministic at any thread count) was known and never stated, because the plan was formed from the
code in front of me. The user had even said it (*"writing stuff via command buffers, allowing parallel runs"*).

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **before inventorying constraints, STATE the proven solution for the problem class** (how engines / the literature solve it) | ⭐ then measure the code against it: what it does today is the CONVERSION COST, ⛔ not a limit on the design |
| ⭐⭐⭐ **⛔ never adopt a standard approach blindly** — every piece needs a STRONG REASON measured here: the cost it adds, the problem it removes, and why our case fits | 📌 the same day: a fixed simulation step was proposed as "standard" and rejected — under overload it spirals or falls behind real time, and a dynamic step suits this simulation. ⇒ a standard piece goes through the claim table like any lean |
| ⭐⭐ **the claim table gets one more row**: *"the proven solution for this problem class is ___; we adopt / adapt / reject it because ___ (measured)"* | ⛔ an empty row means the target was never stated |

## ⛔⛔⛔ EXPLORE WIDE, DECIDE SHORT — **the output contract for "how does X work" / "how should X work"** *(user, `2026-09-16`)*

> ⭐⭐⭐ **User, verbatim:** *"explore widely, then give me the decision in under a page with the rejected
> alternatives as one line each" · "keep scanning until you've read every call site, not until you've found
> an explanation that fits" · "name existing design docs that solved this and say why each does or doesn't
> apply here."*

⭐ **This governs both directions of the SAME task the rest of this section already gates** — investigating
how something works, and suggesting how something should work. ⛔ It is not a new investigation method; it
is the **stopping rule** and the **output shape** for one that already runs `search_graph` + grep + the
design corpus. Three obligations:

| # | obligation | ⭐ why |
|---|---|---|
| **①** | ⛔⛔⛔ **STOP ON COVERAGE, NEVER ON FIT.** Keep scanning — every call site, every implementation, every design doc a topic search turns up — **until the set is exhausted**, not until one reading produces an explanation that feels complete | ⭐⭐ **"found an explanation that fits" is exactly how a wrong lean gets formed** — see the claim-table section above: a plausible-sounding account from a partial read is the recurring failure mode here. Coverage is checkable *(a call-site count, a `has_more:false`)*; "it fits" is not |
| **②** | ⭐⭐⭐ **NAME THE OWNING DESIGN DOCS — for EACH ONE, say why it does or does not settle this** | ⛔ not just cite one that agrees. ⭐ A doc that looks relevant and turns out NOT to apply is itself load-bearing information — it rules out a lean the reader would otherwise suspect. This is `R-129`'s search made explicit in the answer: the citation is not decoration, it is evidence the sweep happened |
| **③** | ⭐⭐⭐ **THE ANSWER IS UNDER A PAGE.** State the decision, the reasoning that carries it, and **the rejected alternatives as ONE LINE EACH** — the alternative name + the one fact that killed it, not the full path that was walked to kill it | ⛔ the exploration in ① is wide **so the answer can be short** — breadth belongs in the tool calls, not in the reply. ⭐ This is the same economy as the `DESIGN BRIEF`'s `spot-check` line: the reader (on mobile, per the interaction preferences below) can check *"was X considered and why not"* in one line; they cannot audit a walkthrough |

⭐ **The shape, concretely:**
```
Decision: <the answer, 1-3 sentences, with its file:line / design:§ basis>
Rejected: <alt A> — <the one fact that ruled it out>
          <alt B> — <the one fact that ruled it out>
Design docs checked: <doc> — applies because <X> / doesn't apply because <Y>
                      <doc> — applies because <X> / doesn't apply because <Y>
```
⛔ **A "decision" with no rejected-alternatives line is not this contract** — it means only one option was
ever considered, which is what obligation ① exists to prevent.

## Assistant interaction preferences

- ⛔⛔⛔ **UNDERSTAND FIRST, THEN ANSWER — and NEVER ask the user to decide without a LEAN** *(user, `2026-09-01`, verbatim)*: ⭐⭐ **the enforcement mechanism is the CLAIM TABLE — see the section directly above.** *"I expect you to understand the code and concepts. I do not see the code, I am on mobile. So when you ask me to decide something, i need your lean. And i expect you first of all study available design documents (as written in claude.md) and then study relevant code using both codebase memory and grep until you fully understand it and only then you derive some solutions or explanations. You shoudl NOT work from incomplete understaning, like shallow code searcg with grep only."*
  ⭐ **The order is fixed: ① design docs *(`R-129` — `docs/` then `.dev/`)* → ② code, via `search_graph` **AND** grep *(never one alone)* → ③ only then a solution or an explanation.**
  ⛔⛔ **A menu of options with no recommendation is work handed back to the user** — they cannot open the code to break the tie. ⭐ **Every choice offered carries a named lean, its blast radius, and what would change the lean.** ⚠ **If understanding is genuinely incomplete, SAY WHICH PART and what would settle it** — ⛔ do not present a half-measured guess in the register of a conclusion.
- ⭐⭐ **GLOSS EVERY ID AND SHORTHAND ON FIRST MENTION IN A REPLY** *(user, `2026-09-01`: "I do not have the list in front of my eyes so i have no idea what these mean. When referring to these, pls give mo a short few words summary in parenthesis like 'CE-147 (here the single line summary what CE 147 is about)'")*.
  ⭐ Applies to **task/ruling ids** — `CE-147 (where the position-shadow attach belongs)` — **and to any local shorthand a document invented**: ⛔ *"host (b)"*, *"lane 3"*, *"case ②"* are meaningless in chat ⇒ **expand them** — *"host (b) — SimHost"*. ⚠ **This is IN ADDITION to the GitHub link below, not instead of it.**
- **Ask questions in plain chat text, never with the question/multiple-choice widget** (do not use the `AskUserQuestion` tool). List options as normal prose the user can reply to.
- **⭐ Always give GitHub links to DOCS *and* TASK IDS** *(user, `2026-08-17`: "i am on mobile"; extended `2026-08-26`: "write task ids like QA-006 and docs like architect questions or handoffs as github links so i can quickly take a look")*. Whenever chat mentions a **document** *(design, architect question, handoff, report, plan)* **OR a task id** *(`QA-006`, `CE-046`, `MX4b`, `BP-###`, `AX-###`, …)*, render it as a GitHub **blob link on the current working branch**:
  `https://github.com/pjanec/HROT/blob/<branch>/<path>` — a doc links to its file *(e.g. `…/docs/blueprints/PLAN_Remaining_Work.md`)*; ⭐ **a task id links to its owning doc** — the tracker row it lives in *(`…/docs/blueprints/Blueprint_Issues_Tracker.md`)*, or the design/report that defines it. ⛔ Do NOT print a bare id with no link — the user is on mobile and cannot grep for it.
  ⚠ **Push first** — a link to an unpushed commit 404s. ⭐ **SVGs too**; GitHub renders them from the blob page.
- ### ⭐⭐⭐ RUN ANYTHING SLOW IN THE BACKGROUND — **so the user is never locked out of the conversation** *(user, `2026-09-12`; ⚠ asked TWICE — the first time it was agreed to and never written down, which is why it is a RULE now and not a habit)*
  > 🔒 **User, verbatim:** *"can you run the potentially long like builds and sezrches as backgrounf tasks so that i can keep talkin with you without interrupting what you arr waiting for?"*

  ⛔⛔ **A foreground long-running command BLOCKS THE USER, not just me.** ⭐ They cannot add a correction,
  change scope, or ask a question until it returns — and on this repo the corrections are where most of
  the value has come from. ⇒ 🔒 **the cost of a foreground build is not its wall-clock, it is the round
  trip the user could not make.**

  | ⭐ run in the BACKGROUND *(`run_in_background: true`)* | ⭐ foreground is fine |
  |---|---|
  | ⛔ **any `dotnet build`** — even one project *(~8–30 s measured)* | a single `grep` / `scripts/find.sh` *(sub-second)* |
  | ⛔ **any `dotnet test` / `quick-check.sh`** *(8 s … 180 s)* | `Read`, `Edit`, a targeted `sed -n` |
  | ⛔⛔ **`run-system-tests.sh` / anything E2E** — `T3` already says never a foreground blocker | `git status` / `git log` / a gate script *(`tracker-counts.py`, `rulings-check.py`, `design-digest.py` — all sub-second)* |
  | ⛔ **a repo-wide sweep** — an unbounded `grep -r` over `Hrot/ FDP/ Stride/`, a `find` over `.dev/`'s ~2900 files | a scoped grep under one project |
  | ⛔ **`dotnet restore`, `index_repository`, a cold Roslyn workspace** *(~59 s)* | `search_graph` / `search_code` *(sub-second)* |

  | ⭐ the habit | |
  |---|---|
  | ⭐⭐⭐ **START the slow thing, then KEEP WORKING** — read the next file, draft the design edit, prepare the next measurement **while it runs** | ⛔ do not start a background task and then idle waiting for it; ⭐ that is the same block with extra steps |
  | ⭐⭐ **BATCH the independent ones** — kick off the build AND the wide search in the same turn | ⛔ never serialise two things that do not depend on each other |
  | ⚠ **the ONE exception** | ⭐ when the very next action depends on the result **and** there is genuinely nothing else to do — ⛔ and even then, say so, so the user knows they are waiting and why |
  | ⭐ **a user message arriving mid-task is NOT an interruption to apologise for** | ⭐ it is the whole point of running it in the background — read it and fold it in |

  #### ⛔⛔⛔ NEVER POLL A BACKGROUND JOB — **the harness NOTIFIES you when it ends** *(user, `2026-10-05`)*

  📌 **Measured cost: ~15 of 22 minutes, on a fix whose real build+test time was ~4 minutes.** I waited on two
  background jobs with a foreground `until grep … && tail -1 $f | grep -q "Passed!"; do sleep 5; done`. ⛔ **The
  harness appends a blank line and `[exited with code N]` to every background output file**, so `tail -1` never
  matched — each wait ran to its 10-min timeout (jobs actually ended 19:20:43 and 19:30:47; waits returned 19:29:59
  and only when the user interrupted). ⚠ **And a foreground wait blocks the user exactly like a foreground build.**

  | ⭐ the rule | |
  |---|---|
  | ⭐⭐⭐ **start the job with `run_in_background: true` and DO NOT WAIT ON IT** — keep working; the `<task-notification>` arrives when it ends | ⛔ no `until …; do sleep; done` loop, foreground or background, for a job the harness already tracks |
  | ⭐⭐ **if a poll is truly needed** *(external state the harness cannot see)*: match the WHOLE file (`grep -q "Passed!\|Failed!" $f`), never `tail -1` | ⛔ the file's last line is the harness's `[exited …]` trailer, not your command's output |
  | ⭐ **when a wait returns on its TIMEOUT, that is a finding** | 📌 check the output file's mtime (`ls -l --time-style=+%T`) — it says when the job really ended, and whether the wait was the bottleneck |

- ### ⛔⛔ NO SCHEDULED CHECK-INS JUST TO WATCH OTHER LANES *(user, `2026-10-17`)*
  > 🔒 **User, verbatim:** *"Please do not use triggers just to check if other lane advanced. they block on my approval input so
  > you can not continue. Instead simply check other lanes for new content after finishing a turn."*

  | ⭐ the rule | |
  |---|---|
  | ⛔ **never `send_later` / `create_trigger` a "check the other lanes" reminder** | ⭐ each firing waits for the user's approval, and the session stalls until they give it |
  | ⭐⭐ **instead: `git fetch` at the end of each piece of work** | a working lane fetches `origin/coordinator` for new `HANDOFF_*` / `STEER_*` / `NOTE_*` addressed to it — ⭐ only the coordinator writes those (the lane protocol `2026-12-31`); ⛔ a lane does not read the coordinator's `PLAN_*` files — every task it is given is in a handoff ADDRESSED TO IT, complete on its own (user: *"they should not check your plans, they check the handoffs and notes addressed to them"*); ⭐ the coordinator fetches every lane for its reports and `NOTE_*_To_Coordinator_*` |
  | ⭐⭐ **EXCEPTION `2026-11-18` — the hourly SELF-WAKE-UP after a rate-limit stop** (R-4291) | 🔒 user: *"pls write that to the handoffs, no testing first"* — a lane on a handoff under `PROTOCOL_Autonomous_Lanes.md` creates ONE hourly scheduled task into ITS OWN session that resumes its queue — or, when the queue is empty, takes new handoffs addressed to it; ⛔ never deleted (R-4292) (§1a there); ⛔ otherwise still never a trigger to watch other lanes |
  | ⭐⭐ **EXCEPTION `2026-12-04` — the coordinator's hourly LANE CHECK, asked for by the user** | 🔒 user: *"pls enable hourly automatic wakeup checking for notes from other lanes"* · *"periodical hourly wake ups … were working just fine on other lanes … the lane itself should not try changing the hooks which would block it on approval"* — ONE hourly scheduled task into the coordinator's own session: fetch the lanes, merge, steer; nothing new ⇒ one line, no commit. ⛔⛔ **A firing never does anything that needs approval**: no edits to hooks, `.claude/settings*.json`, permissions or MCP config, and no creating / changing / deleting scheduled tasks |

- ### ⭐⭐⭐ SONNET DELEGATION *(user, `2026-10-26`, revised `2026-10-29`)*
  📐 Measured `2026-10-29`: a fresh agent spent ~100k+ tokens re-reading before any work, and 8–42 min per task — mostly cold builds and broad
  test runs, not code. Three parallel agents hit the 5-hour rate limit twice.

  **Who does what**

  | | |
  |---|---|
  | ⭐⭐⭐ **Sonnet: every WELL-SPECIFIED build task, small ones too** — the brief can name the files, the seam to reuse and success conditions a test decides | mirroring a pattern, wiring, tests, measurements, a scoped fix |
  | ⭐⭐⭐ **Opus: what needs judgment** — design and trade-offs · a defect whose cause is unknown · subtle semantics (scheduler, IR, compiler, wire, replay timing) · cross-lane or ambiguous work · reviews · merges | ⭐ the test: if the brief would have to say *"figure out why"* or *"decide which"*, it is Opus's |
  | ⭐ **No warm worker and a one-file fix?** Do it directly | a cold start costs more than the fix |

  **How the worker runs**

  | | |
  |---|---|
  | ⭐⭐⭐ **ONE standing worker at a time, kept warm and REUSED** — the next task goes to it with `SendMessage`, naming only the delta | a fresh agent only after a container restart or when its context is too full; record its id in the resume doc |
  | ⭐⭐⭐ **In the main checkout, no worktree** (warm `bin/obj`) | both sides commit ONLY their own files, by path — never `git add -A` |
  | ⭐⭐ **One build at a time on the machine** — the worker builds test projects one after another; Opus does not start a build while the worker is building | parallel builds of the same projects fight over one compiler |
  | ⭐ **After a killed worker: `git diff` its WIP for leftover mutations before anything else** | |

  **The brief and the review**

  | | |
  |---|---|
  | ⭐⭐⭐ **The brief hands over what Opus measured** — file:line, the seam, the test class to extend — and **checkable success conditions**; Opus writes any design first | ⛔ never "make it work", never ask it to re-discover |
  | ⭐⭐ **Gates in the brief: the touched test classes + every class that exercises the changed seam (integration included)**, each new rail red-proved by a compiling mutation; exact build/test commands | broad suites once, after the merge, by Opus in the background |
  | ⭐⭐⭐ **PROOF IS PROPORTIONATE TO RISK** *(user, `2026-10-30`: "half an hour testing for outside terrain area? isnt that a bit too much?")* — a VISUAL / cosmetic change (a mesh, a shader, a pose, a colour) red-proves ONE key rail and gates only the touched test classes; the full mutation set and the broad gates are for sim, wire, scheduler, replay and cross-node changes | 📌 the hilly apron spent ~15 min on 8 mutations (a rebuild each) for drawn ground outside the playable area |
  | ⭐⭐⭐ **Sonnet writes its own tests and works until they pass; Opus does NOT re-run them** — the review is: do the tests assert what matters, and is the code right (read the diff) | a test that misses what matters goes back to the worker with the missing case named |
  | ⛔⛔⛔ **Verify every "cannot be done / does not exist / not reachable" claim before accepting it** — one grep for a precedent | 📌 a worker claimed `EditorSubsystem` cannot run headless; `TheEditorRunsTheOrchestratorCoreTests` already did it |

- **Build general, not just minimal (round-out):** when a task needs a generic node, implement the whole obvious set rather than only the one value the immediate task needs — e.g. the `Compare` node ships every `ComparisonOperator`, not just `==`; an operator/enum-keyed node covers the full enum. Proactively add closely-similar, generally-useful companions (the arithmetic/boolean peers of a comparison node) when they reuse the same machinery and are plausibly usable. Default toward completeness over minimalism. Balance against the architect's demand-driven caution: if a round-out means a whole new *speculative* vocabulary or contradicts an explicit architect ruling, flag it for a quick nod first rather than silently building it — but don't be stingy with cheap, obvious generality.
- **Prior-art discipline (the seam law):** in this codebase a *"we need a shared X"* almost always means **X already exists and is under-adopted** — 24 measured instances so far. So every design opens with a prior-art pass, and that pass **starts with `search_graph`, not grep** (see the Codebase Memory section above — this is the rule that keeps getting skipped). Two failure modes to name explicitly: ⚠ **never read a reference *count* as adoption** — open the call sites; and ⚠ *"the seam is unused"* has two very different meanings — an interface nobody calls, versus one called every frame with a dead parameter. The fixes differ completely.
- **Architect-questioning discipline (engine-rules gate):** no non-trivial capability / node / slice starts without a design, and no non-trivial design ships without an **architect pass**. For each non-trivial task, draft an `docs/blueprints/Architect_Question_N_*.md` mirroring the existing Q#2–Q#5 docs (decision-shaped sub-questions A/B/C/D + Claude's recommended lean + the reuse-vs-build tradeoff for each), record the answers in that doc, **then** build. Trivial mirror-pattern nodes (a documented recipe already exists) may proceed on a short in-repo design note without a full architect round.
  - ⛔⛔ **`2026-08-16` — the NotebookLM architect was GENERALLY UNAVAILABLE.** ⭐ **User, verbatim:** *"notebooklm architect is generally unavailable now, but lets keep writing architect questions as till now, this helps isolate truly architectural issues with large blast radius."* — ⚠ **superseded `2026-09-06`, see below.**
  - ⭐⭐ **`2026-09-06` — the architect is REACHABLE AGAIN, through a relay.** A NotebookLM notebook holds a snapshot of this repo's sources **and** design docs; a cloud session reaches it through a git-backed job queue (`~/nlm-ops`, project `simhost`).
  - ⭐⭐⭐ ⛔ **READ THIS BEFORE USING IT** — the full procedure, the rules, the commands and the failure modes live in one place and are kept current there: [**consulting-the-architect.md**](https://github.com/pjanec/NotebookLmTools/blob/main/docs/consulting-the-architect.md). ⛔ Do not copy it here; it changes as the tools do.
  - ⭐ **User, verbatim (`2026-09-06`):** *"notebook lm is just an additional feedback that can contribute to the final resolution of the questions"* · *"not completely automatically and unnoticed — user should still have the last word."*
  - ⇒ ⭐⭐ **KEEP WRITING THEM — the document is the deliverable, not the relay.** Its value is **triage**: forcing a question into decision-shaped options with leans and blast radius is what separates *"a design call"* from *"a thing to just build."*
  - ⇒ ⛔⛔ **The three non-negotiables** *(in full in that doc)*: ① the **user decides** — a relayed answer is one input to the joint working session, never a ruling and never a reason to start building; ② **never relay silently** — say you intend to ask, show the question, report the answer as an input rather than a finding; ③ **verify every load-bearing claim against source** and attribute it, because it hallucinates plausible names and states inference as fact.
  - ⇒ ⭐ **The document format does not change.** Keep writing `docs/blueprints/Architect_Question_N_*.md` exactly as now — same STATUS block, same user quotes, same retraction and known-rot discipline. A relayed answer is folded in as evidence.
  - ⭐ **Historical architect answers stay authoritative** — prior sessions' answers repeatedly redirected the approach, and nothing retracts them. Treat this as load-bearing, not ceremony.
  - ### ⛔⛔⛔ `2026-09-09` — **MEASURED ON THREE CONSECUTIVE ASKS: 1 of 3 PAID. Here is what separates them.**
    📐 `Q68` *(one gizmo focus registry)* relayed three asks in one session. ⭐ The scoring is the rule:
    | ask | shape | outcome |
    |---|---|---|
    | #1 | the whole document, **my lean on every sub-question** | ⛔⛔ **NEGATIVE.** Skipped two sub-questions, answered a third it had rewritten, and recommended a class that **does not exist in FDP** — time spent disproving it |
    | #2 | one sub-question, leans stripped | ⛔ **~ZERO.** It agreed with me — ⚠ **citing MY OWN question document as its evidence**, because the refresh had ingested it |
    | #3 | **evidence-only**, no options, no leans | ✅ **PAID.** Two verified facts I did not have, one of which settled the question |
    - ⭐⭐⭐ **① ASK FOR EVIDENCE, NEVER FOR A VERDICT.** ⛔ A verdict from something that has read your verdict is worth nothing. 📐 Every gram of value in `Q68` came from *"what produces X? name the producers and what fills their fields"* — ⛔ none from *"which option should we pick?"*
    - ⭐⭐⭐ **② MEASURE LOCALLY FIRST, AND ASK ONLY WHAT SURVIVES.** 🔴 **The decisive fact — `GlobalGizmoManager.Execute` never reads `evt.Token` — was ~50 lines inside a file this session had ALREADY OPENED TWICE.** ⛔ The architect had no better access; it simply read the whole file. ⇒ 🔒 **the counterfactual was never "an architect", it was a better reading habit** — see the `WHOLE-FIELD READ` rule below.
    - ⭐⭐ **③ ASK BEFORE COMMITTING THE QUESTION DOCUMENT.** ⛔⛔ A refresh ingests `docs/`, so a committed `Architect_Question_*.md` **puts your own leans into the corpus** and the answer cites them back. 📌 That is exactly what made ask #2 worthless. ⇒ **ask → then commit**, never commit → refresh → ask.
    - ⭐⭐ **④ THE ENFORCEABLE FORM OF "IGNORE MY LEANS"** *(user, `2026-09-09`)* — ⛔ *"ignore"* is unverifiable and can make it manufacture disagreement to look independent. ⭐ Instead: *"`<doc>` is my own reasoning, not evidence — **do not cite it to support a factual claim**."* 🔒 **Compliance is CHECKABLE** — read the citations. 📐 Ask #2 cited it; ask #3 did not.
    - ⭐⭐ **⑤ SAY WHAT A NON-ANSWER LOOKS LIKE, AND MEAN IT.** ⭐ Naming *"no producer found"* and *"not determinable from sources"* as **good answers** is what produced honest ones instead of plausible reconstruction. ⛔ Without that permission it fills the gap.
    - ⭐⭐ **⑥ WHERE IT GENUINELY BEATS YOU: a sweep across ASSEMBLIES.** 📐 Ask #3 enumerated the producers of five event types across **four** — `GizmoMap.Contracts`, `Fdp.Presentation`, `Hrot.Network.NED`, `Fdp.Toolkits` — in one pass. ⇒ ⭐ **relay the questions that span more modules than you can hold at once**; ⛔ **not ones a targeted read settles**, which is most of them.
    - ⚠ **⑦ COST IT HONESTLY.** ~1–4 min per ask, several for a refresh, **plus your verification time, plus the time to disprove anything wrong.** ⛔ *"Ask few well-formed questions, never in a loop"* is the tool's own rule and it is right.
- ### ⛔⛔⛔ THE WHOLE-FIELD READ — **when the question is "what does this MEAN?", read EVERY method that touches it** *(`2026-09-09`)*
  🔴 **The miss that produced this, and it is the generic form of a failure this file already records twice.** `Q68` asked what `DataDrivenGizmoSystem._focusedGizmo` means. I read the methods **adjacent to my edit** — `Unregister`, `CancelInteractiveTools`, `DeactivateGizmo` — concluded the second meaning was an undesigned *"fallback"*, and wrote an architect question about it.
  📐 **`GlobalGizmoManager.Execute`, in a file I had opened twice, delivers every raw input event to `_focusedGizmo` and NEVER READS THE TOKEN.** ⇒ the two arbiters run the **same policy**; there was no second meaning, and the question need not have existed.
  | ⭐ the rule | |
  |---|---|
  | ⭐⭐⭐ **A question about what a FIELD MEANS is answered by every method that reads or writes it — not by the ones near your change** | ⛔ `grep -n "_theField" <file>` and open **each** hit. It is seconds |
  | ⭐⭐ **A field with TWO apparent meanings is the trigger** | 📌 that shape is usually *one* meaning you have only half-read — ⛔ or a genuine overload, and you cannot tell which from a partial read |
  | ⭐⭐ **Check the SIBLING implementation before calling something undesigned** | 🔒 if two classes implement one concept, the other one is the cheapest available spec. 📌 `GlobalGizmoManager` was the answer to a question I asked about `DataDrivenGizmoSystem` |
  | ⚠ **it is the same failure as `CE-147`** | *"read the branch, not the ten lines above it"* — ⭐ generalised: **read for what would FALSIFY the framing, not for what serves the edit** |
- **Diagrams — ⭐⭐ MERMAID UML for architecture, SVG for explainers** *(user, `2026-08-20`, superseding the earlier SVG-first rule)*.
  - ⭐⭐⭐ **Architecture ⇒ standard UML in Mermaid**: `classDiagram` · `sequenceDiagram` · `stateDiagram-v2` · a `graph TD` package/dependency view. ⭐ **Clear and unambiguous beats pretty** — a class diagram states multiplicity, ownership and realisation in a way prose cannot fudge.
  - ⭐ **Hand-authored SVG stays for NON-UML explainers** — memory layouts, timelines, byte-packing pictures, anything with no standard notation.
  - ⛔ **Never both for the same thing.** Two pictures of one architecture rot apart; delete the loser.
  - ⚠ **VALIDATE every Mermaid block before pushing** — ⛔ a syntax error renders as an error box on GitHub, which is worse than no diagram. 📌 Real case (`2026-08-20`): `Default` is a **reserved word** in `stateDiagram-v2` and only the parser caught it.
    ```bash
    MERMAID_PREFIX=/tmp/mm node scripts/mermaid-check.mjs <file.md>   # parses every block
    ```
  - ⭐ Keep box labels short so text is not clipped.
- ### ⛔⛔ NO SCREENSHOTS IN GIT *(user, `2026-10-30`)*
  > 🔒 **User, verbatim:** *"no screenshots to repo please. to big and wastefull for git."*

  ⛔ Never commit a rendered PNG/JPG (a rail's frame, a live still, a before/after) — it bloats every clone for good. ⭐ Render to the scratchpad and
  show it in chat (`SendUserFile`); a doc names the rail that renders it (`HROT_RAIL_SHOTS=<dir>`) instead of linking an image. ⭐ Hand-authored SVG
  diagrams (small text) are not screenshots and stay allowed.
  ⭐ **The ONE exception (user, `2026-11-06`, R-4117): the entity thumbnail ATLAS pages** — `Hrot/Engine/Hrot.Presentation/Thumbnails/entities-<n>.jpg`
  (JPEG q85, ~270 KB each) and their index are committed, because they are embedded in the executable. Only `scripts/thumbnails.py --pack` /
  `--add-image` writes them (`docs/DESIGN_Add_Entity_Picker.md` §2j) — ⭐ **and each scenario's `scenarios/<name>/preview.jpg`** (320 × 180, ~7 KB,
  beside its `scenario.json`; user, same day). ⭐ **And each terrain's `assets/terrain/<name>/preview.jpg`** (small JPEG, by the same script; user, R-4135). ⛔ Every other render (rail frames, live stills, before/after) stays out of git.
- ### ⭐⭐ A VISUAL MOCKUP IS AN ACCEPTANCE SPEC — **the build must LOOK like it** *(user, `2026-11-06`, R-4138)*
  > 🔒 **User, verbatim:** *"I wish the result really looked liked that design (nicely aligned edit controls, colored icons etc.) Usually the result
  > after coding is different and not so nice so some explicit requirement for fidelity would be nice."*

  | ⭐ the rule — for any UI slice that has a mockup in its design | |
  |---|---|
  | ⭐⭐ **layout is MEASURED, not eyeballed** — a frame rail reads the item rectangles (`GetItemRectMin/Max`) and asserts the mockup's alignment (controls at one x, one frame height, fixed slots) | ⛔ "looks about right" |
  | ⭐⭐ **the named icons and colours are asserted** — the cell / token the design names, never a stand-in | 📌 icons are FontAwesome glyphs drawn in the colour of their meaning — never monochrome (R-4139, `docs/UX/DESIGN_Colour_Icons.md`) |
  | ⭐⭐⭐ **EVERY UI-related design gets a mockup BEFORE it is built** *(user, R-4143: "way cheaper to define and change now than once it's coded")* — house style, generated by a script over `scripts/mockup_kit.py`, committed as SVG beside its design | ⛔ a UI design with no picture is not ready to build |
  | ⭐⭐⭐ **THE BUILDER CHECKS FIDELITY ITSELF — it never stops to ask the user** *(user, `2026-11-06`, R-4146: "that shouldn't need me when implementing … I would like many of these to be done autonomously overnight")* — it renders the real frame of each mockup state (`xvfb-run -a`, the rail's `HROT_RAIL_SHOTS`), reads it next to the mockup, fixes every deviation and renders again until they match | ⭐ the side-by-side goes into the report and the chat as an FYI, never a gate; a deviation ImGui cannot draw is built the closest way, the mockup and the design are updated to the as-built, and the report names it — ⛔ never a pause for confirmation |
  | ⛔⛔ **A MOCKUP SPECIFIES ONLY WHAT IT SAYS IT SPECIFIES** *(user, `2026-11-06`, R-4151: "it might result in some undesired removals from the replay browser")* — a surface the mockup omits, or draws for context, is OUT OF SCOPE: ⛔ never removed, restyled or rebuilt to match the picture | ⭐ every mockup names its scope in its caption and marks context as *unchanged*; ⭐ context is drawn from a MEASURED frame of the real UI (📌 the Replay Browser's transport, `ReplayTimelinePanel.DrawTransport`), never invented |
- **Keep documentation prose short.** Lead with visuals and terse tables; no long prose walls — they go unread. ⭐⭐⭐ **For DESIGN documents this is not a preference but an obligation — see *"DIAGRAM FIRST — the diagrams ARE the design; the prose SUPPORTS them"*** in the `NO IMPLEMENTATION WITHOUT UML` section: draw after the inventory and before you write, let the prose carry only *why*, and apply the deletion test to your own draft.

## ⛔⛔⛔ NO IMPLEMENTATION WITHOUT UML — **the design must name the CLASSES and the SEQUENCES** *(user, `2026-08-20`)*

> ⭐⭐⭐ **User, verbatim:** *"design documents, once they are about to be implemented, MUST describe the
> classes and sequences using the UML diagrams. And this should be checked by any task implementing the
> design. The diagram forces to think about the implementation in exact terms; they should be created
> after thorough analysis of the existing code to avoid duplicating existing implementation. Any
> possibility for reuse should be utilized."*

⭐⭐ **Why a diagram and not more prose.** ⛔ Prose can stay vague about the three things that decide
whether a batch succeeds: **which types exist · which ALREADY exist · what calls what, in what order.**
⭐⭐⭐ **A class diagram cannot.** Drawing one forces a name, a home, a multiplicity and an owner for every
box — and **an existing class drawn on the same canvas as a proposed one makes the duplicate obvious.**

### ⭐ The rule — **five obligations**

| # | ⭐ obligation | owner |
|---|---|---|
| **①** | ⭐⭐⭐ **A design marked buildable carries a `classDiagram`, a `sequenceDiagram` AND a MODULE-RELATIONSHIP diagram** *(a `graph TD` of which module/pack REGISTERS each system, which phase it lands in, and — ⭐⭐ **the load-bearing part** — **WHO CALLS IT EACH FRAME**)*. ⭐ Mark it in the STATUS block: `build-state: DESIGN │ READY-TO-BUILD │ BUILDING │ BUILT` | **coordinator** |
| **①a** | ⛔⛔⛔ **WHY THE MODULE DIAGRAM WAS ADDED** *(user, `2026-09-12`)*: 📌 **measured cost — a plan had to be rewritten after it was written.** A design prescribed *"move `LifecycleSystem` into `NetworkLifecycleSystemGroup` so it never runs during replay"*. ⛔ Prose hid that `ExecuteGroup` has **exactly ONE caller** — `NedReplicationModule.Tick` — so the group is a **private loop owned by one NETWORK module**, not a scheduler construct: on the editor *(`NullReplicationModule`)* and on BDC nodes it **never ticks**, and the move would have **silently stopped entity lifecycle** on both. ⇒ 🔒 **A class diagram shows what EXISTS; a sequence diagram shows ONE path. Only the module diagram shows WHAT IS NEVER REACHED — and "unreachable on host X" is the failure mode this codebase produces most.** ⭐ **Draw the dead edges** *(a group nobody executes, a system nobody registers)* **in a distinct colour and say so in a caption** | **coordinator** |
| **①b** | ⭐⭐⭐ **The diagrams live in the DESIGN, never in the batch** — ⭐ full rule in its own section below, *"THE DIAGRAMS LIVE IN THE DESIGN, NEVER IN THE BATCH"*. ⛔ Not restated here: 📌 two rule files stating one rule is how the `.dev`/`docs` order rotted | **both** |
| **②** | ⭐⭐⭐ **DRAW THEM AFTER THE ENUMERATION, NEVER BEFORE** — 📌 the `INVENTORY` rule feeds this one. ⭐⭐ **Every box that already exists is drawn as existing, with its file**, so a proposed class that duplicates it is visible on the same page. ⛔ **Any possibility for reuse must be UTILISED, not noted** | **coordinator** |
| **③** | ⭐⭐ **An implementing task CHECKS the diagrams before building**, and reports it: *"the design carries N classes and M sequences; what I built matches / deviates HERE and why."* ⚠ **A deviation is a finding, not a silent choice** — ⭐ argue it in the report, as every good batch already does | **implementation** |
| **④** | ⛔⛔ **A design with no UML is NOT ready to dispatch.** ⭐ A handoff citing one is a defect of the COORDINATOR — 📌 the same class of miss as `BP-355` *(named in a report, never turned into an item)* | **coordinator** |
| **⑤** | ⛔⛔⛔ **WHEN THE BUILD DEVIATES, FOLD THE AS-BUILT TRUTH BACK INTO THE OWNING DESIGN — before the batch closes**, marking the prior state SUPERSEDED. ⭐ Its own section below, *"THE DESIGN MUST REFLECT THE AS-BUILT"* | **implementation** |

### ⭐⭐⭐ DIAGRAM FIRST — **the diagrams ARE the design; the prose SUPPORTS them** *(user, `2026-09-12`)*

> ⭐⭐⭐ **User, verbatim:** *"the designs should focus on the diagrams and the prose should support them
> (diagram first)."*

⛔⛔ **The default failure is a wall of prose describing a structure, with a diagram appended as
decoration — or never drawn at all.** ⭐⭐ **Invert it: draw first, then write only what the picture
cannot say.**

| ⭐ | |
|---|---|
| ⭐⭐⭐ **DRAW BEFORE YOU WRITE** *(after the `INVENTORY` — obligation ②)* | ⛔ not "write the design, then illustrate it" |
| ⭐⭐ **the prose says WHY, never WHAT** | ⭐ *what* is structure — boxes, edges, multiplicity, order: **the diagram owns it.** ⭐ *why* is the rationale, the rejected alternative, the measured constraint, the blast radius: **prose owns that, and a diagram cannot carry it** |
| ⭐⭐ **every diagram carries a CAPTION naming what it shows that prose could not** | 📌 the model: *"what the picture shows that the prose hid"* — ⛔ a diagram with no caption is decoration |
| ⭐ **no structural fact stated in BOTH** | ⛔ two statements of one structure rot apart — the same reason a diagram may not live in a batch. ⭐ If prose repeats the diagram, **delete the prose** |
| ⭐⭐ **the CHECKABLE test, applied to your own draft** | 🔒 ***"if I deleted the prose, is this still buildable? if I deleted the diagrams, is it?"*** ⭐ A diagram-first design survives the first deletion and not the second. ⛔ If it is the other way round, the diagrams are decoration |

#### ⭐⭐⭐ WHY THIS IS NOT A STYLE PREFERENCE — **drawing FORCES a measurement prose lets you skip**

📌 **Measured `2026-09-12`, and stated precisely.** A plan was written as prose and prescribed *"move
`LifecycleSystem` into `NetworkLifecycleSystemGroup`."* ⛔ Prose let that sentence be written **without ever
asking who executes that group.** ⭐⭐ When the module diagram was drawn afterwards, the edge *"who calls
this each frame"* **could not be drawn without looking it up** — and the lookup found **one caller**, on a
host family where the group never ticks. ⇒ 🔴 **the plan's first step was unsafe and had to be rewritten.**

⚠ **Stated honestly: the MEASUREMENT falsified it, not the picture.** ⭐⭐⭐ **But the picture is what
COMPELS the measurement** — you can write *"it runs in the group"* in prose forever; **you cannot draw the
arrow without knowing where it comes from.** ⇒ 🔒 **that is the whole argument for diagram-first, and it is
the same mechanism as `INVENTORY`-before-design: a form that cannot be completed from assumption.**

### ⛔⛔⛔ THE DIAGRAMS LIVE IN THE DESIGN, NEVER IN THE BATCH — **a handoff REFERENCES them** *(user, `2026-08-21`)*

> ⭐⭐⭐ **User, verbatim:** *"the diagrams are to be written to designs to survive, not to ephemeral
> batches and tasks. batches should reference the designs, not being designs on their own."*

⛔⛔ **A handoff / report / review is EPHEMERAL — it now lives in `docs/blueprints/batches/` and is not
read again after the batch closes.** ⇒ ⭐⭐⭐ **A diagram drawn inside a handoff DIES with the batch, and
the design it belonged to never gets it.** 📌 The case: I put the `classDiagram`/`sequenceDiagram` for
`MIN`, the staged-edit and `T1/T2` **inside the handoffs** — and `T1/T2`'s was a straight duplicate of
`DESIGN_Time_Architecture.md` §9's own diagram.

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **UML — and any design content — goes in a `DESIGN_*` / `Architect_Question_*` doc** | that is the long-lived home; it survives compaction and batch archival |
| ⭐⭐ **the handoff CITES the design's diagram by DOC + SECTION** | *"build §9's `ISimClock` classDiagram"* — ⛔ it does not redraw it |
| ⛔⛔ **a batch that CONTAINS a `classDiagram`/`sequenceDiagram` is a SMELL** | either it is inventing design in a place that dies, or duplicating the design ⇒ **move it into the design and reference it** |
| ⭐ **if a change has no owning design yet, CREATE/EXTEND one** *(with the UML)*, then dispatch a handoff that points at it | ⛔ **do not let the handoff BE the design** — 📌 the `MIN` mistake |

⇒ ⭐⭐ **Obligation ① restated with a home:** the `classDiagram`+`sequenceDiagram` live in the **DESIGN doc**
marked `build-state: READY-TO-BUILD`; the handoff is a dispatch pointer to it. ⚠ **`design-digest.py`
already checks designs for UML and EXCLUDES `batches/`** — so a diagram put in a batch is unchecked too.

### ⭐ Gated — **a convention nothing checks is a convention that decays**

```bash
python3 scripts/design-digest.py --check    # buildable design + no classDiagram/sequenceDiagram => FAIL
MERMAID_PREFIX=/tmp/mm node scripts/mermaid-check.mjs <file>   # every block parses
```

⛔ **The gate cannot check that the diagram is TRUE** — ⭐ that is obligation ③'s job, and it is why the
implementing session reports the match rather than the coordinator asserting it.

### ⛔⛔⛔ THE DESIGN MUST REFLECT THE AS-BUILT — **a deviation goes BACK INTO THE DESIGN, not just the report** *(user, `2026-08-22`)*

> ⭐⭐⭐ **User, verbatim:** *"we need to update the design if the implementation went different direction.
> The implementor must make sure the design reflects the recent changes, marking the previous state
> there as superseded."*

⛔⛔ **Obligation ③ says a deviation is a FINDING argued in the report. That is necessary and NOT
sufficient** — 📌 **the report is EPHEMERAL** *(it lives in `docs/blueprints/batches/` and is not read
again after the batch closes — the same fact that put the DIAGRAMS in the design, not the batch)*.
⇒ ⭐⭐⭐ **a deviation recorded ONLY in the report leaves the design LYING**, and the next session reasons
off a design the code already left behind — 📌 exactly the *"code is behind the design"* disease inverted:
here the DESIGN is behind the code.

| ⭐ the rule — **the implementing session, before the batch closes** | |
|---|---|
| ⭐⭐⭐ **UPDATE the owning `DESIGN_*` / `Architect_Question_*` doc to the AS-BUILT** | ⛔ the classes, the sequences, the seam members, the run-state table — whatever the build changed. ⭐ **The diagram is TRUE again**, which is what obligation ③ can only assert, not fix |
| ⭐⭐ **MARK the prior state SUPERSEDED — do not silently overwrite** | ⭐ use the STATUS block *(`known-rot` / `stale-below` / `superseded-by`)* and move dead content to a `## ⛔ HISTORY` heading, or delete it — 📌 the *"DESIGN DOCUMENT FORMAT"* rules. ⚠ **A reader must never quote the pre-deviation state as current** |
| ⭐⭐ **CITE the design edit in the report** | *"deviated HERE; design updated at §N, prior state moved to HISTORY"* — ⛔ the report POINTS to the durable record; it does not BE it |
| ⚠ **the coordinator VERIFIES the design was updated on merge** | ⛔ a report that argues a deviation but leaves the design stale is an INCOMPLETE batch — send it back, do not merge the lie |

⭐⭐ **Why this is the implementor's job and not the coordinator's** *(same logic as obligation ③)*: only
the session that wrote the code knows exactly how it diverged and why. ⛔ **The coordinator asserting the
as-built from a diff is the mirror error** — it reasons from *how it IS* without the *why*. ⇒ ⭐ **the
builder writes the truth into the design; the coordinator checks it is there.**

📌 **Good precedent already exists — name it so it becomes the norm, not the exception:** the TIME lane
folded its `RestorePostTick()`-seam trim and the drain-as-PULL correction back into
`DESIGN_Time_Architecture.md` §10 *(its report says "§10 carries the correction in its own words")*.
⭐ **That is the behaviour;** this rule makes it an OBLIGATION rather than a good habit some batches keep
and others forget.

### ⛔⛔⛔ AN INVESTIGATION THAT LEARNS SOMETHING MUST UPDATE THE OWNING DESIGN — **not just the report** *(user, `2026-09-02`)*

> ⭐⭐⭐ **User, verbatim:** *"we need claude.md rule to actively search update and maintain the relevant
> designs when we have investigated some topic for example during test fixing etc."*

⚠⚠ **`R-129` and obligation ⑤ do NOT cover this, and that is the gap.** ⭐ `R-129` says **READ** the design
before you touch a feature. ⭐ Obligation ⑤ says fold back a **BUILD DEVIATION**. ⛔⛔ **Neither fires when
you learn something while DEBUGGING, TRIAGING A RED, or CHASING A TEST** — and that is where most findings
actually come from. ⇒ **the finding lands in a report, the report is ephemeral, and the design stays
wrong.**

📌 **Measured on `2026-09-02`, in ONE session** — every one of these was learned during test/red work and
**would have died in a batch report** if the user had not pushed:

| what was learned while fixing/triaging | where it belonged |
|---|---|
| `CE-113` already fixed `AccelGain`, so `CE-103`'s tracker explanation was **stale and misleading** | the `CE-103` row |
| the integration harness projected **5 translators where production has 6** | `DESIGN_Entity_Creation_Unification` §6 ⑥ |
| acceptance ⑪'s condition was **too weak** — the pack itself publishes the event | that design's §6 ⑪ |
| IG registers **no scenario-save handler**, which is what actually enforces the IG persistence rule | `DESIGN_Node_Roles_And_Policies` §7.1 |
| the scenario extractor **strips ownership** rather than filtering on it | same doc, §7.2 |

### ⭐ The rule — **three obligations, all cheap**

| # | ⭐ obligation |
|---|---|
| **①** | ⭐⭐⭐ **When an investigation establishes a durable fact** — a root cause, a refuted lead, a measured invariant, *"X is already fixed"*, *"the enforcement is actually Y"* — **SEARCH for the owning design and UPDATE IT.** ⛔ Writing it only in a report, a tracker row's tail, or a commit message is **insufficient** |
| **②** | ⭐⭐ **SEARCH BOTH TREES: `docs/` FIRST, then `.dev/`** — ⚠ and search by TOPIC, not by a guessed filename. 📌 `2026-09-02`: a filename filter of `scenario\|sav\|persist` **missed the `cgf-scn` programme entirely** because the folder says *"scn"*, and the session then asserted *"no such design exists"* — **twice**. ⇒ ⛔ **grep the CONTENT, and never conclude "it does not exist" from a name filter** |
| **③** | ⭐⭐ **If no owning design exists, say so explicitly** — *"searched `<where>`, no owning design; finding recorded in `<X>`"* — ⭐ and **create or extend one when the finding is load-bearing.** ⛔ A durable fact with no durable home is the disease this rule treats |

⭐ **The checkable artefact:** the report/commit **NAMES the design and section it updated** — *"folded into
`DESIGN_Foo.md` §4"* — exactly as obligation ⑤ already requires for deviations. ⛔ **A batch that fixed a
test and touched no design is not automatically wrong** *(many fixes teach nothing)* — ⚠ **but a batch that
ROOT-CAUSED something and touched no design is.**

⚠ **Why this is not just "be diligent":** every finding in the table above was **measured, written down in
chat, and would still have been lost.** ⇒ ⭐ the rule is about the DESTINATION of a finding, not the effort
of making it.

## ⭐⭐⭐ DEVELOP ON MINIMAL DATA — **no big terrain unless the feature needs one** *(user, `2026-12-25`)*

> 🔒 **User, verbatim:** *"feature development should use minimalistic data to avoid unnecessarily long loading times"* · *"we do not use any big
> terrains for development of features unless the feature requires a big terrain."*

⭐ A scenario, rail or test run uses the SMALLEST data that shows the feature — terrain first, then units and run time. 📌 Measured: `coast` (2 × 2 km)
loads in 24–62 s on every run, `indirect-fire-range` in 0.6 s. ⭐ No small terrain has what the feature needs ⇒ make a small one, before the first run.

## ⭐⭐⭐ DEBUG FROM THE RECORDING FIRST, INSTRUMENT SECOND *(user, `2026-12-31`, CE-3935)*

> 🔒 **User, verbatim:** *"what is your opionion on suggesting it as primary analysis mechanism for the development of HROT using AI agent like you?
> would that be more effective than instrumenting every time when debugging some issue, at least for the first attempts"* → *"yes pls add the rule"*

⭐ Every live run records itself, and the recording holds every component of every unit at every frame — each behaviour's own state included.
⇒ a question about what happened is answered from ONE run's recording over HTTP, ⛔ not by adding log lines, rebuilding and re-running.
📄 **The how-to: [`docs/RUNBOOK_Replay_Analysis_Over_Http.md`](../docs/RUNBOOK_Replay_Analysis_Over_Http.md)** (the routes, the question → call table, the traps).

| ⭐ the habit | |
|---|---|
| ⭐⭐⭐ **reproduce ONCE with recording on, keep it** (`POST /exercises/keep`), **then ask the recording** — `POST /replay/search` (when) → `POST /replay/seek` (go there) → `GET /entities/{id}` · `/brain` · `/journal/history` (why) → `POST /replay/advance-frames` + a breakpoint (the next moment) | 📐 measured on `s6-traffic-stop`: a search over 10 000 frames ~2–3 s; it found two defects no rail had (CE-3936, CE-3937) |
| ⭐⭐ **instrument only when the recording cannot answer — and SAY which case it is** | ① a value computed and thrown away inside one tick (a score not picked, a rejected candidate) · ② the ORDER of writes within one tick · ③ performance, threading races, wall-clock timing (profilers, `HROT_READ_CHECK`, `stepped-hash.py`) · ④ a cluster perspective whose node has no brain (SimHost, IG) — breakpoints follow the brain node (G9 closed by CE-13431, the seek crash by CE-3939, `2027-01-01`) |
| ⭐⭐ **the same instrumentation needed TWICE ⇒ make it RECORDED state, never a log line** | keep it in the behaviour's state or the brain journal — every later recording then holds it, searchable |
| ⛔ **a gap in the machinery is a finding** | fix it or file it against the runbook's owning design ([DESIGN_Replay_Browser_Debug_Http §8](../docs/DESIGN_Replay_Browser_Debug_Http.md)) |

## ⭐⭐⭐ THE THREE TEST TIERS — **run what the change earns** *(user, `2026-08-20`)*

> ⭐⭐ **User:** *"the amount of tests run for every small fix is rendering the iteration time
> unbearable… The tests rarely catch real bugs."*

⛔⛔ **The first half was a MISDIAGNOSIS, and measuring it is what fixed it.** 📐 On this repo:

| step | time |
|---|---|
| `dotnet build` *(restore + dependency graph)* | ⛔ **79 s** |
| `dotnet build --no-restore` | ⭐ **16 s** |
| `dotnet test --no-build --filter <one class>` | ⭐⭐ **3 s** |
| `dotnet test --no-build` *(Blueprints, 3 870 tests)* | ⚠ **179 s** |

⇒ ⭐⭐⭐ **For a small fix the cost was never the tests. It was RESTORE.**
⇒ ⭐ **`scripts/quick-check.sh <proj> [filter] [--isolated]` — measured 8 s end to end.**

⛔⛔ **AND IT REFUSES TO TEST A FAILED BUILD** — 📌 `dotnet test --no-build` runs a **STALE BINARY** and
prints `PASSED`. ⚠ **That happened twice in one session**; both times it looked like a green.

#### ⛔⛔⛔ THE SECOND STALE-BINARY TRAP — **BUILD THE *TEST* PROJECT, NEVER THE PRODUCTION ONE** *(measured `2026-09-18`, terrain batch ②b)*

🔒 **The rule, in one line:** ⭐⭐⭐ **a TEST project's build copies the production assembly into its `bin`;
the reverse does NOT happen.** ⇒ ⛔⛔ **`dotnet build <production.csproj>` followed by
`dotnet test <tests.csproj> --no-build` runs the test project against the assembly its `bin` held BEFORE
your change** — and prints a confident green.

📌 **Measured, and it produced a FALSE GATE ROW in a report the coordinator had already merged.** The
batch built `Hrot.Orchestrator` *(production)*, then `--no-build` tested `Hrot.Orchestrator.Tests`; the
test `bin` still held the pre-change `Hrot.Orchestrator.dll`, so a **RED rail printed as PASS** and was
reported as *"160 passed / 3 pre-existing"*. ⚠ **Confirmed by dll timestamps**, and the red was real: the
rail asserted `NotEqual` on the two 2PC phases' transaction ids — **pinning the very defect the batch had
just fixed** *(the node stages under the prepare's id and consumes that staging in the commit, so two ids
leave every commit unable to find its own prepare)*.

| ⭐ the checkable habit | |
|---|---|
| ⭐⭐⭐ **build the project you are about to TEST** | `dotnet build <tests.csproj> --no-restore` → then `--no-build` for every run after. ⛔ Building the production project is **not** a substitute |
| ⭐⭐ **`scripts/quick-check.sh <proj>` already does the right thing** | ⭐ it takes the **test** project — ⛔ the trap is only hit by hand-rolled `build X && test Y` pairs |
| ⭐⭐ **when a gate row looks TOO clean after a behaviour change, check the dll timestamp** | 📌 `ls -l <tests>/bin/*/Production.dll` vs your commit time — seconds, and it is the only thing that distinguishes this from a genuine pass |
| ⚠ **this is DIFFERENT from the failed-build trap above** | ⛔ there the build failed and the old binary ran; ⭐ **here the build SUCCEEDED — just not the one that mattered.** No error appears anywhere |

#### ⛔⛔⛔ THE THIRD STALE-BINARY TRAP — **`--no-restore` AFTER A MERGE THAT ADDS A DEPENDENCY** *(measured `2026-10-20`, behaviors)*

📌 **Measured cost: ~2 hours and a false alarm about ~35 "broken" scenario tests.** Backend's merge wired a new package
(`Fdp.Toolkits.Spatial.Bepu` → `BepuPhysics`) into the graph. ⭐ Every later build in the tree used `--no-restore` *(the rule above
tells you to)* and printed **`0 Error(s)`** — ⛔ but the test projects' `obj/project.assets.json` predated the merge, so **the new
packages never reached their `bin`**. ⇒ the terrain index failed at load, the CGF node never spawned a scenario's entities, and
**every in-process scenario test and every terrain/navmesh rail failed the same way** — which reads exactly like a behaviour break.
⭐ Found by building the same commit in a clean worktree (it passed) and diffing the two `bin`s (`BepuPhysics.dll` missing).

| ⭐ the checkable habit | |
|---|---|
| ⭐⭐⭐ **after merging another lane, RESTORE the test projects you will run once** — `dotnet restore <tests.csproj>` — **then** `--no-restore` as usual | ⛔ `--no-restore` is safe only while the dependency graph is the one last restored |
| ⭐⭐ **many unrelated reds failing the SAME way after a merge ⇒ suspect the build, not the code** | 📌 the tell here: 32/32 scenarios, each failing at the same wait after ~27 s |
| ⭐⭐ **the decisive probe: the same commit in a CLEAN worktree** *(`git worktree add`, a full build with restore)* | ⭐ passes there ⇒ your tree's build output is stale; ⛔ never bisect commits until this rules the tree out |


#### ⛔⛔ THE FOURTH STALE-BINARY TRAP — **a mutation restored with an OLD mtime is not rebuilt** *(measured `2026-12-01`, CE-4744 — twice in one batch)*

📌 A red-proof mutates a source, tests, then restores it — ⛔ a restore that brings back the file's OLD timestamp (`git checkout`, `cp -p`, a
stash pop) leaves the incremental build believing the mutant output is newer ⇒ ⚠ every later run tests the MUTANT, and its reds look like real
failures (an hour lost on two scenario rows; then 5 "failing" rails on the committed tree — all green after a touch + rebuild). ⭐ After a
mutation batch: `git diff --name-only <base> HEAD | xargs touch`, build the TEST project once, and only then trust a result or push.

### ⛔⛔⛔ T-1 — **EVERY FEATURE HAS ITS OWN RAILS. FIND AND RUN THEM FIRST** *(user, `2026-09-04`)*

> ⭐⭐⭐ **User, verbatim:** *"remember that every feature has own rails so first thing to do to verify if
> feature still works is to find and run those and add others only if necessary and to the feature's suite
> preferrably."*

⭐⭐ **This comes BEFORE T0, and it is the first move on ANY question of the form *"does X still work?"* —
touching X, debugging X, or reasoning about X.**

| ⭐ the sequence, fixed | |
|---|---|
| **①** ⭐⭐⭐ **FIND the feature's own suite** — ⭐ `scripts/find.sh <FeatureName>` and `search_graph`; the name is usually the giveaway *(`SplitAuthoritySpawnTests` for split-authority, `CgfComponentRegistryTests` for the CGF registry)*. ⛔ **Do not assume there is none** | 📌 the miss this rule fixes: I wrote a NEW rail class for the ownership handover while **`SplitAuthoritySpawnTests` — that exact feature's suite, carrying `IT-SA-1..3` — already existed** |
| **②** ⭐⭐ **RUN it. That is the verification.** ⛔ Not a new test, not the full solution | ⭐ it is also the fastest real answer available |
| **③** ⚠ **If it stays GREEN while the feature is BROKEN, THAT is the finding** — ⛔ do not route around it by writing a fresh test elsewhere. **Fix the blindness in place** | 📌 measured: SPLIT-AUTH-IT was blind because it never set `FdpConfig.EnforceExplicitEventRegistration`, the guard `Program.cs:52` sets in production ⇒ the throw was a silent no-op in tests |
| **④** ⭐⭐⭐ **ADD only if necessary, and ADD INTO THE FEATURE'S SUITE** — ⛔ never a parallel class | 📐 and prefer folding the assertion into an **existing test** that already builds the fixture: adding a 4th test to `SplitAuthoritySpawnTests` **deterministically reddened `IT-SA-3`** *(3 runs)* by adding a 4th DDS domain |

⛔⛔ **A new test class for a feature that has a suite is BLOAT and a review finding.** ⭐ The checkable
artefact: the report **names the feature's suite and its result** before it names any new rail.

### ⭐ The tiers

| tier | when | what |
|---|---|---|
| ⭐⭐ **T-1** *(seconds)* | ⭐⭐⭐ **before anything, on any "does it still work?"** | ⭐ **the FEATURE'S OWN suite** — see the section directly above. ⛔ Skipping it is how a duplicate rail class gets written |
| **T0** ~8 s | ⭐ **every edit** | `quick-check.sh` — the touched project, filtered to the touched concept |
| **T1** ~1 min | ⭐ **before a push** | the touched project's **whole** suite, `--no-build` |
| **T2** minutes | ⭐⭐ **the BATCH gate, once** — the implementation session's table | ⭐ the **fast** everything *(unit suites of touched projects, `--no-build`)* + the batch's **new rails** + the **targeted rails that reproduce any bug found**. ⛔ **Not per fix.** ⛔⛔ **The E2E/system suite is NOT here — see T3** |
| ⭐⭐ **T3** *(the E2E slow lane)* | ⛔⛔ **NEVER a foreground blocker** | ⭐ `run-system-tests.sh` *(boots the real editor headless per case)* runs **async** — backgrounded, or in CI/nightly — its result lands in the report or the next session. ⛔ **Never sit on it; never re-run it "to be sure"** |

#### ⛔⛔ DISPLAY-ONLY RAILS SKIP SILENTLY — **a change to rendering code runs them under `xvfb-run -a`** *(`2026-10-30`)*

📌 R-1046 moved the 3-D mesh build off the frame and its gates were green — ⛔ but `Map3DFrameRail` / `FilmFrameRail` **skip without a
display**, so three of them sat red (a mesh now arrives a frame later) until a full Xvfb run found them. ⭐ Touching `Map3D`, `Vis3D`, a
layer's `Draw`/`Draw3D`, the film or the canvas ⇒ run those classes with `xvfb-run -a dotnet test … --filter …FrameRail` and report the
counts; ⛔ a "passed" that is really "skipped" is not a gate row.

#### ⭐⭐ KNOWN-FLAKY TESTS RUN IN THEIR OWN LANE, NEVER IN THE USUAL RUN *(user, `2026-10-13`)*

> 🔒 **User, verbatim:** *"can we always run the known flaky test separately to avoid failing the usual test run and wasting time on retesting?"*

| ⭐ the rule | |
|---|---|
| ⭐⭐ **mark it `[FlakyFact("<tracker id>: why"), Trait("Category", "Flaky")]`** *(`FDP/TestShared/FlakyFactAttribute.cs`, linked into the test project)* | ⭐ skipped by default ⇒ the usual run stays green and nobody re-runs it to prove a red is noise |
| ⭐⭐ **the separate run:** `HROT_RUN_FLAKY=1 dotnet test <proj> --no-build --filter Category=Flaky` — background, its own gate row, ⛔ never blocking | ⭐ a red there is reported against its tracker id, not chased |
| ⛔⛔ **only a test already proven flaky** *(red in a suite run, green alone, at a base that predates your change)* **with an OPEN tracker row** | ⛔ never mark a red you just caused; ⛔ the mark is not the fix — the row stays open |
| ⚠ **the older `[Trait("Stability", Flaky\|Environment\|Broken)]` convention** *(`.dev/_DONE/test-health`)* still exists | ⭐ new marks use `FlakyFact`; fold an old one over when you touch it |

⭐⭐⭐ **RUNNING THE REAL THING IS ITS OWN TIER, AND IT FINDS WHAT NO SUITE DOES** — 📄 **[`docs/RUNBOOK_Cluster_Debugging_Over_Http.md`](../docs/RUNBOOK_Cluster_Debugging_Over_Http.md)**:
launching one node per process over plain HTTP *(the MCP server is often down and addresses one node)*,
`/diagnostics/architecture` for per-translator `sentSamples`/`receivedSamples`, per-perspective entity
reads, and the traps that eat an hour each *(`127.0.0.1` 404s every route — the listener binds the
`localhost` HOSTNAME · the cluster boots PAUSED · the module host SWALLOWS system exceptions, so a control
plane can throw every frame while the API answers `ok:true`)*.
📌 **`2026-09-04`: one `--mode all` run found a production defect the whole ~8 000-test suite missed** —
the ownership handover threw on every node, every frame, and **0/8 entities moved**. ⇒ ⭐⭐ **when the
question is *"does the product actually work?"*, RUN IT** — ⛔ a green gate table is not an answer to that
question.

⭐⭐ **DDS WIRE CAPTURE — `ddsmonitor` (sniff the bus to JSON).** When the HTTP counters say a sample *should*
have flowed but the receiver disagrees, or you need to see the actual wire traffic *(lifecycle/dispose samples,
sender identity, ordering)* — `ddsmonitor` is a CycloneDDS sniffer that dumps every sample to a JSON array.
⭐ Installed by `scripts/cloud-bootstrap.sh` *(pkg `cyclonedds.net.ddsmonitor`; on PATH via a `/usr/local/bin`
wrapper that sets `DOTNET_ROOT`)*. ⭐ **Headless record** *(VERIFIED `2026-09-16`: captured 2167 decoded samples
from a multi-process cluster)*: `ddsmonitor --DdsSettings:HeadlessMode=Record --DdsSettings:HeadlessFilePath=cap.json
--DdsSettings:DomainId=<cluster domain> --AppSettings:TopicSources:0=<build-output-dir>` *(runs until Ctrl+C)*.
🔴 **`--AppSettings:TopicSources` (the message-type DLLs, e.g. the ClusterRunner `bin/Debug/net8.0`) is MANDATORY** —
without it the generic sniffer can't decode any topic and the capture is an empty `[`. ⚠ run ONE instance to a fresh
file *(a stale `:5000` crashes the next run)*, and use the **multi-process** launch *(runbook §1.2)* — `--mode all`
has little cross-process wire traffic. 📄 **Recipe + full arg reference: [`docs/RUNBOOK_Cluster_Debugging_Over_Http.md`](../docs/RUNBOOK_Cluster_Debugging_Over_Http.md) §5a**
*(tool docs: github.com/pjanec/CycloneDds.NET `tools/DdsMonitor/README.md`)*. ⛔ **It complements, does not
replace, the HTTP diagnostics** — HTTP says *"did it leave?"*, `ddsmonitor` says *"what exactly crossed the wire."*

### ⚠⚠ The second half of the complaint is TRUE, and the tally is worth keeping

| what found the defect, batches 94–101 | |
|---|---|
| ⭐⭐ **a NEW rail written for that item** | `BP-366` · `BP-367` · `BP-368` · `BP-370` · `BP-371` + Batch 100's two author mistakes |
| ⛔⛔ **the ~8 000 existing regression tests** | ⚠ **not one I can name.** The single time an old rail fired it was a **false positive** |
| 🔴 **the USER, by opening the editor** | the scalar tree · the width · the `[x]` · the un-drawn form · the Watch `0` · the double-click · the `312`→`0` seeding |

⇒ ⭐⭐⭐ **The value is in the ~5 NEW rails per batch, not in re-running the old ones** — ⛔ so re-running
them per fix has near-zero expected value, and `T2` is where they belong.
⚠ **Stated fairly:** *"caught nothing"* is not *"worthless"* — a suite also deters the breakage it would
catch, and that cannot be measured. ⛔ **But it is not worth 80 s per edit.**

⭐⭐ **Where the real signal is: `R-124`'s frame rails and `DESIGN_Smoke_Suite.md`'s T2 panel-model
assertions** — 📌 those would have caught **4 of the 7** the user found.

### ⛔⛔⛔ `2026-08-24` — **BUILD ONCE · RUN ONCE · NEVER RE-RUN THE SLOW SUITE "TO BE SURE"** *(user: "cant continue like that")*

📌 **The case, MEASURED `2026-08-24` — and the first guess was wrong.** `HN-037`'s tail spent **~30 min**,
and it was **NOT the tests** *(they run `--no-build` in 3–8 s)*. 📐 **The sink was the BUILD:** the report's
Gate 1 is `dotnet build HROT.sln` — the **whole 149-project solution** — and deleting
`ScenarioFileService.LoadScenario` broke that file **plus ~8 test files across several projects**, so the
compile-cascade was chased with **repeated full-solution builds.** ⛔⛔ **Measured on this repo, warm,
`--no-restore`:**

| build | wall-clock |
|---|---|
| ⛔ **full solution** *(149 projects — the Gate-1 command)* | 🔴 **115 s** *(more cold / with restore)* |
| ⭐ **just the affected project** *(`Hrot.Editor`)* | ✅ **8 s** |

⇒ ⭐⭐⭐ **14×.** Six-to-eight cascade iterations at ~2 min each **is the 30 minutes** — plus the E2E suite
run twice *(building-from-source)* on top. ⚠ **Both are one disease: rebuilding/re-running far more than the
change touched.** *(The E2E double-run added nothing — its 9 reds were all one bug the targeted rails
`DeterminismRails` 5/0 + five inverse-edit red-proofs already pinned.)*

| ⭐ the rule — **FOUR parts, all checkable** | |
|---|---|
| **⓪** 🔴🔴🔴 **NEVER full-solution-build inside the fix loop — build the AFFECTED PROJECT** | 📐 **115 s → 8 s, measured.** ⛔ `dotnet build <the.sln>` to answer *"does it compile now?"* is the single most expensive habit here. ⭐ `dotnet build <proj> --no-restore` *(or `quick-check.sh <proj>`)* — the project you touched + the specific test projects that reference it, each ~8 s. ⛔⛔ **A batch §Gates row that says `dotnet build <the.sln>` invites exactly this** — the full-solution build belongs at most ONCE, at the end, or in CI |
| **①** ⭐⭐⭐ **BUILD ONCE per batch, then `--no-build` for EVERY run after** | 📐 restore = **79 s**, `--no-restore` = 16 s, `--no-build` run = seconds. ⛔ **A suite invoked without `--no-build` after the first build is a self-inflicted 79 s.** ⭐ `run-system-tests.sh --no-build` and `quick-check.sh` exist for exactly this — 📌 `HN-037` ran the system suite WITHOUT `--no-build`, so each run re-restored |
| **②** ⭐⭐⭐ **A fix is PROVEN through the rail that reddened for it — NOT by re-running the whole suite** | ⛔⛔ once the targeted/new rail that reproduces a failure is green *(ideally with an inverse-edit red-proof, `HN-037` §5)*, the fix is verified. ⚠ **Re-running the full E2E suite to "confirm" is theater** — 📌 the tally: batches 94–101, the full regression suite caught **nothing** a new rail did not |
| **③** ⭐⭐ **The E2E/system suite is `T3` — ASYNC, never a foreground blocker** | ⭐ background it or leave it to CI; its result lands in the report or the next session. ⛔ **A session must NEVER sit idle waiting on `run-system-tests.sh`.** ⚠ **For an overnight batch this is doubly true** — the slow lane runs unattended by definition |

⭐⭐ **The coordinator's half — DELETION SCOPING** *(the `HN-037` mislabel)*: ⛔⛔ **before calling any
deletion "simple / mechanical," MEASURE THE TEST SURFACE, not just production callers.** 📌 `HN-037` Part
B was verified deletion-safe on **production** *(zero callers bar the facade)* and dispatched as *"simple
deletion of unused code"* — but **8 test callers each asserted a claim that had to be RE-HOMED to a
different owning component** *(round-trips → `ScenarioSerializer.Deserialize`, headers →
`ValidateSubsystemType`, zones → `IZoneManagerService.LoadZones`)*. ⇒ ⭐ **`grep`/`search_graph` the
symbol in TEST assemblies too and classify: mechanical `s/old/new/` *(minutes)* vs re-home-each-claim
*(real work)*.** ⛔ **A re-home reroute is NOT a "1-minute deletion" — do not estimate it as one.**

## Lane protocol — **PEER LANES; NONE LEAVES WORK FOR A "DEDICATED" LANE; ONLY THE COORDINATOR (OR THE USER) DECIDES WHO DOES WHAT** *(user, `2026-12-31` — SUPERSEDES the area-owning part of the peer-lane protocol of `2026-10-02`)*

> 🔒 **User, verbatim:** *"We are changing the rules for assigning work to lanes. there are no more lanes exclusively dedicated to a concrete
> area, like that a behavior stuff is going to behaviors, or backend stuff is going to backend lane. We are doing too much in parallel, and almost
> everything touches the areas of behaviors or backend. We cannot afford waiting for them. So from now on, if a lane is on a task, it is doing it
> as fully as it can. Whatever it can do itself, it will do itself unless there is a risk of collision. The coordinator stays the one Who assigns
> tasks and checks the progress, and the report is going to the coordinator. The coordinator decides what will happen next and what lane will take
> it. So if something is needed, the coordinator needs to know about it. No direct communication with another lane, but the coordinator."*

> 🔒 **User, then:** *"The lanes are still peers in terms of what they can do. The change is that they do not automatically leave some tasks for other dedicated lanes. Only the coordinator decides who will do what, or the user of course."*

### ⭐⭐⭐ The rules

| ⭐ | |
|---|---|
| ⭐⭐⭐ **THE LANES ARE PEERS** | ⭐ every working lane can do any kind of work — behaviour, engine, UI, scenarios, designs, tests. ⛔ What changed is not WHAT a lane may do but WHO decides: ⛔ a lane never leaves part of its task for a "dedicated" lane on its own judgement, and ⛔ never decides that another lane should take something |
| ⭐⭐⭐ **NO LANE OWNS AN AREA** | ⛔ "behaviour work goes to behaviors, engine work to backend" is GONE. ⭐ A lane's branch name (`behaviors`, `backend`, `ui`, `tutorial`, `aero`, `drone`, `ship`, `terrain`, `unreal-ig` …) is only where it works — ⛔ never a claim on a part of the code |
| ⭐⭐⭐ **A LANE ON A TASK DOES IT AS FULLY AS IT CAN** | ⭐ whatever the task needs — behaviour code, engine code, UI, scenarios, designs, tests — the lane does ITSELF, across any file, ⛔ unless there is a **risk of collision** (another lane is in the same files right now, per the coordinator's plan). ⛔ Never "this part belongs to lane X, I'll leave it" — that waiting is exactly what this rule removes |
| ⭐⭐⭐ **ONLY THE COORDINATOR — OR THE USER — DECIDES WHO DOES WHAT** | ⭐ the `coordinator` session hands out every task as a HANDOFF ADDRESSED TO ONE LANE (`HANDOFF_Coordinator_To_<Lane>_*`, complete on its own — a lane's self-wake-up finds it; ⛔ never a shared plan the lanes must read), checks progress, merges the lanes, and decides what happens next and which lane takes it. ⛔ A lane does not pick up another lane's task or assign work to another lane; ⭐ the user may assign or move work directly at any time |
| ⭐⭐⭐ **EVERY REPORT, FINDING, NEED OR QUESTION GOES TO THE COORDINATOR** | ⭐ a `NOTE_<Lane>_To_Coordinator_*.md` (or the report) — a finished row, a defect found outside the task, something the task needs that the lane cannot do, a decision. ⭐ The coordinator relays, assigns or decides. ⛔⛔ **No direct communication between lanes** — no `NOTE_<LaneA>_To_<LaneB>_*`, no `HANDOFF_<LaneA>_To_<LaneB>_*`, no `STEER` from a lane |
| ⭐⭐ **A COLLISION RISK IS THE COORDINATOR'S CALL** | ⭐ the coordinator's plan names which lane is in which files right now; ⭐ a lane that finds it must touch files another lane is working in says so to the coordinator and goes on with the rest of its task meanwhile (R-106) |
| ⭐⭐ **the user may still address a lane directly** | ⭐ what the user tells a lane binds it; the lane writes it to the coordinator in its next note so the plan stays true |

⭐ **The lanes today** *(branch = where it works, not what it owns)*: `coordinator` (assigns, merges, decides — writes code only when asked) · the working
lanes `behaviors`, `backend`, `ui`, `tutorial`, `aero`, `drone`, `ship`, `terrain`, `unreal-ig` (the user's own Unreal session), `windebug` (on the Windows machine: debugs HROT from RECORDINGS of live runs, reports to the coordinator; its own worktree, port 8141, DDS domain 11 — never unreal-ig's) · the WINDOWS session (⛔ not a
branch, a place to RUN things). ⛔⛔ **THIS FILE NAMES NO *VOLATILE* BRANCH**; ⭐ **LANES RUN ON STABLE ROLE-NAMED BRANCHES** (`R-148`) — switch the session onto the bare name at start.

### ⭐⭐⭐ NO DUPLICATED WORK — **the TRACKER ROW is the one registration of who is on what** *(user, `2026-12-31`, R-4470)*

> 🔒 **User, verbatim:** *"Coordinator needs to avoid the lanes to do duplicated work … Otherwise the lanes would find the same trouble in parallel and
> they would try to fix it in parallel."* · *"you find out. By monitoring what the other lanes are doing when merging them"* · *"we are still recording
> the tasks to tracked items"* · *"maybe the board is not even needed because this can be found from the tasks themselves by checking their status line"*
> 📌 `2026-12-30`: five pieces were built twice (the knockdown, the carry timing, the street legs, the own stand, the ambulance jump) — two sources of
> assignment, assignments moved without the record changing, and two lanes meeting the same defect in the same scenario.

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **every task is a TRACKER ROW, and its STATUS LINE says who is on it** — `📋 OPEN (coordinator → <LANE>)` when assigned · ⭐ `🟡 BUILDING <date> (<lane>)` when a lane starts it · `✅ DONE` / `BUILT` / `FIXED` | ⛔ no second register (a board, a list in a handoff) — it would drift from the rows (ruling 9). ⭐ A handoff names the rows of its NEIGHBOURS (who else is on the same files / scenarios) by id |
| ⭐⭐⭐ **a lane STARTING a row sets it `🟡 BUILDING <date> (<lane>)` and PUSHES at once** (with its started marker) — before the first line of code | ⭐ that push is what other lanes see between the coordinator's merges |
| ⭐⭐⭐ **THE FOUND-IT RULE** — a lane that hits a defect OUTSIDE its rows runs `scripts/who-has.sh <keywords>` (it searches the row status lines on EVERY lane's pushed branch, in seconds) | ⭐ **a row exists and someone is on it** ⇒ ⛔ do NOT fix it; send the evidence to the coordinator · ⭐ **no one on it, and it blocks your own task** ⇒ create (from your id block) or take the row, mark it `🟡 BUILDING (<lane>)`, push, then fix it fully · ⭐ **no one on it, not blocking** ⇒ report it to the coordinator (who files and assigns the row), ⛔ do not fix |
| ⭐⭐ **the coordinator keeps the rows' owners TRUE at every merge** — from the lanes' own commits (started markers, the rows their commits name, their notes), so a move the user made directly is caught even when nobody said it | ⭐ a row whose owner changed gets its status line corrected in the merge commit |
| ⭐⭐ **the coordinator runs `scripts/who-has.sh <keywords>` BEFORE it files a row for a finding** *(📌 `2026-12-31`: CE-13386 was filed for terrain while tutorial's CE-18126 had already built the same fix — terrain caught it before code)* | ⭐ a finding someone is already on goes to THAT row (a note to its lane), ⛔ never a second row |
| ⭐⭐⭐ **EVERY LANE IS TOLD WHAT THE OTHERS ARE DOING — at every coordinator merge** *(user, `2026-12-31`: "keep telling each lanes what the other are doing to eliminate duplication")* — `python3 scripts/others-now.py` regenerates `NOTE_Coordinator_To_<Lane>_What_Others_Do.md` for every lane from the row status lines; the coordinator commits it with the merge | ⭐ a lane reads ITS note before starting a row and before fixing anything outside its rows (with `who-has.sh` for pushes since). ⭐ Generated, never hand-written ⇒ it cannot drift from the rows |

### ⭐⭐⭐ The rules that keep lanes from colliding

| ⭐ | |
|---|---|
| ⭐⭐⭐ **ONE ID BLOCK PER LANE — for TRACKER ids AND RULING ids** | 🔒 *User, `2026-10-02`: "assign item number base to each lane so no collisions are possible — renumbering is bad as number often gets written to sources as comments and might not be fixed on renumbering."* 🔒 *Extended `2026-10-12` to rulings.* ⭐ Each lane allocates tracker ids ONLY from its own block of `CE-` numbers AND ruling ids ONLY from its own block of `R-` numbers, **the same thousand for both**. The **block tables live in the documents that hold the ids** — `CE-` in the tracker header *(`Blueprint_Issues_Tracker.md`, "ID blocks")*, `R-` in `RULINGS.md` §0a. ⭐ Inside a block: plain incrementing numbers *(rule 3a-id)*. ⛔⛔ **Never renumber an id**. ⭐ Ids allocated before the blocks that collide are DISAMBIGUATED by a lane tag in the row, never renumbered. ⚠ An id block is a NUMBERING range only — ⛔ it says nothing about who owns the work |
| ⭐⭐ **TRACKER PARTITION** | each lane writes rows in its own tracker AREA ⇒ different regions of one file **merge cleanly**. ⚠ A convention for merges, not a fence |
| ⭐⭐ **NEW ROWS GO AT THE END OF YOUR OWN AREA — never inserted next to another row** *(user, `2026-10-05`)* | ⭐ **Id blocks prevent NUMBER collisions, not LINE collisions** — an append at the end of your own area touches no line another lane edits |
| ⭐⭐ **ANY LANE MAY WRITE OR EXTEND ANY DESIGN its task needs** | ⛔ The obligations do not relax: `R-129` read-first, UML, `related-designs` links **in both directions**, as-built fold-back |
| ⭐ **A CHANGE IN FILES ANOTHER LANE ALSO WORKED IN IS SAID** | ⭐ name it in the commit message and the report. ⚠ A user-declared **freeze** *(below)* still binds |

⛔ **HISTORY — superseded `2026-12-31`:** the PEER-LANE protocol (`2026-10-02`): each lane owned its own topics (behaviors = BTree / HSM / Blueprint,
backend = engine / orchestrator / harness, ui = the editor), any lane could coordinate any other, and lanes wrote NOTEs, HANDOFFs and STEERs to each other
directly. ⇒ work waited on the "owning" lane, and lanes duplicated each other's fixes without the coordinator knowing (📌 `2026-12-30`: the knockdown, the
carry timing, the street legs and the stand each built twice).

### ⭐⭐ Syncing — **merge `coordinator`; the coordinator merges the lanes**

⭐ **At the start of every run and before every push, merge `origin/coordinator`** — it carries every lane's merged work and the handoffs, steers and
notes addressed to each lane. ⭐ When the task depends on another lane's fresh push that the coordinator has not merged yet, merge that lane's branch too and **name it
in the started note** *(rule 1b)*: *"started X at `<sha>`, merged `coordinator@<sha>`"*. ⭐ Prefer **merge over rebase** for a pushed branch — commit ids are
cited in docs and a rebase breaks them.

⭐⭐ **Locate another lane's work BY ANCESTRY** when it matters what a commit descends from:
```bash
git fetch origin <lane>
git merge-base --is-ancestor <sha> origin/<lane>
```

### ⭐ The exchange rules — **when the COORDINATOR hands work to a lane**

| # | Rule | Owner |
|---|---|---|
| 1 | ⭐ **Never amend a handoff after dispatch.** New findings go in the *next* handoff | coordinator |
| 2 | **Stamp `Dispatched at <sha>` in every handoff header** | coordinator |
| 3a-id | ⛔⛔ **IDS ARE PLAIN INCREMENTING NUMBERS — NO LETTER SUFFIXES** *(user, `2026-09-12`)*, ⭐ allocated from your lane's block; grouping goes in the row's PROSE | every lane |
| 3 | ⭐ **The lane that CREATES a row numbers it, from ITS block.** A number in a handoff is a placeholder | every lane |
| 4 | ⭐ **Before your final commit, re-merge `coordinator`** and read any handoff / plan / design file that changed | receiving lane |
| 5 | **State the ids you allocated** in your report | every lane |
| 6 | ⭐ **The tracker rows of a dispatched batch belong to the receiving lane for its duration** | both |
| 7 | ⭐ **At the START of every run, merge `coordinator`** *(Syncing, above)* | every lane |
| 8a | ⭐ **Every report goes to the COORDINATOR** (`NOTE_<Lane>_To_Coordinator_*` or the report file) — ⛔ never to another lane | every lane |

⛔ **HISTORY — superseded `2026-10-02`:** the protocol was *coordinator ⇄ implementation*: one `coordinator` trunk
that wrote no code, every lane branching and re-syncing from it, one id PREFIX per lane, cross-lane edits a STOP,
and *"the coordinator allocates no ids"*. ⚠ The id-prefix rule had already drifted into one shared `CE-` space,
which is how `CE-459`/`460`/`507`/`508` came to mean two things each.
⛔ **Also superseded the same day:** rule 3b / `R-176` — *"the lane which is merging the other lane's branch is renumbering"*. It renumbered five rows before the blocks arrived; at the `ui` merge the behaviors rows got their own ids back with a lane tag (`CE-507/508/509 (behaviors)`), and the backend-only renumbers (`CE-520`, `CE-523`, `CE-524`) were kept rather than renumbered twice.

### ⭐⭐⭐ Rule 8 — **the reviewing / merging lane does NOT re-run the gates** *(user, `2026-08-17`; roles per the lane protocol)*

> ⭐⭐⭐ **User, verbatim:** *"you seem to run the same gates as the implementation session has already
> done before reporting to you, this is an enormous waste of time; pls rather ask the implementation
> session to report same detail you want to see from running your gates."*

⚠ **The `2026-08-16` rule already said PROPORTIONATE and the coordinator drifted back to re-running
nearly the whole set every batch** — ~15 minutes of duplicated work per batch, buying **trust that a
structured report already buys.** ⛔ **After `--ff-only` their tree IS my tree; re-execution adds
nothing.**

⇒ ⭐⭐ **THE REPORT SUBSTITUTES FOR THE RUN.** ⛔ **But only if it carries what a run would have told
me** — that is the contract below, and **a missing row is the one thing that sends me to the terminal.**

#### ⭐⭐ THE GATE REPORT CONTRACT — *(put this in every handoff §Gates)*

| # | the implementation session MUST report | ⭐ because a re-run is how the coordinator used to get it |
|---|---|---|
| **1** | **one row per gate: verbatim command · pass/fail/skip counts · the delta vs baseline** | the basic table — unchanged |
| **2** | ⭐⭐ **a `--no-build` COLUMN**, and which gates must build | ⛔ **out-of-solution projects report a STALE BIN** — `NodeEditor.Core`, `NodeEditor.UI`, `Fhsm.Tests`. ⚠ **This is how `Fhsm.Tests` produced a false regression and how it stayed ungated** |
| **3** | ⭐⭐⭐ **golden movement as a DIFF SHAPE, not a yes/no** | *"17 files, purely additive, zero removed lines, two constants per Instance"* — ⭐ **that is what the coordinator was computing by hand**, and it is the difference between a deliberate regeneration and a silent one |
| **4** | ⭐⭐ **every RED confirmed PRE-EXISTING against the base commit**, named | ⚠ **the coordinator built worktrees twice to establish this.** ⭐ **Do it once, at the source, and state the base sha** |
| **5** | ⭐ **the working tree is CLEAN after every suite run** | ⛔ otherwise a golden was regenerated by a test and nobody noticed |
| **6** | ⭐ **both quarantine counts**, and ⛔ **a new skip is a finding, not a fix** | |
| **7** | ⭐ **`tracker-counts.py --check`** and **every id allocated** | |
| **8** | ⛔⛔⛔ **A CROSS-CUTTING / SYSTEM-LEVEL change NAMES the INTEGRATION suite that exercises its invariant, and reports RUNNING it** — or states, with evidence, WHY it cannot gate | ⭐ **unit rails prove a class; only an integration suite proves the SYSTEM still holds together.** 📌 `2026-08-22`: the TIME lane changed cluster-time control and gated `Fdp.ModuleHost.Tests` + filtered rails but **never named `SimTimeSyncIntegrationTests` / `ClusterRunner.Integration.Tests`** — the suites that assert *nodes stay time-synced*. ⇒ the coordinator had to run them to answer *"did cluster time rot?"* |
| **9** | ⭐⭐ **THE SMOKE ROW** *(R-4443)*: `scripts/scenario-regression.sh --smoke` once before the hand-back — **pass / total, VOID count, wall time**; ⭐ a red canary ⇒ its `--group` result, and whether the red is OLDER than the change (the same row at the base sha) | ⭐ replaces every "I also ran these 40 other scenarios" — ⛔ a hand-made list of other features' scenarios is not a gate row |

⛔⛔ **Row 8, stated as a checkable habit:** if the change touches the clock, the kernel schedule, the
orchestrator, transport, or anything cross-node, the §Gates table has a row for the INTEGRATION suite
that would break if the invariant broke — run in ISOLATION if the full suite is flaky *(`--filter` the
sync tests)* — ⭐ **and if that suite CANNOT gate** *(a pre-existing crash, non-deterministic discovery)*,
⛔ **that is itself a reported FINDING with the base-sha proof**, not a silent omission. 📌 The
`ClusterRunner.Integration.Tests` DDS-allocator crash is exactly such a finding: it makes the suite
un-gateable and it is **pre-existing** — say so, do not let its noise stand in for *"verified."*

#### ⭐ What the coordinator still does — ⛔ **narrow, and NOT a gate re-run**

| | |
|---|---|
| ⭐⭐ **spot-verify a SURPRISING claim** | ⚠ **targeted, one command** — e.g. the `activeLeafIds[0]` hard-code, the four `FDP/Examples` call sites. ⭐ **These paid every time; a full suite re-run never did** |
| ⭐⭐ **verify a claim that contradicts a premise of MINE** | ⛔ **that is a design question, not a gate** |
| ⚠ **re-run ONE gate whose row is missing or malformed** | ⛔ **not the set** |
| ⭐ **read the DIFF** | ⛔ **this was always the real review, and it is what the freed time goes to** |

⛔⛔ **`Fdp.Toolkits.Tests` needs no coordinator run at all** — `DEBT-AIB-030`: **seven distinct tests,
the identity ROTATES between runs.** ⭐ **Neither a red nor a green is evidence**; the implementation
session confirms by `--filter`/namespace and says so.

### ⭐ Rule 1a — **an UNSTARTED handoff may be re-dispatched** *(user, `2026-08-16`)*

⭐ **Rule 1 exists because an amendment is invisible to a run ALREADY IN PROGRESS.** ⇒ **if the
implementation branch does not yet contain the dispatch sha, that mechanism cannot bite.**

⛔ **Then: amend and RE-STAMP** *(never silently edit — rule 2)*, and **check ancestry first**:

```bash
git merge-base --is-ancestor <dispatch-sha> origin/<impl-branch>   # NO ⇒ safe to re-dispatch
```

⚠ **If they had already started, the earlier stamp binds** — say so and re-issue as a new batch.

### ⛔⛔ Rule 1b — **rule 1a's ancestry check has a BLIND WINDOW** *(found by the implementation session, `2026-08-17`)*

📌 **What happened.** The coordinator amended a dispatched handoff **twice** under rule 1a, each time
checking `git merge-base --is-ancestor <dispatch-sha> origin/<impl-branch>` and concluding *"no run was
ever in progress."* ⛔ **Correct about the remote, wrong about reality:** the implementation session had
ff-merged the dispatch and **built three items locally**, with **nothing pushed yet**, so the remote
still pointed at the previous batch.

⇒ ⭐⭐ **The guard is blind from the moment the implementation session merges the dispatch to the moment
it first pushes.** ⚠ **No damage that time** *(the same commit's design doc un-pulled the item, and they
had reached the other amendment independently)* — ⛔ **that was luck, not the control working.**

| ⭐ **the fix — BOTH, they are cheap** | owner |
|---|---|
| ⭐⭐ **push an empty `chore: started batch N at <sha>` commit IMMEDIATELY after the rule-7 merge**, before writing any code | **implementation** |
| ⭐ **ASK before re-dispatching** rather than inferring from the remote — ⛔ **the ancestry check is now CORROBORATION, not proof** | **coordinator** |

⚠ **If the started-marker is absent and the user is not there to ask, assume a run IS in progress** —
⭐ **the cost of a needless new batch is one batch; the cost of amending under a live run is a
collision.**

### ⭐⭐ Rule 1c — **WITHDRAWING an item from a RUNNING batch** *(first used `2026-08-20`)*

⭐ **Rule 1 forbids amending a dispatched handoff; rule 1a allows it only while UNSTARTED.** ⛔ **Neither
covers the case that actually arose:** a batch is **running** and the user rules that one item is
**wrong to build at all** *(here: Properties as a StructEdit document — `R-109`)*.

| ⭐ the legal form — **all four, or it is a silent amendment** | |
|---|---|
| **①** | ⭐⭐ **write a SEPARATE `STEER_*.md`** carrying the user's words, the reasoning and what to build instead — ⛔ **never edit the item's text in place** |
| **②** | ⭐ **mark the handoff section `WITHDRAWN AND REPLACED`** with a link, and say it in the file's `known-conflict` — ⛔ do not delete it, the run may already have read it |
| **③** | ⭐⭐⭐ **the USER relays the steer to the running session** — ⛔ **the coordinator does not reach into a live run** |
| **④** | ⭐⭐ **state explicitly which items are UNCHANGED** — 📌 `R-106`: the withdrawal must not stop the batch |

⚠ **A withdrawal is not a correction of the implementation session** — ⭐ say so, in the note. ⛔ Work
already built against the withdrawn item is **reverted by them, not argued about.**

### ⭐ Rule 3a — **architect-question numbers are ids too** *(added `2026-08-14`)*

> **Any session creating `Architect_Question_N_*.md` must first `git fetch` every active branch and
> take the next free `N` ACROSS ALL OF THEM — not the next free `N` on its own branch.**

⚠ **Why this needed saying:** rule 3 names *coordinator* and *implementation*, ⛔ **but the collision
that happened was between two DESIGN sessions** — the blueprint coordinator and the cross-host
variable-model session both created an `Architect_Question_28` on `2026-08-14`, independently.
📌 **Resolved by the coordinator renumbering to `#31`** (theirs was three consecutive with cross-links
from five documents — the cheaper side to keep, not a principled claim).
⭐ **Wording agreed by both sessions.** ⇒ **the same rule applies to any other cross-session numbered
artefact, not just `BP-` rows.**

### ⭐⭐ IMPLEMENTATION FREEZES — **the mechanism, and who may declare one**

⭐ Occasionally the user gives **ONE session exclusive rights** over an area while a unification lands —
because 🔒 *"no keeping two implementations for the same concept"* ⛔ **and two sessions building one
shared surface produce exactly two implementations**: the constraint would be broken by the *process*
before any code disagreed.

| ⭐ the rules | |
|---|---|
| ⭐⭐⭐ **ONLY THE USER declares or lifts a freeze** | ⛔ never a coordinator on its own initiative, and ⛔ **never re-apply a lifted one** |
| ⭐⭐ **a freeze bans CODE, not thought** | ⭐ design, architect questions, review and documents stay open to every session |
| ⭐⭐ **a freeze is SCOPED** | ⛔ it covers the named area only — ⚠ *"is my work inside it?"* is a **STOP-and-ask**, never a judgement call |
| ⚠ **it is not the normal state** | ⭐ ordinary coordination *(this protocol, rule 7 re-sync, non-colliding files)* is what usually keeps lanes apart |

⛔⛔ **No freeze is in force by virtue of this file.** 📌 A live freeze is announced by the user and lives
in the **programme's** documents — ⛔ if you read about one in an older design doc, check its lifting
banner before gating any work on it.

### Checking "did they see X?" — do it correctly, and name the run

Never say *"they never saw it"* — that reads as a property of the session when it is a property of one
commit. Test against **what they branched from**, not their head:

```bash
git log -1 --format='%p' <their-first-commit-of-that-run>   # the commit they built on
git merge-base --is-ancestor <my-commit> <that-parent>
```

Report *"not in the commit they built from (run starting `<sha>`)"*. The same document is routinely
absent for one run and present for the next — both statements true, about different runs.

## ⛔⛔ SWEEP THE DESIGN CORPUS **BEFORE TRIAGING FINDINGS INTO BATCHES** *(user ruling, `2026-08-17`)*

> ⭐⭐⭐ **User, verbatim:** *"so that means you are issuing corrective batches without having read the
> design intent behind the failures reported — this is not good."*

📌 **The case.** Eight findings came back from the first visual check. The coordinator measured **code**
for every one of them — root causes, line numbers, call paths — and **never read the design roadmap.**
⛔ **`Architect_Question_32_…_ANSWERS.md` §4 is a SEQUENCING TABLE that already specified at least four
of the eight**, and §2.2 had already counted the duplicate surfaces.

| what was issued | ⛔ what the design already said |
|---|---|
| *"rename the three `Variables` windows to unique names"* | ⭐⭐ **`U-16` / ruling 9: RETIRE them** — *"no keeping two implementations for the same concept… `U-16` is **not optional cleanup; it is the acceptance criterion**."* ⚠ **And bigger than assumed: THREE variable surfaces + `InspectorWindow` in two assemblies** |
| *"every section's `[+]` opens the same dialog"* | ⛔⛔ **`Q32` ruling 8 already merged `Variable` ≡ `WorkingState`** ⇒ **the batch was hardening a section the design collapses** |
| *"MEASURE the Details panel, I did not"* | ⭐ **ruling 2's selection routing**, sequenced as `U-6` |
| *"Batch 83: the Watch has no entry points"* | ⭐ **already specified**: *"make `HandlePinValueChanged` real · EDITING through the same dialog · show NOTHING before the run"* |

⇒ ⭐⭐⭐ **A measured root cause tells you WHY IT BROKE. It cannot tell you WHETHER THE THING SHOULD
EXIST.** ⛔ **Fixing a surface the design retires is worse than not fixing it** — it spends a batch and
cements the duplicate.

### ⭐ The rule

1. ⭐⭐ **Before triaging ANY finding into a batch, sweep for its design intent** — ⛔ **not after, not
   "if it looks non-obvious."** ⚠ **The failures above all looked obvious.**
2. ⭐⭐⭐ **Read the SEQUENCING TABLES first.** 📌 `Q32` §4 is the model: a batch-by-batch roadmap with
   *why here*. ⛔ **A finding that already has a planned batch is NOT a new finding.**
3. ⭐ **Order of lookup is the `2026-08-15` table** *(`*-DESIGN.md` → `reports/*-REPORT.md` → `TASK-DETAIL.md`)*,
   ⭐ **plus `docs/blueprints/Architect_Question_*_ANSWERS.md`** — ⚠ **the ANSWERS files carry the
   rulings; the question files carry only the options.**
4. ⛔ **State the design basis IN the handoff, per item.** ⭐ *"design says X, this batch does Y"* — if
   that sentence cannot be written, **the sweep was not done.**

## ⛔⛔⛔ THE LEDGER MAY NOT ASSERT WHAT THE CODE IS *(user ruling, `2026-08-18`)*

> ⭐⭐⭐ **User:** *"i don't know where i can believe your conclusions. how comes it could have happened
> again… is the ledger a good idea? I would rather spend more tokens of well-investigated design/batch
> than keep issuing some wrong ones."*

📌 **The mechanism, stated exactly.** `rulings-check.py` verifies that **a quote still exists in a
document.** ⛔⛔ **It cannot detect that a claim about CODE became false — the document did not change,
the CODE did.** ⚠⚠ **Twice on `2026-08-18` a row was GREEN AND FALSE** — `R-04` *("the tagged type is
the VIEW")* and `R-25` *("`B′` is blocked")* — ⭐ **and both sent me to build things that already
existed.** ⇒ ⛔ **The gate manufactured confidence and I spent it.**

| kind of row | ⭐ verdict |
|---|---|
| ⭐ **DECISION** *(settled by a person: "no two implementations", "no visual checks until X")* | ✅ **canon. Does not decay** |
| ⛔ **STATE CLAIM** *("X is not built", "X is blocked", "there are two Y")* | ⛔⛔ **NOT canon — it rots silently.** ⭐ **It belongs in `RULINGS.md` §M as a QUESTION plus the command that answers it** |

⇒ ⭐⭐⭐ **§M — MEASURE, DON'T MEMORISE. ⛔ Never quote an answer from §M; RUN THE COMMAND.**
⭐ A measurement older than **14 days is a rumour** — `rulings-check.py` warns.

## ⛔⛔⛔ THE INVESTIGATION PHASE — **before any batch or design, not "if it looks non-obvious"**

⭐⭐ **Two parts, BOTH recorded in the artefact with the queries actually run:**

| ⭐ | |
|---|---|
| **①** | ⭐⭐ **Enumerate the code surface with codebase-memory** *(`search_graph`)* — ⛔ **`grep` can only CONFIRM a guess; it cannot enumerate** |
| **②** | ⭐⭐ **Read the NON-SUPERSEDED design markdowns** for the area — ⛔ check each `STATUS` header before quoting it |

### ⛔⛔⛔ THE INTENT IS IN THE DESIGN DOC, NOT THE CODE — **read it BEFORE you touch or design a change** *(user, `2026-08-21`)*

> ⭐⭐⭐ **User, verbatim:** *"you failed to read existing designs before touching or designing changes to
> related existing features … you need to make sure you know the intents BEFORE changing stuff. intents
> are not in code. they are in design docs. code is usually behind."*

⛔⛔ **This is the MOST GENERIC rule and it governs every batch and every design.** 📌 **The case:** I
designed a `LiveWriteFrame` re-sample clock for the watch row after reading only the sampler code and a
few ledger rows — the intent *(optimistic yellow display, already BUILT-but-unwired)* was in
`DESIGN_Variable_Details_And_Editing.md` §4a/§6, which nothing I read pointed to. I ran the docs sweep
only AFTER being corrected.

| ⭐ the checkable habit — **for ANY change to an existing feature** | |
|---|---|
| **①** | ⭐⭐⭐ **`grep -rln docs .dev` for the feature and READ the owning `*-DESIGN`/`*_Detailed_Design`/`DESIGN_*` `*.md` END-TO-END — BEFORE you read the code's current mechanism.** ⚠ **Intent lives across ALL of `docs/` AND `.dev/`** — ⭐ **`docs/`** *(the CURRENT intent — `blueprints/`, `UX/`, `projects/`)* · ⭐⭐ **`.dev/<programme>/*-DESIGN.md`** *(IMPLEMENTED intent — the WHY behind built features, often more than the code; ⚠ check for a newer `docs/` supersession)*. ⛔ The code hands you an *"obvious"* fix that reasons from **how it IS**; a design doc — even an old `.dev` one — says **how it was MEANT to be** |
| **②** | ⭐⭐ **Cite the owning DOC + SECTION in `design-basis`** — ⛔ **NOT only a `RULINGS.md` row.** 📌 The ledger is the INDEX; the design doc is the intent. A ledger citation is not proof you read the design |
| **③** | ⚠ **"the code does X" is never "X is what was intended."** Code is usually behind the design — a mismatch means the code is unfinished, not that the design is wrong |

⭐ *(Indexed as `R-129`; the substance lives HERE because it is generic, not buried in the ledger.)*

### ⭐⭐⭐ And the one rule that would have caught almost every failure of `2026-08-18`

> ⛔⛔⛔ **NEVER claim *"X is not built"* without running the enumeration that would find X.**

📌 **Every wrong turn that day except the two semantic ones was a FALSE NEGATIVE of exactly that
shape** — *"`D1` is not done"*, *"`B′` is blocked"*, *"the emitters still emit separately"*, *"there is
no way to pin"*, *"there are two watch windows"* *(four)*. ⭐ **Cheap, and checkable in the artefact.**

### ⚠ What NONE of this fixes — **stated so nobody over-trusts it**

⛔ **Semantic inference.** Reading `BlueprintSharedState` and taking *"shared"* to mean **cross-entity**;
reading *"already remaps"* and taking it to mean **preserves**. ⭐⭐ **No enumeration catches these.**
⇒ ⭐ **When a claim depends on what a symbol MEANS, read its BODY** — ⛔ **not its name, not its
comment, not its doc header.**

## ⛔⛔⛔ INVENTORY BEFORE DESIGN — **grep cannot enumerate** *(user, `2026-08-18`)*

> ⭐⭐⭐ **User:** *"again you were designing something you did not investigated deep enough. how to
> prevent this? are you using codebase memory before every design?"* ⛔ **Honest answer at the time:
> NO — not once that session, while the graph sat indexed at 171k nodes.**

📌 **The failure is precise, and it is NOT laziness about reading code — I read plenty.**
⭐⭐ **`grep` answers *"does X exist?"* — it can only CONFIRM something I already suspected.**
⛔⛔ **A design decides WHERE something lives, which requires the FULL SET of things it could live
beside. Only the graph enumerates.**

| 📌 three times, same shape | |
|---|---|
| **`R-11`** | ruling 9's target was **three** variable surfaces, not one |
| **`R-72`** | **two** watch windows… |
| ⭐ **then FOUR** | one `search_graph` call found `EntityWatchPanel` and `FdpEntityWatchWindow` too |

### ⭐ The rule — **and it produces a checkable artefact, like every other rule that stuck**

1. ⭐⭐⭐ **Before ANY design document or architect question, run `search_graph` and ENUMERATE.**
   ⛔ **Not after. Not "if it looks non-obvious."** ⚠ **All three misses above looked obvious.**
2. ⭐⭐ **Put the result in an `INVENTORY` section: the query you ran, its `total`, and the list.**
   ⭐ **A count of 1 is a fine answer** — ⛔ **an ABSENT section means the enumeration did not happen.**
3. ⭐ **Gated:** `python3 scripts/design-digest.py --check` **fails** when a recently-changed
   `Architect_Question_*.md` has no `INVENTORY` block. ⭐ Report it with the other gates.
4. ⚠ **The graph may be unindexed in a fresh cloud session** — ⭐ `list_projects`, then
   `index_repository` if empty *(tens of seconds)*. ⛔ **Not a reason to skip the step.**

## ⭐⭐⭐ ARCHITECT QUESTIONS — **I analyse and SUGGEST, the user APPROVES** *(user, `2026-08-17`)*

> ⭐⭐ **User, verbatim:** *"remember no architect will answer the architect question, you and me need to
> resolve those, so you analyze and suggest, i approve."*

⛔⛔ **Do NOT leave an architect question in an OPEN, option-shaped state waiting for someone.**
⚠ **`Q39` was written as "`Q39-A`–`E`, open, not scheduled" — that is the old relay habit**, and the
relay does not exist.

⇒ ⭐ **Every architect question carries a RECOMMENDED ANSWER PER SUB-QUESTION**, with the reasoning and
the blast radius, ⭐⭐ **written so the user can reply "approved" or name the one they want changed.**
⛔ **Options without a recommendation are work handed back to the user.**

## ⛔⛔⛔ RULE ZERO-A — **AFTER `RULINGS.md`, READ YOUR LANE'S RESUME DOC** *(added `2026-08-27`)*

> ⭐⭐⭐ **`CLAUDE.md` is auto-loaded and is the ONLY reliable channel** *(RULE ZERO's own words)*. ⛔⛔ Until
> `2026-08-27` **nothing auto-loaded named any lane's resume doc** — 📐 measured: `grep -c RESUME_UI_Lane`
> over `CLAUDE.md` and `RULINGS.md` returned **0 and 0**. ⇒ 🔴 a post-compaction session read the canon and
> then had to **guess** where the live work was. ⭐ That is the hole this rule closes.

⭐⭐ **Resume docs live in `docs/blueprints/` and are named `RESUME_*.md` / `*_RESUMPTION.md`.** ⛔ This
file names none of them, because which one is yours is a PROGRAMME fact that changes — ⭐ **find it:**

```bash
ls -t docs/blueprints/RESUME_*.md docs/blueprints/*RESUMPTION*.md | head
```

| ⭐ how to pick yours | |
|---|---|
| ⭐⭐⭐ **by PROGRAMME, not by lane name** | ⚠ **several may be live at once, owning different programmes** — ⭐ the one you want names the work you were handed. ⛔ If two look plausible, **ask** rather than guess |
| ⭐⭐ **read its `current-answer`, not the file** | ⭐ the STATUS block names the **ONE section to start from**; ⛔ do not read top-to-bottom — most of a mature resume doc is dated HISTORY |
| ⚠ **it is a STATE doc, not canon** | ⛔ **verify every "in flight" / "merged" / "HEAD" line against git before acting** — *"the ledger may not assert what the code is"* applies here hardest |
| ⚠ **one may not exist** | ⛔ do not assume it does; ask, or find the programme's newest `docs/blueprints/` design |

⭐⭐ **The habit, in order:** ① `RULINGS.md` *(canon)* → ② **your programme's resume doc's `current-answer`
section** *(what is IN FLIGHT)* → ③ the design docs it cites. ⛔ **Skipping ② is how a session re-derives a
plan that is already written down**, which is the disease RULE ZERO exists to treat.

## ⛔⛔⛔ RULE ZERO — **READ `docs/blueprints/RULINGS.md` BEFORE ANYTHING ELSE** *(user, `2026-08-17`)*

> ⭐⭐⭐ **User, verbatim:** *"We start over and over after compaction, **you forget all the design
> decisions and then steer the development on wrong base and act as if you never seen any of that.**
> We can not work like that, you need to put to your rules something that fixes this."*

⭐⭐ **The diagnosis, stated once:** ⛔ **CODE ANSWERS *"HOW IT IS." IT CAN NEVER ANSWER "HOW IT WAS
MEANT TO BE."*** ⇒ **every wrong turn this programme has taken came from reasoning off code when the
question was a design question.** ⚠ **Four in one day** *(`2026-08-17`)*: the quick-add ruled
not-a-defect · corrective batches triaged with no design sweep · `Q39` framed as UI when it is
infrastructure · *"the cross-host name is a coincidence"* when `Role` is genuinely shared.

⚠⚠ **The earlier rules did NOT prevent any of them, and the reason matters:** ⛔ **they asked me to
DECIDE to search.** ⭐ **A rule that depends on remembering to be diligent decays across compaction —
that is exactly the failure being fixed.**

### ⭐⭐⭐ The rule — **three obligations, all cheap, all checkable**

| # | obligation | ⭐ why it survives compaction |
|---|---|---|
| **0** | ⭐⭐⭐ **FIRST ACTION of every session, and immediately after every compaction: READ [`docs/blueprints/RULINGS.md`](../docs/blueprints/RULINGS.md) IN FULL.** ⛔ **Before answering anything, before any tool call about the work** | ⭐ **`CLAUDE.md` is auto-loaded; it is the ONLY reliable channel.** ⭐⭐ **The ledger is deliberately SHORT so this is always affordable** |
| **1** | ⭐⭐ **NO design answer, handoff item or architect-question row without a CITED design basis** — ⛔ **or the explicit sentence *"searched `<where>`, no design record found."*** ⚠ **An uncited design claim is a defect, however well measured the code was** | ⭐ **it produces a VISIBLE artefact the user can check** — if the citation is missing, the sweep was not done |
| **2** | ⭐⭐ **Every ruling discovered in the corpus gets a ROW IN THE LEDGER IMMEDIATELY**, with a machine-checkable probe | ⛔ **otherwise the next session pays the same cost again** — ⭐ **that is the whole disease** |

### ⭐ The ledger cannot rot — **it is gated**

```bash
python3 scripts/rulings-check.py      # every quote must still exist verbatim in its cited source
```

⭐⭐ **Run it whenever the ledger or a cited document changes**, and ⭐ **report it in the gate table
alongside `tracker-counts.py --check`.** ⚠ **A failing probe means the design record MOVED — ⛔ find the
new home, NEVER delete the ruling.**

### ⛔ What this does NOT license

⛔ **It is an INDEX, not a replacement for the corpus.** ⭐ **A question with no row is a question that
needs a SEARCH** *(`RULINGS.md` §4 gives the order)* — ⛔ **not a question you may answer from code.**

## ⭐⭐⭐ RULE ZERO, PART 2 — **RE-LEARN WHAT MOVED** *(user, `2026-08-17`)*

> ⭐⭐ **User:** *"how to make it a permanent habit that after every compaction you re-learn the most
> recent (few days) design intents?"*

⛔ **`RULINGS.md` indexes what is SETTLED. It cannot tell you what MOVED LAST WEEK** — and after a
compaction the recent documents are ⭐⭐ **exactly what a session has lost and cannot know it has lost.**

### ⭐ The habit — **two commands, always, before anything else**

```bash
python3 scripts/design-digest.py            # what changed in the last 7 days, with its ruling lines
python3 scripts/rulings-check.py            # the canon still matches its sources
```

⭐⭐⭐ **Run BOTH at session start and immediately after every compaction**, alongside reading
[`RULINGS.md`](../docs/blueprints/RULINGS.md). ⛔ **The digest is a SCRIPT, not a document, on purpose:**
⚠ **a hand-maintained "recent changes" file rots the moment someone forgets it — which is the disease.**
⭐ Generated from git, **it cannot lie about what changed.**

⭐⭐ **`rulings-check.py` now also WARNS when a cited source changed after the ledger did** — ⛔ **the
quote can still match while the ruling around it has moved.** ⚠ **That is exactly how `R-03`/`R-05` came
to cite a table its own document marks SUPERSEDED.**

## ⭐⭐ DESIGN DOCUMENT FORMAT — **so a document can be followed after compaction**

> ⭐⭐ **User:** *"how to formalize the creation of design docs so they are easy to follow after
> compaction?"*

📌 **The failure this fixes, three times in one day:** ⛔⛔ **I read a document and not its supersession
banner.** ⚠ **`Variable_Model_Unification.md` keeps a SUPERSEDED stage table BELOW the live one, and I
quoted the dead half** — twice, and wrote it into the canon.

### ⭐ Every design document under `docs/` starts with a STATUS block

```
<!--STATUS
state: LIVE | SUPERSEDED | WITHDRAWN | HISTORICAL
updated: YYYY-MM-DD
current-answer: <which section holds the CURRENT answer>
stale-below: <what in this file is history and must NOT be quoted>
superseded-by: <path>            (when state is not LIVE)
known-rot: <statements in here that a newer document has overturned>
known-conflict: <another document that disagrees, and that this has not reconciled>
related-designs:                 (⭐⭐⭐ REQUIRED — see the rule below)
  - <path> — <what IT owns that THIS one does not>
-->
```

#### ⛔⛔⛔ `related-designs` IS MANDATORY — **a design that does not name its NEIGHBOURS will be missed** *(user, `2026-09-12`)*

> 🔒 **User:** *"interlink the various related owning designs — to avoid situation that you miss some next
> time."*

📌 **The measured miss that produced this rule.** A session reasoned about replay lifecycle for **two days**
— reading `docs/designs/replay-and-modules/DESIGN.md` end to end, sweeping `docs/` and `.dev/` by topic —
and never found **`docs/designs/mgmt-1/DESIGN.md` §8.10 "Distributed Entity Lifecycle During Replay"**,
which rules the question directly. ⛔ **`R-129` was obeyed and still failed**, because the owning document
lives under a programme name (*"drill management"*) that no topical search for *"replay lifecycle"* reaches.
⚠ **An architect relay found it — and mis-cited its path**, so even that only worked because the quote was
verified against the tree.

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **every design's STATUS block lists the OTHER designs that own a piece of the same problem**, each with **one clause saying what IT owns that this one does not** | ⛔ a bare path is not enough — the clause is what tells a reader whether to open it |
| ⭐⭐ **the link is RECIPROCAL** | ⛔ a one-way link is how the second document stays invisible. ⭐ When you add A→B, **add B→A in the same commit** |
| ⭐⭐⭐ **when you DISCOVER a missed owning design, adding the reciprocal links is part of the fix** | ⛔ not optional follow-up. 🔒 Finding it once and not linking it guarantees the next session repeats the search |
| ⭐ **name a near-duplicate as a `known-conflict`** | 📌 `docs/designs/cgf-1/mgmt-DESIGN.md` is a 3216-line near-copy of `mgmt-1`'s 3226 — ⚠ two producers for one slot *(`R-132`)*, and a reader can quote the stale half without knowing |
| ⚠ **it is a POINTER, not a summary** | ⛔ do not restate the neighbour's content — that is how two documents rot apart |

| ⭐ rule | why |
|---|---|
| ⭐⭐⭐ **`current-answer` names the live section** | ⛔ **a reader must never have to infer which of two tables is current** |
| ⭐⭐ **`stale-below` names the history** | ⭐ the cheapest possible fix for the failure above |
| ⭐⭐ **`known-rot` / `known-conflict` are FEATURES, not shame** | ⛔ **a document that admits it is partly overtaken is safer than one that reads uniformly authoritative.** ⚠ **`DESIGN_Parameter_Model.md` is marked authoritative AND describes a retired `BP1031`** |
| ⭐ **superseded content moves to the BOTTOM** under a `## ⛔ HISTORY` heading, or is deleted | ⛔ **never left inline above live content** |
| ⭐ **`python3 scripts/design-digest.py --check`** audits it | ⛔ a convention nothing checks is a convention that decays |

⚠ **Retro-fit lazily, not in a sweep** — ⭐ **add a STATUS block to any design document you TOUCH**, and
to any the ledger cites. ⛔ **Do not spend a batch on the back catalogue.**

## ⛔⛔ SCOPE IS FROZEN AT THE DISPATCH SHA *(user, `2026-08-17` — cost: 20 minutes)*

> ⭐⭐ **User:** *"i stopped it because it found your new ruling and tried to adapt to it and it took
> another 20 minutes."*

📌 **What happened.** Rule 1 forbids amending a **dispatched handoff**. ⛔ **Nothing protected the
CORPUS AROUND IT.** The coordinator rewrote `RULINGS.md`, `Q39` and the plan **while Batch 81 ran**, and
⭐ **rule 4 tells the implementation session to pull and read changed design files** — so it did, found a
ruling contradicting its own handoff, and spent 20 minutes adapting.

⇒ ⭐⭐⭐ **Rule 4 worked exactly as written. The rule was incomplete.**

| ⭐ the fix | owner |
|---|---|
| ⭐⭐⭐ **Every handoff states: *"Your scope is FROZEN at `<dispatch-sha>`. Documents that change after it are FYI ONLY."*** | coordinator |
| ⭐⭐ **A later document that INVALIDATES an item ⇒ STOP and REPORT IT. ⛔ Do NOT adapt, do NOT revert** | implementation |
| ⭐ **While a batch is in flight, prefer the NEXT handoff over rewriting canon** — ⚠ if canon must move, say **"does not affect batch N"** in the commit | coordinator |

⭐⭐ **Batch 81 got the SPIRIT right without the rule:** it measured `Q39`'s premises, found them false,
**did not comply and did not silently keep** — it reported and offered the revert. ⭐ **That is the
behaviour; this rule just makes it cheap instead of costing 20 minutes.**

## ⭐⭐⭐ THE MIRROR ERROR — **design-reasoning without measurement** *(`2026-08-17`)*

⛔ **I spent a day building rules against *"reasoning from code without the design."*** ⚠⚠ **Then I
ordered Batch 81 §3b pulled on two premises I never measured** — *"a dialog per section"* **(false: one
modal class)** and *"hardens the split"* **(false: it removed a parallel create path)**.

⇒ ⭐⭐ **A design ruling tells you what SHOULD exist. ⛔ It cannot tell you what a diff ACTUALLY DID.**
⭐⭐⭐ **Before ordering a built thing reverted, MEASURE WHAT IT BUILT.** ⚠ Both directions need
checking — *the design for intent, the code for fact.*

## ⭐⭐⭐ THE DESIGN BRIEF — **how the user VERIFIES the re-learn happened** *(user, `2026-08-17`)*

> ⭐⭐ **User:** *"how do i find out that after compaction you re-learned the design intents? can you
> report it automatically… which forces you to read those first?"*

⛔⛔ **The hook injecting the canon proves it ARRIVED. It does not prove it was ENGAGED WITH.**
⚠ **On `2026-08-17` I had READ documents and still missed their supersession banners four times** —
⭐ **reading is necessary and not sufficient; the step that fails is JOINING the canon to the work.**

⭐⭐ **THE BRIEF IS PER LANE** *(user, `2026-10-02`: "keep design brief, but per lane")* — ⭐ **every lane writes it**,
scoped to ITS OWN work: `in flight` and `moved lately` come from **this lane's** resume doc and branch, never another
lane's. ⛔ SUPERSEDED: `2026-08-18` made it a coordinator-only obligation and had the hook tell every other lane to
skip it — written when one lane did all the design; now every lane designs.

⇒ ⭐⭐⭐ **The FIRST reply of every session, and the first after every compaction, OPENS with this block — ⭐ and
then ANSWERS THE USER'S QUESTION IN THE SAME REPLY.**

⚠⚠ **`/compact` ends with NO assistant turn**, so a genuinely automatic post-compaction brief is **not
achievable** — it can only land on the next thing the user types. ⛔⛔ **Therefore it must NEVER displace
what they typed.** 📌 **User, `2026-08-18`:** *"it needs to be the automatic reply after compaction, not
ignoring what the user wrote in his first prompt after compaction."*
⚠ **An earlier version said *"and nothing else"* and deferred the answer to a second reply** — ⭐ **that
was rejected, rightly: it made the user pay a round-trip for a check that is my obligation, not theirs.**
⇒ ⭐ **The brief is a HEADER on the reply, ⛔ never a replacement for it.**

```
DESIGN BRIEF (post-compaction) -- lane: <lane>
  ledger      : N rulings, N/N probes verifying, staleness warnings on <files|none>
  in flight   : <batch + the sha its scope is frozen at, or "nothing">
  constrains  : <ruling ids that BIND what I am about to do>
  moved lately: <any doc from the digest that changes it, with its date>
  spot-check  : <the three ids the hook drew, in my own words, joined to the work>
  would have got wrong: <one concrete thing, or "nothing identified">
```

| ⭐ line | why it is there |
|---|---|
| ⭐⭐ **`spot-check`** | ⛔ **three ruling ids drawn AT RANDOM by the hook** ⇒ **a canned answer cannot fit.** ⚠ **Reciting is not the test — JOINING them to the work is** |
| ⭐⭐⭐ **`would have got wrong`** | ⛔ **the money line.** 📌 Every `2026-08-17` failure was me proceeding **confidently**. ⚠ **If this is vacuous or generic, the brief was theatre — ⭐ the user should push back on that line alone** |
| ⭐ **`constrains`** | ⛔ forces the join between canon and the task **in hand**, not in general |

⛔ **If a line cannot be filled, SAY SO.** ⭐ **An empty line is a FINDING about the ledger** — ⛔ never
something to paper over.

### ⭐⭐⭐ `RELEARN` — **the magic phrase, usable ANYWHERE** *(user, `2026-08-18`)*

> ⭐⭐ **User:** *"maybe we could add some 'magic phrase' that i will use whenever i want the session to
> relearn the design decisions? to be used as part of resumption documents, and available everywhere
> else."*

⭐ **The token is `RELEARN`** — ⛔ **all caps, standing alone**, so ordinary prose about relearning does
not trip it.

| ⭐ where it works | what I do |
|---|---|
| ⭐⭐ **typed by the user**, in any message | **stop, run the re-learn, open the reply with the `DESIGN BRIEF`**, then answer what they asked |
| ⭐⭐ **embedded in a repo document** *(resumption docs, handoffs, design files)* | **the same, when I read that document for the task in hand** — ⭐ it is the user's own canon telling me to ground myself before acting on that file |
| ⭐ **`/relearn`** | the same, as a slash command — 📄 `.claude/commands/relearn.md` |

⭐⭐ **What it runs:** `bash scripts/session-design-brief.sh` *(ledger · 7-day digest · probe verdict ·
three RANDOM ruling ids)*, plus a fresh look at both branches and the in-flight batch.
⛔ **It is NOT a promise to re-read everything** — ⭐ it is the same grounding pass the post-compaction
hook forces, on demand.

⭐ **It works on every lane** and is scoped to that lane *(`2026-10-02`)*.

### ⚠ What this does NOT prove — **stated so nobody over-trusts it**

⭐ It proves the canon was read and applied **at that moment**. ⛔ **It cannot prove I will still apply
it three hours later** — ⭐ **that is what the per-item citation rule covers**: no handoff item or design
answer without a cited basis, which leaves a checkable artefact every time, not just at session start.

---

## 5. Gotchas (the things that actually trip agents up)

1. **Time is frozen in Edit state.** `POST /sim/step`/commands do nothing visible until `POST /preview/enter` + `POST /sim/play`.
   Check `GET /sim/state.inPreview`.
1b. **A 501 `NOT_SUPPORTED_HERE` is an answer, not a fault.** It names the missing capability
   (`time.drive`, `world.read`, `scenario.load`, …) and means *the active perspective cannot serve this*.
   Call `GET /capabilities`, then `POST /perspective` to one whose matrix row has that capability — do not
   retry the same call.
1c. **Pick the load mode deliberately.** `POST /scenario/load/edit` = authoring, time frozen.
   `POST /scenario/load/live` = a real run on every node. CGF gained the shared edit-load handler in `CE-102`
   (`2026-08-28`), so an edit load is no longer partial on that node — still prefer **live** when you want a
   real run, and verify either load by reading state rather than trusting the envelope (§5b).
2. **Arm traces first.** `GET /entities/{networkId}/trace` is empty unless you `POST /trace/observe {on:true}` and then POST /sim/step.
3. **`awaited:false, reason:"sim not running"` is not an error** — it means time wasn't advancing; POST /sim/pause-POST /sim/step
   to observe results instead of waiting.
4. **A POST /checkpoint needs a live run, a restore needs its label.** `POST /checkpoint` answers the label it used; pass it
   to `POST /checkpoint/restore`. A preview is not a POST /checkpoint and is never recorded.
5. **A replay is the cluster's.** `POST /replay` puts every node into its recording; read it with the ordinary
   readers (`GET /entities`, `GET /entities/{networkId}/brain`). The routes PUBLISH — pass `waitForReady:true` or poll
   `GET /replay/status` before reading.
6. **`POST /entities/{networkId}/attribute` keys must be registered** (see `GET /attributes/schema`); unregistered keys are silently
   ignored. For arbitrary fields use `POST /entities/{networkId}/component`.
7. **Non-finite floats** appear as the strings `"NaN"`/`"Infinity"`/`"-Infinity"` in dumps — that's valid
   JSON and tells you a field is non-finite (often a real sim signal), not a serialization bug.
8. **Spawns/commands while paused are queued** — they take effect on the next `POST /sim/step`/`POST /sim/play`.
9. **`live` recording is unavailable** in editor mode; use `mode:"preview"`.
10. **Always `POST /shutdown`** when finished so no runner process is left behind.

---

## 5b. ⭐ `ok:true` IS NOT EVIDENCE — verify by reading STATE

**This is the one rule that would have saved the most time.** The envelope reports *"the request was
accepted"*, which is not *"the thing happened"*. Measured on `--mode all`, three different endpoints
answered `ok:true` having done nothing, or a fraction, of what was asked:

| call | said | actually did |
|---|---|---|
| `POST /scenario/load/edit` | `ok:true` | loaded **nothing** on that node — `scenario:null`, `entityCount:0`, empty `GET /entities` |
| `POST /sim/POST /sim/step {count:120}` | `ok:true` | advanced `simTime` by **0.0167 s** — one frame; and before the cluster booted paused, **every POST /sim/step was refused** and still acked |
| `POST /sim/pause` | `ok:true` | `isPaused` was still `false` on the next read; it flipped a POST /sim/step later |

**Two of those three are now GATED** — `POST /sim/step` honours `count` and returns when the last tick is acknowledged
(`CE-105`), and `POST /sim/pause` returns only once `isPaused` is actually true (`CE-104`). ⛔ **The load is not**:
`POST /scenario/load/edit` still answers `ok:true` having loaded nothing on a cluster node. ⭐ And a **success**
envelope can now carry `hint.why` (see the `/logs` notes) — so **read `hint` on success**, not only on failure.

**So: for every state-changing call, name the read that proves it.** `simTime` for a POST /sim/step,
`GET /status.isPaused` for a POST /sim/pause, `entityCount` + `GET /entities` for a load. It is one extra call and it
is the difference between a diagnosis and a guess.

> **What it costs to skip.** Two root causes in this repo were wrong because of this. A *"the entities never
> move"* finding was measured through steps that were being silently refused — the reading was real, the
> instrument was broken, and the conclusion (*"nothing consumes the intent"*) was false; the consumer was
> running fine. **A measurement taken through an unverified instrument is not evidence.**

## 5c. ⭐ Prove your instrument once, at the start of a session

Before diagnosing anything on a cluster, spend four calls establishing that the routes work:

1. `GET /status` → note `isPaused`, `simTime`, `clusterState`, `perspective`.
2. `POST /sim/pause`, then poll `GET /status` until `isPaused:true` — now you know POST /sim/pause lands.
3. `POST /sim/POST /sim/step {count:1}`, and check `simTime` **moved** — now you know steps are not being refused.
4. `GET /logs {level:"Info", max:40}` — now you know the log is readable (see the `/logs` notes: an
   unfiltered cluster read is ~90% time-sync `Trace` chatter, and an unknown filter is *silently ignored*,
   so a typo returns the whole ring and looks like an answer).

**A cluster boots PAUSED** (that is deliberate), so *"nothing is happening"* is the expected state until you
`POST /sim/play`. Check `isPaused` before believing anything is stuck.

### 5c.1 ⭐⭐⭐ The one test that has caught every instrument fault so far

**Ask the instrument something it CANNOT truthfully answer, and see whether it answers anyway.**

Three faults were found this way in a single investigation (`2026-08-28`), and all three had the *same
shape*: **a plausible, well-formed answer to a different question** — never an error, never an empty
result that looked wrong.

| the impossible question | what a broken instrument did |
|---|---|
| read an entity **scoped to `ExCon`**, which has no ECS world at all | returned a full 33-component dump — proving `?perspective=` was **ignored** and every "per-node" read had been the same node (`CE-112`) |
| `GET /tkb/types` on a cluster node whose catalog was known to be populated | answered `[]`, and *empty is a valid-looking answer*, so it was believed and became the leading hypothesis for a movement bug (`CE-110`) |
| `/logs?limit=400` — `limit` is not a parameter | returned the whole unfiltered ring (`CE-107`) |

⇒ **Empty lists and zero counts are the dangerous ones**, because they read as data rather than as
failure. Before trusting a read that will drive a diagnosis, make one call whose *only* correct answer is a
refusal. If it succeeds, the instrument is not measuring what you think.

### 5c.2 ⛔ `?perspective=` IS IGNORED — switch, then read

`?perspective=` is **not implemented on any route**. Passing it silently reads the **ACTIVE** perspective,
which on `--mode all` is usually a *different node with different state*. Since `CE-112` the response
carries a hint saying so, but the correct pattern is:

```
POST /perspective {"name":"Scenario"}   # then read
GET  /status                            # confirms the active perspective
```

**This matters more than it sounds.** On `--mode all`, `CGF` (Brain) and `SimHost` (Muscle) genuinely
disagree about the same entity: measured `2026-08-28`, entity 1001 held `Class: Tank, AccelGain: 1.8` on
CGF and `PersonalCar, AccelGain: 0` on SimHost. Reading "the cluster" without switching gives you one of
those two answers with no indication which.

### 5c.3 🔴🔴🔴 A FIELD IS ONLY TRUE ON THE NODE THAT OWNS ITS TIER — a zero on the other one is CORRECT

§5c.2 tells you to switch. **This tells you what a switched read is worth**, and it is the trap that costs
the most, because the wrong answer is *well-formed, plausible and silently wrong*.

⛔ **First: the perspective name is NOT the subsystem name.**

| subsystem | perspective to `POST` | role |
|---|---|---|
| CGF | **`Scenario`** ⚠ | Brain |
| SimHost | `SimHost` | Muscle |
| IG | `IG` | — |
| ExCon | `ExCon` | no ECS world — entity routes answer `NOT_SUPPORTED_HERE` |

📌 **Measured `2026-09-04`, and it produced a wrong root cause that was committed before it was caught.**
`BehaviorState.ActiveBehaviorHash` read **`0`** on `SimHost` and was reported as *"no behaviour is running
on the cluster"*. On `Scenario` the same entity, same instant, read **`-1606975122` — byte-identical to the
editor.** The Brain was running the behaviour all along; the Muscle simply does not run the Brain tier, so
its zero was **correct**.

⭐⭐⭐ **The rule: before reading a field, ask which tier owns it. A zero, an absence, or a default on the
other node is EXPECTED and is not evidence of anything.**

| field | authoritative on | on the other node |
|---|---|---|
| `BehaviorState.ActiveBehaviorHash`, `BrainBTreeState`, `MissionPlanQueue`, `TargetMemory`, `ActiveSensorTracks` | **Brain** (`Scenario`) | 0 / empty **by design** |
| `SensorContactList`, `VehicleState`, `NavState`, `WeaponChannel` execution | **Muscle** (`SimHost`) | may lag or differ |
| `NavigationIntent` | written by the **Brain**, consumed by the **Muscle** | present on both — ⭐ compare them to prove the wire |
| `Health`, `VehicleParams`, `PerceptionReceptor` | ⚠ **both, and they can DISAGREE** | scenario-authored on the Brain vs TKB-derived on the Muscle |

⚠ **That last row is a live defect class, not a quirk** — measured the same day: `Health` `50/50` on the
Brain (the scenario's value) and `3000/3000` on the Muscle (the TKB's), from one entity, one instant.

### 5c.4 ⭐ `/diagnostics/architecture` is the ONE route that ignores the perspective

Every other data route answers for the **active** perspective only. This one reports **every subsystem on
the node at once** — modules, ECS systems, and per-translator `sentSamples`/`receivedSamples`. Use it to
answer *"is this system even scheduled here?"* and *"is the wire carrying X?"* **without** switching, and
before you start switching for anything else.

### 5c.5 ⛔⛔ "NOT AVAILABLE" CAN MEAN "NOT WIRED" — and it reads exactly like "not there"

📌 **Measured `2026-09-04` (`CE-169`).** `GET /behaviors` answered `"Behavior registry not available."` on a
cluster node **that was resolving a behaviour hash to run a behaviour at that moment**. The registry was
fully populated; the composition root had simply never handed it to the API. Two more reads were degraded
by the same omission: `/entities/{id}/state` omitted the behaviour **name**, and `/trace` reported
`tier: "unknown"`.

⭐⭐ **The distinguishing test — one call, and it is the same shape as §5c.1:** ask the **editor** the same
question. Identical hash + a resolvable name there ⇒ the thing exists and your instrument on the cluster is
blind. ⛔ **Never let a "not available" become a premise** — it is the R-133 shape: an instrument that cannot
tell *absent* from *unwired* will be read as evidence of absence.

⚠ **Still open at the time of writing (`CE-171`):** `/trace` answers `tier: "unknown"` on every cluster
node, because the tier is selected from the debug **sessions**, which the cluster's service constructor does
not accept at all. `BrainTier` is present and correct on both hosts — ⛔ **do not read `tier: "unknown"` as
"no BTree is running"**.

### 5c.6 ⚠ Fixed-size array components come back COLLAPSED — you cannot decode them from `/entities/{id}`

`BrainBlackboard.BehaviorParameters`, `SensorContactList.EntityIds`, `TargetMemory.ThreatScores` and every
other inline fixed array render as **`{"FixedElementField": N}`** — one element, not the buffer. So an
entity dump can tell you a contact **count** but never the behaviour's live **parameter values**.
⛔ Do not plan a diagnosis around reading blackboard params out of an entity dump; there is no route for it
today.

## 5d. ⭐ Localise a "it works on the editor, not on the cluster" report

The same three reads, run on both hosts, turn a vague UI report into a located defect:

- **`GET /status.entityCount`** — does this node hold the world at all?
- **`GET /entities`** — and can it enumerate it?
- **`GET /panels/_gizmo`, counted by `shape` ignoring `Line`** — is it *drawing* it? (An empty world still emits
  ~600 grid `Line`s, so a non-zero `count` proves nothing — see that route's notes.)

Then, for *"the order is ignored"*, compare an **intent** component against its **status** component on the
entity (`GET /entities/{networkId}` notes spell out the three-way split). Populated intent + absent status + zero velocity
are three different bugs that look identical on screen.

⭐⭐ **And on a cluster, add a fourth read: THE SAME ENTITY ON BOTH NODES** (`POST /perspective` between
them — §5c.2). Brain and muscle hold *different copies*, and a defect can live entirely in the gap:
measured `2026-08-28`, a scenario's authored `VehicleParams` reached CGF intact and was **dropped on the
wire hop**, so the Brain computed a valid path (which rendered) while the Muscle had `AccelGain: 0` and
could not accelerate. **On screen that is indistinguishable from a broken navigator.** A one-node read —
either node — would have confirmed the wrong theory.

## 5e. ⛔⛔ DRIVING IT WITH `curl`

Every route in this document is plain HTTP on the same host. Do not downgrade to reading engine source.

```bash
curl -s --noproxy '*' -m 15 http://localhost:8099/status
curl -s --noproxy '*' -m 90 -X POST http://localhost:8099/scenario/load/live \
     -H 'Content-Type: application/json' -d '{"name":"hill-attack","waitForReady":true}'
```

`--noproxy '*'` matters: an agent sandbox usually exports `HTTPS_PROXY`, and localhost must bypass it.

### 5e.1 🔴🔴🔴 A WRONG PATH RETURNS AN EMPTY DATASET

**This cost a whole false finding, `2026-08-28.`** The gizmo frame is **`GET /panels/_gizmo`**; there is no
`/gizmo/frame`. Never guess a path — **the command reference below (and `GET /capabilities`) is the authoritative
route list**.

⛔⛔ **And here is the trap that turns a typo into a bug report:** a path that does not exist answers

```json
{"ok":false,"data":null,"error":"Not found","hint":null}
```

with **HTTP 200**. A script that reads `data` without checking `ok` gets `None`, defaults it to `[]`, and
prints a confident **zero**. Measured: probing `/gizmo/frame` reported *"0 primitives on every
perspective, not even the grid"* — which reads exactly like a systemic capture failure and was filed as
one. The correct route, same boot, same second, returned **739 primitives with 69 non-`Line` shapes**.

🔒 **So: check `ok` and print `error` BEFORE touching `data`, in every probe script.**

```python
r = json.load(sys.stdin)
if not r.get("ok"):
    print("ROUTE ERROR:", r.get("error")); sys.exit(1)   # never fall through to data
```

**Why this is worse than an ordinary typo:** every other instrument fault in §5c was the *server*
answering a different question. This one is the *client* inventing an answer — and "the feature is
broken" is a far more expensive wrong conclusion than "my call failed". An empty result that you did not
prove came from a live route is not a measurement.

### A POST with no body answers HTTP 411 (an HTML page, not the envelope)

`curl -X POST http://localhost:8099/sim/play` sends no `Content-Length`, and the HTTP server refuses it with **411 Length Required**
before any route runs — so it is not this API's JSON envelope, and nothing happened. No route needs a body: ⭐ send ANY body, even an
empty one — `-d ''` (curl then sends `Content-Length: 0`) or `-d '{}'`. *(CE-3935 G7, measured: no body → 411, `-d ''` → 200. It is the
.NET `HttpListener`'s rule — HTTP allows a bodiless POST — and kept on purpose: removing it means replacing the HTTP server, user `2026-12-31`.)*

### Reading a recording — see the replay analysis runbook

Analysing a past run from its recording alone (search, seek, step, breakpoints in a replay, a behaviour's own fields, diffs): every
step with the commands that work and the traps — `docs/RUNBOOK_Replay_Analysis_Over_Http.md`.

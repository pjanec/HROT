<!--STATUS
state: LIVE
doc-type: coordinator resumption — a STATE snapshot for the next coordinator session. ⛔ Verify every "in flight" line against git before acting.
updated: 2026-12-25 (10:15 UTC)
current-answer: §1 (what you are and the standing duty) → §2 (where things stand) → §4 (the open decisions)
stale-below: nothing yet
known-conflict: docs/blueprints/COORDINATOR_RESUMPTION.md is the OLD coordinator snapshot (2026-09); it owns nothing current — read this file instead.
related-designs:
  - ../presentation/PLAN_Tutorials.md — OWNS the tutorial queues (§2a/§2b), the reserve (§2e, R1–R27), what "done" means (§1)
  - batches/STATUS_Coordinator_Queue.md — the hourly log, newest first (§1); the line for every firing
  - batches/STATUS_Ui_Queue.md · batches/STATUS_Tutorial_Queue.md — the two walkers' own state
  - batches/DECISIONS_Tutorial.md · batches/DECISIONS_Ui.md — questions waiting on the user
-->
# RESUME — coordinator, the tutorial watch (`2026-12-25`)

RELEARN

## 1. What you are

⭐ The **coordinator lane** on branch **`coordinator`** (commit and push there only; no PR). You **merge the lanes, watch the two tutorial walkers, steer
them, and hand them more tutorials when they run dry**. Code only when the user asks (e.g. TKB types, CE-13187, done through a Sonnet worker).

🔒 User, `2026-12-23`: *"both tutorial lanes were asked to run autonomously overnight. I would like you to watch them (together with merging other lanes)
using your hourly wakeups and steer them as needed, giving them more tutorial work if they finish and go idle"* · `2026-12-24`: *"propose tutorials now the
ui and tutrial lanes will pick it using their hourly wakeups"* · R-4439: tutorials go **only to `ui` and `tutorial`**.

⏸ **The hourly self-wake-up is PAUSED** (user, `2026-12-25` 10:13: *"pause hourly wakeup"*): scheduled task `trig_01PZBGL4qXbCBzoichEYjnm8`
("coordinator self-wake-up", cron `4 * * * *`, bound to the OLD session `session_01PDdifL7XwrR7exE7UmJ7kF`), `enabled: false`. ⛔ Never delete it.
⚠ It fires into the old session; a new session wanting the hourly watch asks the user (a new task into the new session, or re-pointing this one).

### The hourly routine (what each firing did — repeat it by hand on "merge lanes")

```bash
cd /home/user/HROT && git checkout -- assets/terrain           # a scenario run deletes assets/terrain/coast/preview.jpg — restore first
L="ui tutorial behaviors backend unreal-ig terrain aero drone ship acro"     # ⭐ acro (the air show) is a lane too
git fetch -q origin $L
for l in $L; do n=$(git rev-list --count HEAD..origin/$l); [ "$n" -gt 0 ] || continue
  if git merge -q --no-edit origin/$l >/dev/null 2>&1; then echo "merged $l ($n)"
  else U=$(git diff --name-only --diff-filter=U)
    if [ "$U" = "docs/blueprints/Blueprint_Issues_Tracker.md" ]; then python3 scripts/tracker-conflict-union.py $U && git add $U && git commit -qm "merge origin/$l into coordinator"
    else echo "CONFLICT $l: $U"; git merge --abort; fi; fi; done
python3 scripts/tracker-counts.py --check     # fast
python3 scripts/rulings-check.py              # ~1–2 min — run it in the background
```
then: read each walker's last hour (`git log origin/<lane> --no-merges --since='65 minutes ago'`), **re-verify every answer key under
`scenarios/tutorials/` the merge touched** (below), add ONE line to `STATUS_Coordinator_Queue.md` §1 (inserted right after `## 1. Now`, prefixed
``⭐ **`HH:MM` — …** Previous:``), commit, push.

**Re-verify a key** (build once, then one run per key, in the background):
```bash
pkill -f Hrot.ClusterRunner.dll; dotnet build Hrot/Runner/Hrot.ClusterRunner/Hrot.ClusterRunner.csproj --no-restore -v q
cd Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0 && dotnet Hrot.ClusterRunner.dll --mode editor --headless --verify <key> --verify-out <dir>
# <dir>/<key>.json → scenarios[0].verdicts[*].ok ; no "verdicts" ⇒ read status + runProblems
```

### Merge rules learned this stretch

| situation | do |
|---|---|
| tracker conflict | union both sides (`scripts/tracker-conflict-union.py`), then `tracker-counts.py --check` |
| `PLAN_Tutorials.md` §2e cell conflict | take the side with the NEWER state (✅ over 🔨 over 📮) |
| a CODE conflict where two lanes reconciled the same thing twice | take the side that is the superset, after checking with `git log <base>..HEAD -- <file>` that no commit is lost; build + run that area's tests |
| a CODE conflict in hot / subtle code you did not write (navmesh baker, allocation work) | `git merge --abort`, leave a `NOTE_Coordinator_To_<Lane>_Merge_Coordinator_*.md` asking that lane to merge `coordinator` and keep both; merge it next hour (📌 terrain `2026-12-25` 01:04 → 02:04, worked) |
| thumbnail atlas slot clash (two lanes packed a picture in the same cell) | keep ours, cut the other side's cell out of its page with Pillow (system PIL is broken: `python3 -m venv <scratch>/venv && <scratch>/venv/bin/pip install pillow`), `scripts/thumbnails.py --add-image <png> --name <stem>` with the venv python, bump `EntityTypeCatalogTests` counts (📌 `2026-12-24` 23:04, MB-339 vs AAV7A1) |
| a key on the `airfield` terrain (T15, T10b's model) "made no progress for 30 s" | cold-VM artefact: the terrain imports on first use (~3 min) and the verify gives up — NOT evidence; say so |

## 2. Where things stand (`2026-12-25` 10:15, coordinator `2fdc3b52e1`+ — verify with git)

### ui lane (ground, buildings, people)
- ✅ done this stretch: T13, T14, M3, T17, T18, T19, T5, T15 (sortie 4/4; its divert takes ⏸ on backend), **batch 3** T20 (10/10 + `tut-20b` 4/4) · T21 8/8 ·
  T22 8/8 · T23 8/8 · T24 4/4 + `tut-24b` 6/6 · T25 9/9, **batch 4** T29 7/7 · T30 7/7 · T31 6/6 · T32 6/6 — every key re-verified by the coordinator.
- 🔨 next: **T33 The trainee's devices** (CE-13201) — the last of batch 4 ([handoff](batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_4.md)).
- queue A's ⚠: M1 2/4 (behaviors CE-6595), T9 5/6 (CE-13017), T12 now 5/5 ✅.
- ⇒ **when T33 is done ui is out of tutorials** — propose a batch 5 (see §3).

### tutorial lane (what moves, flies, floats)
- ✅ walked: T8a (⏸ 4/6 on D-2), M2 5/5, T10, T10b (key not yet written), T11, T16, T26 (all four models green), T27 (models 62/0; key not yet written).
- 🔨 now: **batch 4** ([handoff](batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md)) — T34 The drone pilot (models 3/4, cast not placeable yet), then T35
  traffic and the convoy · T36 attack from the air · T37 the motorcycle raid.
- ⚠ **owes rails** for five editor fixes (CE-18029 / 18032 / 18033 / 18034 / 18035) — **blocked: `Bash` was refused twice by the auto-mode classifier**
  adding one Fact to `Hrot.Presentation.Tests/Behavior/BehaviorParamsFormTests.cs` + building that project. Relayed to the user; only they can approve it there.
- ⏸ waiting: T28 Sea drones (acro's harbour demo), T8a (the user's D-2), T3 re-walk (behaviors CE-4992).

### other work this stretch (all pushed)
- **CE-13187** — 19 unreal-ig models registered as TKB types (`3804e1dd76`): USVs 144–146, frigates 147–148, Puma 149, T-72B3 150, EQ240 151, HEMTT 152, Tigr 153,
  M-ATV 154, Foxhound 155, S-400 156, Orion-E 420, Chaklun 421, P1-SUN 422, Su-75 423, UH-1Y 424, V-22 425. Deferred: subs, UUV, torpedo, anti-ship missiles,
  the Pelican. ⚠ Ukraine DIS country 260 + China 45 unverified. NOTEs: [→ unreal-ig](batches/NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles.md) (every DIS),
  [→ acro](batches/NOTE_Coordinator_To_Acro_Usv_And_Frigate_Types_Exist.md) (build the harbour demo's boats / frigate on 144–148, not beside them).
- R-4440 / CE-18022 — *Put aboard* on a unit embarks its men (drone built it, `7abeba2f49`).
- TerrainWorldMesh water: CE-3851 (edge bins) + backend's CE-5098 (outer sea) combined at the coordinator; terrain's later refinements on top.

## 3. Proposing more tutorials (the reserve is used up through R44)

⭐ **`2026-12-26` — batch 6 dispatched** (R36–R44, CE-13216…13224; [ui](batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_6.md) T46–T49 · [tutorial](batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md) T50–T54): every feature had a tutorial after batch 5, so batch 6 picks from the 337 CAPABILITIES no tutorial touches (largest clusters). ⛔ R-4445: no FPV / bomber / swarm.


⭐ **`2026-12-26` — batch 5 dispatched by the smoke-suite coordinator session** (user: *"Check the ui and tutorial lane thay migt need new work"*): R28–R35 ([ui](batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_5.md) T38–T41 · [tutorial](batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_5.md) T42–T45), CE-13208…13215, chosen as the capability catalogue's 14 features no tutorial teaches. ⭐ For batch 6, start from the same catalogue check instead of browsing folders.


⭐ Method that worked: list `scenarios/demos/<category>/` for features with green models and no tutorial; write rows into PLAN §2e (next R-number,
`teaches` / `model scenarios` / `theme` / dispatched cell), ONE `HANDOFF_Coordinator_To_<Lane>_Tutorials_Batch_<N>.md` per lane listing them in order
(the lane starts each itself), tracker rows from the coordinator block. ⭐ Candidates not yet used: civilians-and-crowd (armed civilians, surrender,
shields), animals, urban-fight (`uf-*`), the LLM commanders (`llm-*`), more `devices/` (rifle sights, RWS modes), sensing-and-weather (`pe-*` hearing / sight),
traversal (ladders, towers), aggregates (`agg-defend-fires`, `agg-march-mounted`), weapons-and-fires (flamethrower, mortar roof).

**Ids:** coordinator CE block next free **`CE-13225`** (CE-13000–13999); rulings next free **`R-4441`** (R-4000–4999).

## 4. ⏳ Open — waiting on the USER (lean in each)

| | lean |
|---|---|
| **D-2** ([DECISIONS_Tutorial](batches/DECISIONS_Tutorial.md)) — T8a: a Bradley holds 6, the squad is 9, a fire team is a field on the man, not an entity | ⭐ **A**: the ORBAT chooser offers `Infantry Squad 1 — A Team`, resolved by `FireTeam`, built by the **tutorial** lane (R-4436); drone offered too |
| **CE-6636** ([DECISIONS_Ui](batches/DECISIONS_Ui.md)) — a refused scenario load is silent; how the editor recovers | ui's question; read it there |
| the tutorial lane's refused `Bash` (§2) | the user approves it in that session, or says to skip rails |
| drone's tracker-habit proposal (rewrite a row's headline when appended evidence contradicts it + a check that cited shas resolve) | ⭐ yes |
| unreal-ig must map the new types (13 from CE-13178/3816, 19 from CE-13187) | it has no wake-up — the user starts it |

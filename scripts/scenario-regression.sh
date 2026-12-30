#!/usr/bin/env bash
# scenario-regression.sh — the NIGHTLY scenario regression (CE-4042, docs/DESIGN_Scenario_Regression.md).
#
#   ALL=1 scripts/scenario-regression.sh              # every scenario with a checks.json (⛔ overnight only — R-4443; no names = the tiers, below)
#   scripts/scenario-regression.sh --smoke            # one canary per feature · --group <FEATURE>… every scenario of a feature
#   scripts/scenario-regression.sh --macro <name>…    # every scenario that uses a macro (after editing it)
#   scripts/scenario-regression.sh ua-tank-ammo       # one (or a,b,c)
#   OUT=artifacts/regression NO_BUILD=1 scripts/scenario-regression.sh test-move
#   TIER=cluster scripts/scenario-regression.sh farm-under-fire   # ⭐ RT-5: the CLUSTER tier (--mode all, no golden, replication sanity)
#   ALL=1 JOBS=2 scripts/scenario-regression.sh       # ⭐ R-2141: N runner processes side by side, the list split round-robin (NIGHTLY only)
#
# ⭐⭐ R-2141 (user, 2026-11-21): after a change run ONLY the changed features' own scenarios (docs/CAPABILITIES.md); the whole set runs
# overnight, several at once — "only overnight, not after every little change in every behavior".
#
# Each scenario runs in a FRESH editor process (headless, no window, no Xvfb) — a reload still leaks state (CE-3294) — judged
# by its checks.json and compared with its golden.json. Writes to $OUT: <scenario>.log, <scenario>.json, summary.json, junit.xml.
# Exit code 0 = every scenario passes. A CI job runs exactly this (template: docs/ci/scenario-regression.workflow.yml).
set -euo pipefail
cd "$(dirname "$0")/.."

# ⭐⭐ CE-18023 (tutorial, 2026-12-24) — names may be given SPACE-separated as well as comma-separated.
#   📌 Why: every tutorial gate in the docs is written `scenario-regression.sh a b c` (PLAN_Tutorials §1 and three handoffs),
#   and with only "${1}" read that silently ran scenario `a` ALONE and reported "1 of 1 pass" — a green gate that tested a third
#   of what it named. ⇒ accept both forms rather than correct four documents and hope (CLAUDE.md: make it right BY CONSTRUCTION).
# ⭐⭐ R-4443 (user, 2026-12-26: "how to make sure the lanes run those canaries and not so many individual scenarios") — the cheap command is
#   the right one: NO names no longer means "all 785" (~7 h serial); it prints the tiers and stops. The full set needs ALL=1.
#     scripts/scenario-regression.sh <a> [b …]          # the scenarios you ADDED or CHANGED (the R-4277 DONE proof)
#     scripts/scenario-regression.sh --smoke            # once before handing back / merging: one canary per feature (docs/smoke.json, ~47 min)
#     scripts/scenario-regression.sh --group <FEATURE>… # a red canary's feature, every scenario of it (docs/capabilities.json)
#     scripts/scenario-regression.sh --macro <name>…    # after editing a macro: every scenario that uses it (ML-G5, CE-13301)
#     ALL=1 JOBS=2 scripts/scenario-regression.sh       # the FULL set — overnight / weekly only, never after a change
usage() { cat <<'U'
the tiers (R-4443):
  scripts/scenario-regression.sh <a> [b …]          # the scenarios you ADDED or CHANGED (the R-4277 DONE proof)
  scripts/scenario-regression.sh --smoke            # once before handing back / merging: one canary per feature (~47 min)
  scripts/scenario-regression.sh --group <FEATURE>… # a red canary's feature: every scenario of it
  scripts/scenario-regression.sh --macro <name>…    # after editing a macro: every scenario that uses it
  ALL=1 JOBS=2 scripts/scenario-regression.sh       # the FULL set: overnight / weekly only
U
}
if [[ $# -eq 0 ]]; then
  if [[ "${ALL:-0}" == "1" ]]; then WHAT=all; else usage; echo "⛔ no scenarios named — pick a tier above (the full set needs ALL=1)"; exit 2; fi
elif [[ "$1" == "--smoke" ]]; then
  WHAT="$(python3 "$(dirname "$0")/regression-select.py" --smoke)" || exit 2
elif [[ "$1" == "--group" ]]; then
  shift; [[ $# -ge 1 ]] || { echo "⛔ --group needs a feature id (docs/CAPABILITY_CATALOGUE.md)"; exit 2; }
  WHAT="$(python3 "$(dirname "$0")/regression-select.py" --group "$@")" || exit 2
elif [[ "$1" == "--macro" ]]; then
  shift; [[ $# -ge 1 ]] || { echo "⛔ --macro needs a macro name (a folder under macros/, e.g. forces/red-qrf)"; exit 2; }
  WHAT="$(python3 "$(dirname "$0")/regression-select.py" --macro "$@")" || exit 2
elif [[ $# -gt 1 ]]; then WHAT="$(IFS=,; echo "$*")"
elif [[ -z "$1" ]]; then echo "scenario regression: an empty list — nothing to run"; exit 0   # a CI shard with nothing assigned
elif [[ "$1" == "all" && "${ALL:-0}" != "1" ]]; then echo "⛔ 'all' needs ALL=1 — the full set is overnight / weekly only (R-4443)"; exit 2
else WHAT="$1"; fi
OUT="${OUT:-artifacts/scenario-regression/$(date -u +%Y%m%d-%H%M%S)}"
RUNNER=Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll

if [[ "${NO_BUILD:-0}" != "1" ]]; then
  # ⚠ restore first: --no-restore after a merge that adds a package runs without it (CLAUDE.md, the third stale-binary trap)
  dotnet restore Hrot/Runner/Hrot.ClusterRunner >/dev/null
  dotnet build Hrot/Runner/Hrot.ClusterRunner --no-restore -v q -nologo
fi

mkdir -p "$OUT"
echo "scenario regression: $WHAT → $OUT"
set +e
JOBS="${JOBS:-1}"
if [[ "$JOBS" -gt 1 ]]; then
  # each shard is its own runner process (each verify child already has a PRIVATE staging root — DESIGN_Scenario_Regression §8, so shards cannot collide)
  if [[ "$WHAT" == "all" ]]; then
    mapfile -t LIST < <(find scenarios -name checks.json -printf '%h\n' | xargs -n1 basename | sort -u)
  else
    IFS=',' read -r -a LIST <<< "$WHAT"
  fi
  pids=()
  for ((k = 0; k < JOBS; k++)); do
    part=""
    for ((i = k; i < ${#LIST[@]}; i += JOBS)); do part+="${part:+,}${LIST[$i]}"; done
    [[ -z "$part" ]] && continue
    OUT="$OUT/shard-$k" NO_BUILD=1 JOBS=1 TIER="${TIER:-editor}" "$0" "$part" > "$OUT/shard-$k.txt" 2>&1 &
    pids+=($!)
  done
  code=0
  for p in "${pids[@]}"; do wait "$p" || code=1; done
  set -e
  python3 - "$OUT" <<'PY'
import json, glob, os, sys
out = sys.argv[1]; rows = []
for f in sorted(glob.glob(os.path.join(out, "shard-*", "*.json"))):
    if os.path.basename(f) == "summary.json": continue
    try: d = json.load(open(f))
    except Exception: continue
    for s in d.get("scenarios", []):
        bad = [v["name"] for v in s.get("verdicts", []) if not v.get("ok")]
        # CE-19004 (acro) - a scenario that never ran (refused checks, a load that hung) has no verdicts: without this the merge counted it as a pass
        if not d.get("passed", True) and not bad: bad = s.get("runProblems") or [f"did not pass: {s.get('status')}"]
        # CE-3876 - a run that produced nothing (the child says "void": 0 steps + a run problem) is VOID, not a failing scenario
        void = bool(s.get("void")) or (not d.get("passed", True) and s.get("steps") == 0 and bool(s.get("runProblems")))
        rows.append({"scenario": os.path.basename(f)[:-5], "ok": not bad and not void, "void": void, "failing": bad})
json.dump({"scenarios": rows, "pass": sum(r["ok"] for r in rows), "void": [r["scenario"] for r in rows if r["void"]], "total": len(rows)}, open(os.path.join(out, "summary.json"), "w"), indent=1)
print(f"[Verify] {sum(r['ok'] for r in rows)} of {len(rows)} pass (JOBS shards merged); failing: " + ", ".join(r["scenario"] for r in rows if not r["ok"] and not r["void"])
      + ("; VOID (the run produced nothing - not a scenario failure; re-run): " + ", ".join(r["scenario"] for r in rows if r["void"]) if any(r["void"] for r in rows) else ""))
PY
  grep -h "\[Verify\] [0-9]* of" "$OUT"/shard-*.txt || true   # each shard's own count — a scenario that never loaded has no verdicts to merge
  echo "shards: $OUT/shard-*/junit.xml · summary: $OUT/summary.json · exit $code"
  exit $code
fi
if [[ "${TIER:-editor}" == "cluster" ]]; then
  # ⭐ RT-5 (R-4279) — one fresh --mode all cluster per scenario, judged over HTTP in sim time (it starts xvfb-run itself when there is no display)
  dotnet "$RUNNER" --mode all --verify "$WHAT" --verify-out "$OUT"
else
  # ⭐ CE-1996 / TI-4 (DESIGN_Simulated_User_Input §11) — a scenario whose checks say "windowed": true drives the REAL UI (its ui rows): it runs in a WINDOWED
  #   editor (a hidden window under xvfb), every other one headless as before. Two runner processes; the windowed set reports into $OUT/windowed.
  read -r HEADLESS WINDOWED < <(python3 - "$WHAT" <<'PY'
import json, os, sys
what = sys.argv[1]
found = {}
for d, _, files in os.walk("scenarios"):
    if "checks.json" in files: found.setdefault(os.path.basename(d), os.path.join(d, "checks.json"))
names = sorted(found) if what == "all" else [n for n in what.split(",") if n]
def windowed(n):
    try: return json.load(open(found[n])).get("windowed") is True
    except Exception: return False
h = [n for n in names if not windowed(n)]; w = [n for n in names if windowed(n)]
print(",".join(h) or "-", ",".join(w) or "-")
PY
)
  code=0
  if [[ "$HEADLESS" != "-" ]]; then dotnet "$RUNNER" --mode editor --headless --verify "$HEADLESS" --verify-out "$OUT" || code=1; fi
  if [[ "$WINDOWED" != "-" ]]; then
    echo "windowed (hidden window, xvfb): $WINDOWED"
    HROT_HIDDEN_WINDOW=1 xvfb-run -a --server-args="-screen 0 1600x1000x24" \
      dotnet "$RUNNER" --mode editor --verify "$WINDOWED" --verify-out "$OUT/windowed" || code=1
  fi
  (exit $code)
fi
code=$?
set -e
# ⭐⭐ CE-15041 (drone, 2026-12-30) — A DISABLED BEHAVIOUR SLOT FAILS THE RUN.
#   The engine already says it precisely at load: an EDIT load (what this harness uses) admits a slot whose params do not
#   validate as DISABLED and WARNs — by design, so an author mid-edit is not blocked (CE-6668 / R-1071). ⛔ In a REGRESSION run
#   that is never what we want: the scenario runs with, say, a Trigger that does nothing, and can still PASS while proving less
#   than it claims. 📐 Measured cost of that warning being one nobody greps: ~5 hours and five wrong framings on one scenario.
#   ⇒ the gate reads the engine's own line and fails the run, quoting it verbatim.
if ls "$OUT"/*.log >/dev/null 2>&1 || ls "$OUT"/shard-*/*.log >/dev/null 2>&1; then
  disabled=$( { grep -h -A20 "behaviour problem(s) - admitted disabled" "$OUT"/*.log "$OUT"/shard-*/*.log 2>/dev/null || true; } \
             | { grep -E "^ - " || true; } | sed 's/^ - //' | sort -u )
  if [[ -n "$disabled" ]]; then
    echo "[Gate] FAILED — a behaviour slot was DISABLED at load, so it never ran (CE-15041):"
    echo "$disabled" | sed 's/^/  - /'
    echo "[Gate] fix the scenario: a target is \"@Key\", \"^param\" or an entity GUID — never a display name."
    code=1
  fi
fi
echo "junit: $OUT/junit.xml · summary: $OUT/summary.json · exit $code"
exit $code

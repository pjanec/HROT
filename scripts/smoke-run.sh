#!/usr/bin/env bash
# Resumable smoke run (DESIGN_Scenario_Regression §23, R-4441/R-4442): runs every canary of the list that has no result yet, ONE AT A TIME
# (two scenario processes at once void runs), each into its own folder, so a killed run loses only the canary in flight.
#
#   scripts/smoke-run.sh [OUT=artifacts/smoke-v0] [LIST=<comma list>, default: regression-select.py --smoke]
#   Run it from a worktree you built once (dotnet build Hrot/Runner/Hrot.ClusterRunner). Re-run the same command to resume.
# Log: $OUT/run.log — one line per canary: name, wall seconds, PASS / FAIL / VOID / NORESULT.
set -u
cd "$(dirname "$0")/.."
OUT="${OUT:-artifacts/smoke-v0}"; mkdir -p "$OUT/each"
LIST="${LIST:-$(python3 scripts/regression-select.py --smoke)}"
echo "== $(date -u +%T) resume $OUT tree=$(git rev-parse --short HEAD)" >> "$OUT/run.log"
for s in ${LIST//,/ }; do
  [ -f "$OUT/each/$s/summary.json" ] && continue
  t0=$(date +%s); rm -rf "$OUT/each/$s"
  NO_BUILD=1 JOBS=1 OUT="$OUT/each/$s" nice -n 19 scripts/scenario-regression.sh "$s" > /dev/null 2>&1
  r=$(python3 -c "import json;d=json.load(open('$OUT/each/$s/summary.json'));print('PASS' if d['pass']==d['total'] else ('VOID' if d.get('void') else 'FAIL'))" 2>/dev/null || echo NORESULT)
  echo "$s $(( $(date +%s) - t0 ))s $r" >> "$OUT/run.log"
done
echo "== $(date -u +%T) done" >> "$OUT/run.log"

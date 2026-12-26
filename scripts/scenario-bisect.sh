#!/usr/bin/env bash
# Find the commit that broke ONE scenario (DESIGN_Scenario_Regression §23, SC-6): `git bisect run` with that scenario's verify as the test.
#
#   scripts/scenario-bisect.sh <scenario> <good-sha> [bad-sha=HEAD]
#
# Works in its own worktree (../wt-bisect), so the caller's tree is untouched. Each step builds the runner incrementally and runs the
# scenario once, headless (the editor tier). A step whose run is VOID (0 steps / did not start) or does not build is SKIPPED (exit 125),
# never counted as bad. Prints the first bad commit and the lane that made it (its branch-of-origin from the merge history, best effort).
# ⚠ One run per step: a timing / outcome row that varies between runs can bisect to noise — judge the culprit's diff before acting (R-3130).
set -u
S="${1:?scenario}"; GOOD="${2:?good sha}"; BAD="${3:-HEAD}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; WT="${WT:-$ROOT/../wt-bisect}"
cd "$ROOT"; BAD=$(git rev-parse "$BAD"); GOOD=$(git rev-parse "$GOOD")
git worktree remove --force "$WT" 2>/dev/null; git worktree add -q --detach "$WT" "$BAD" || exit 2
STEP="$WT/.bisect-step.sh"
cat > "$STEP" <<STEPEOF
#!/usr/bin/env bash
cd "$WT"
dotnet build Hrot/Runner/Hrot.ClusterRunner/Hrot.ClusterRunner.csproj -v q -nologo >/dev/null 2>&1 || exit 125
OUT="$WT/.bisect-out/\$(git rev-parse --short HEAD)"; rm -rf "\$OUT"; mkdir -p "\$OUT"
( cd Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0 && timeout 3600 dotnet Hrot.ClusterRunner.dll --mode editor --headless --verify "$S" --verify-out "\$OUT" >/dev/null 2>&1 )
python3 - "\$OUT/$S.json" <<'PY'
import json, sys
try: d = json.load(open(sys.argv[1]))
except Exception: sys.exit(125)
s = (d.get('scenarios') or [{}])[0]
if s.get('void') or (s.get('steps') == 0 and s.get('runProblems')): sys.exit(125)
v = s.get('verdicts') or []
sys.exit(0 if v and all(x.get('ok') for x in v) and not s.get('runProblems') else 1)
PY
STEPEOF
chmod +x "$STEP"; cp "$STEP" /tmp/scenario-bisect-step.sh
cd "$WT" && git bisect start -q "$BAD" "$GOOD" && git bisect run /tmp/scenario-bisect-step.sh | tail -25
C=$(git bisect view --format=%H -1 2>/dev/null | head -1)
echo "first bad: $(git log -1 --format='%h %an %s' refs/bisect/bad 2>/dev/null)"
echo "lane (merges that brought it to $BAD): $(cd "$ROOT" && git log --merges --ancestry-path --format='%s' "$(git -C "$WT" rev-parse refs/bisect/bad)..$BAD" 2>/dev/null | grep -o "origin/[a-z-]*" | tail -1)"
git bisect reset -q; cd "$ROOT"; git worktree remove --force "$WT"

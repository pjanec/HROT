#!/usr/bin/env bash
# Who is already on it? Searches the tracker row status lines on EVERY lane's pushed branch — a lane marks a row
# "🟡 BUILDING <date> (<lane>)" and pushes it BEFORE the first line of a fix (the lane protocol, R-4470).
#   scripts/who-has.sh <keyword> [more...]   # case-insensitive: a defect, a scenario, a file, a CE id
#   scripts/who-has.sh --building            # every row some lane marks BUILDING, on any branch
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
LANES="coordinator ui tutorial behaviors backend unreal-ig terrain aero drone ship"
T=docs/blueprints/Blueprint_Issues_Tracker.md
git fetch -q origin $LANES 2>/dev/null || true
if [ "${1:-}" = "--building" ]; then pat='BUILDING'; only_open=0
else [ $# -ge 1 ] || { echo "usage: scripts/who-has.sh <keyword>... | --building" >&2; exit 2; }
  pat=$(printf '%s|' "$@"); pat="${pat%|}"; only_open=1; fi
declare -A seen; found=0
for l in $LANES; do
  ref="origin/$l"; git rev-parse -q --verify "$ref" >/dev/null || continue
  while IFS= read -r row; do
    id=$(echo "$row" | grep -oE '\*\*CE-[0-9]+\*\*' | head -1 | tr -d '*' || true)
    [ -n "$id" ] || continue
    st=$(echo "$row" | grep -oE '(📋|🟡|✅|⏸|⛔)[^(]{0,60}\([^)]{0,80}\)' | head -1 || true)
    if [ $only_open = 1 ] && echo "$row" | grep -qE '^- \[x\]'; then continue; fi
    key="$id|$st"; [ -n "${seen[$key]:-}" ] && continue; seen[$key]=1
    found=1; printf '%-9s %-10s %s\n' "$id" "[$l]" "${st:0:150}"
  done < <(git show "$ref:$T" 2>/dev/null | grep -E '^- \[[ x]\] \*\*CE-' | grep -iE "$pat" || true)
done
[ $found = 0 ] && echo "no tracker row on any lane matches: $pat"
exit 0

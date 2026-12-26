#!/usr/bin/env bash
# The WHOLE-REGISTRY rails — run after every merge (user, 2026-12-26: "Yes run"; R-4450). They belong to no feature, so no lane's own gates run them
# (R-4443): 📌 six component types without a [DataPolicy] sat red on the shared line from 12-17 to 12-26. Seconds to run once built.
#
#   scripts/registry-rails.sh              # restore + build the four test projects, then run the rails
#   NO_BUILD=1 scripts/registry-rails.sh   # reuse the last build (only right if nothing changed since — see CLAUDE.md's stale-binary traps)
#
# Exit 0 = every rail green. Pair it with scripts/wire-id-check.py (wire ids given twice).
set -u
cd "$(dirname "$0")/.."
RAILS=(
  "Hrot/Runner/Hrot.ClusterRunner.Tests|FullyQualifiedName~EveryComponentTypeDeclaresItsDataPolicyTests|FullyQualifiedName~RecordedManagedComponentsAreImmutableTests"
  "Hrot/Subsystems/Hrot.SimHost.Tests|FullyQualifiedName~TheFourRoutingTablesAgreeTests"
  "FDP/Engine/Fdp.Core.Tests|FullyQualifiedName~ComponentIdCatalogueTests"
  "FDP/Toolkits/Fdp.Toolkits.Tests|FullyQualifiedName~RegistryAuditTests"
)
code=0
for row in "${RAILS[@]}"; do
  IFS='|' read -r proj f1 f2 <<< "$row"
  filter="$f1${f2:+|$f2}"
  if [[ "${NO_BUILD:-0}" != "1" ]]; then
    # ⚠ build the TEST project (CLAUDE.md, the second stale-binary trap); restore first (the third)
    dotnet restore "$proj" >/dev/null && dotnet build "$proj" --no-restore -v q -nologo >/dev/null 2>&1 || { echo "BUILD FAILED  $proj"; code=1; continue; }
  fi
  out=$(dotnet test "$proj" --no-build --filter "$filter" -v q -nologo 2>&1 | grep -E "Passed!|Failed!|error|No test matches" | tail -2)
  echo "$(basename "$proj"): ${out:-no result}"
  echo "$out" | grep -q "Passed!" || code=1
done
exit $code

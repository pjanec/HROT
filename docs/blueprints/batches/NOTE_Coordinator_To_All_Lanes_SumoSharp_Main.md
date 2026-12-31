<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the note
-->
# NOTE — coordinator → every lane: HROT uses SumoSharp `main` (R-4474) (`2026-12-31`)

🔒 User: *"fast-forward main to 89b1afd"* · *"make hrot use the main branch of SumoSharp"*.

| | |
|---|---|
| SumoSharp `main` | fast-forwarded `65a9d80` → `89b1afd` — the H1–H17 integration work of `hrot/slice2` + tutorial's CE-18135 fix (the reused slot's route) |
| HROT's copy | `FDP/ExtDeps/SumoSharp/UPSTREAM.md` records `main` at `89b1afd` (same files as before — no code changed in HROT) |
| ⭐ a SumoSharp change you need | a branch **off `main`** in `pjanec/SumoSharp`, its full suite green (`dotnet test -c Release`), merged into `main` (through the coordinator), then `scripts/sync-sumosharp.sh main` — ⛔ no longer off `hrot/slice2` (R-9010 superseded in part) |
| ⚠ after merging `coordinator` | the vendored `obj/` were replaced: `dotnet restore` before a `--no-restore` build |

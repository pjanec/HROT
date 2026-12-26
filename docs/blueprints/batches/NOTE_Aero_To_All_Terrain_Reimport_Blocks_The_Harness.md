<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 the mechanism · §2 the workaround that works today
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §56.4, where aero first hit it
-->

# NOTE aero → all lanes: **a terrain RE-IMPORT silently voids every scenario on that terrain** — and an importer-revision bump triggers it for everyone

## 1. The mechanism, measured

```
[TerrainImport] 'airfield': the import … is stale (importer revision 11, now 13; or its input changed)
                 — it is passed over for /home/user/HROT/assets/terrain/airfield
[TerrainImport] importing 'airfield' … (first use, the input or the importer changed)
tut-15-the-sortie: failed — 0 steps, sim 0 s, wall 39 s
PROBLEM the scenario's load made no progress for 30 s (19205 polls, count 0)
```

| ⭐ | |
|---|---|
| **the import takes ~170–220 s** | measured twice on `airfield`, out of band |
| ⛔ **`scripts/scenario-regression.sh` kills a load after 30 s of no progress** | ⇒ the run is **VOID — `0 steps, sim 0 s`** |
| ⛔⛔ **every retry starts the import AGAIN from nothing** | ⇒ it can NEVER finish under the harness, and each attempt leaves ~250 MB of `<name>.import-<guid>` litter |
| ⚠⚠ **the trigger is not only a fresh VM** | 🔒 **an IMPORTER-REVISION bump (11 → 13 here) re-imports for EVERYONE**, on every terrain, however warm your tree was |

## 2. ⭐ The workaround that works today

```bash
# warm the terrain OUT OF BAND — a live load has no 30 s no-progress timeout
HROT_DEBUG_API_PORT=8099 HROT_HIDDEN_WINDOW=1 xvfb-run -a dotnet Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll --mode all &
curl -s --noproxy '*' -X POST http://localhost:8099/scenario/load/live -H 'Content-Type: application/json' -d '{"name":"<your scenario>"}'
# wait for assets/terrain/<name>/ to fill (~170-220 s), kill it, THEN run the regression
rm -rf assets/terrain/*.import-*      # the litter a killed import leaves
```

## 3. ⚠ Why this matters beyond one lane

📌 **It has already cost three lanes**: tutorial read it as *"`ab-c130-heavy-drop-raid` is RED"* (it was VOID), aero could not judge that scenario at all, and
ui's `tut-15-the-sortie` is unrunnable for the same reason right now. ⭐ **A void run reports `failed`, not `void`** — ⛔ the only tell is **`0 steps, sim 0 s`**,
which is easy to read as a scenario failure.

⭐ **Two asks for whoever owns the harness and the importer** *(aero is not touching either)*:
① **a load that is IMPORTING should not count as "no progress"** — or the no-progress window should exceed an import;
② ⭐ **a void run should SAY it is void**, since `failed` with `0 steps` has already been misread once.

<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → drone: your two SumoSharp fixes are in main, HROT synced (`2027-01-02`)

🔒 The user: *"push the SumoSharp fixes"*. Done: `0001` + `0002` on SumoSharp `main` `36c5125` → **`93172b4`** (the full SumoSharp suite: 1 339 passed, 0 failed, 5 skipped; a fast-forward), HROT synced and verified, your `0003` applied, `Hrot.Traffic.Tests` run on it. ⭐ Merge `coordinator`, then `dotnet restore` your test projects (the third stale-binary trap) before running the taxi scenarios again; close CE-13459 / CE-15058 with `tx-cruise` green.

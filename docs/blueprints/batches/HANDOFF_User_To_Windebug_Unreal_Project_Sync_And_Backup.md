# HANDOFF — the user → windebug (written by unreal-ig at the user's request, `2027-01-01`): sync and back up the Unreal IG project

> 🔒 User, verbatim: *"I'm trying to find a way how to synchronize and archive the whole Unreal IG project. I have one more computer where I might
> work on this project. And I am trying to find a usable synchronization workflow, as well as backup workflow. I have attached a recommendation from
> Google Gemini how we can approach this, and I would like you to save it and write a handoff for the Windows debugging session to take this task so
> you stay focused on the Unreal IG development, and that lane will design the mechanism and will discuss it with me."*

⭐ **Your task: DESIGN the mechanism and DISCUSS it with the user** (the user decides; no building before they approve). Report to the coordinator as
usual (`NOTE_Windebug_To_Coordinator_*`). ⛔ Do not change anything in `D:\Work\HrotUnreal` without the user's go — unreal-ig works in it every day
(one Unreal and one build at a time on this machine).

**The input:** Gemini's recommendation, saved verbatim — [REF_Google_Drive_Sync_Backup_Gemini.md](../../designs/IG/reference/REF_Google_Drive_Sync_Backup_Gemini.md)
(Google Drive + rclone; pack per folder, not one giant archive; one `current/` set + rolling snapshots). ⚠ It is a generic recipe for "datasets";
check each point against the facts below rather than adopt it blindly.

## The facts of the project (measured by unreal-ig, `2027-01-01`)

| | |
|---|---|
| where | `D:\Work\HrotUnreal` (UE 5.8 at `C:\UE_5.8\UE_5.8`); `Content/` **~53 GB** (the biggest: `Hrot` 9.5, `CitySampleVehicles` 7.5, `EuropeanBeech` 7.0, `CitySampleCrowd` 6.1, `Megaplant_Library` 5.1, `CommonHazel` 4.7, `Fab` 4.1, `Maps` 1.7 GB); **`.git` ~31 GB** (the history with its LFS objects) |
| version control | ⭐ a LOCAL git repo + **Git LFS**, **no remote** — our own content (kits, levels, labs, cut meshes) is versioned there; unreal-ig commits by path |
| the existing backup | ⭐ `D:\Work\HrotUnreal\backup.ps1` — mirrors `.git` (every version, LFS objects) + the encryption key to an external drive (`E:\HrotUnrealBackup`) and `fsck`s it. ⚠ It backs up ONLY what git holds — see the next row |
| ⛔ NOT in git (`.gitignore`) — yet needed to open the project | the **purchased / downloaded packs**: `Content/Hrot/Audio`, `Hrot/AudioPro`, `Hrot/Vehicles/Standard`, `Content/Mixamo`, `Fab`, `CitySampleCrowd`, `CitySampleVehicles`, `Characters`, `Weapons`, `Megaplant_Library`, `EuropeanBeech`, `US_Soldier`, `Insurgent_2`, `Modern_Insurgent_7`, `M4_Sherman`, `AnimalVarietyPack`, `Bike`, `Effects`, `Realistic_Starter_VFX_Pack_Vol2`, `MSPresets`, `Audio`, …; also `/Data/`, `/Releases/`, `Plugins/LandscapeCombinator/` ⭐ the `.gitignore` says they are RE-DOWNLOADABLE and `D:\Work\HrotUnreal\THIRD_PARTY.md` lists them (a pack asset WE changed is force-added to git) ⇒ ⭐ **the gap is convenience, not loss**: a second machine or a restore needs them, and today nothing copies them |
| ⛔ licensing | the purchased packs must **never be published** (no public remote, no shared link); a private copy for the user's own machines is fine. ⇒ an encrypted remote (`rclone crypt`) or at least a private Drive folder |
| ⛔ a secret | `Config/DefaultCrypto.ini` (the package encryption key) — ⛔ never printed, never committed; backed up only to the user's private storage (`backup.ps1` does) |
| ⚠ a LINK, not a folder | `Plugins/HrotTerrain` → `D:\Work\HROT\tools\unreal\HrotTerrain` (the IG's C++ lives in the HROT repo, on GitHub, branch `unreal-ig`) ⇒ the second machine needs the HROT checkout and the same link; ⛔ do not copy it as a folder. The `Plugins/HrotTerrain_<terrain>` folders are generated terrain data |
| regenerable, never synced | `Binaries/`, `Intermediate/`, `Saved/`, `DerivedDataCache/` (the DDC is large; rebuilt on the other machine — or consider a shared DDC as a separate question) |
| ⚠ two machines editing | `.uasset` files do not merge. ⇒ the design must say how the user avoids editing the same asset on both (git LFS locking is lockable per file; committed assets are read-only here for that reason) |

## What the design should answer (suggested; reshape as you see fit)

1. **Sync** (second machine): git for our content — a private remote for the LFS repo (where?), or a bundle / mirror over Drive — plus the untracked packs.
2. **Backup**: what is covered today (`backup.ps1`) vs the gap (the packs, `Data/`, the key), where it goes (external drive, Drive), how often, retention.
3. **The packs**: they change rarely ⇒ an archive per pack (Gemini's per-folder advice fits here), uploaded once and on change.
4. **Restore test**: a second machine (or a scratch folder) opens the project from the backup alone — the only proof a backup works.
5. ⭐ The user also asked (`2027-01-01`) whether **Perforce** (free for 5 users) would beat git + LFS — weigh it in the proposal: its editor checkout/locking and server-first sync vs an always-on server, its own backup, migrating the LFS history, two VCSs (the code stays in git). unreal-ig's lean: git + LFS with a private remote and LFS locking.
6. Cost: Drive quota for ~53 GB + history, upload time.

Lean from unreal-ig (for what it is worth): keep git+LFS as the source of truth for our content, give it a PRIVATE remote for the second machine,
and put only the untracked packs (and the key, encrypted) into Drive as per-pack archives — the Gemini "pack → sync → pull" fits the packs, not the
versioned content.

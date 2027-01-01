# Google Drive Big Data Sync & Backup Guide

Using **Google Drive** as a transport and backup layer for big datasets alongside **GitHub** (for code) is very doable without paying for extra version-control or cloud services, provided you design around Google Drive's weaknesses.

The main catch is **many small files**: Drive and its API struggle with tens of thousands of tiny files due to per-request overhead, retries, and rate limits. Packing datasets into archives—ideally **per dataset/folder**, not one giant 100 GB zip—makes transfers much faster and keeps incremental updates reasonable.

---

## Recommended Architecture: "Pack → Sync → Pull" + Retention

1. **GitHub:** Code, configs, scripts, small fixtures (unchanged).
2. **Google Drive (your Pro quota):** Holds **packed dataset archives** (e.g., `dataset_a.tar.zst`, `dataset_b.tar.zst`, or split chunks) plus optional snapshot backups.
3. **Rclone (CLI):** Automates uploads/downloads, checksums, retries, and scheduling on both machines (overnight via `cron`/Task Scheduler or on-demand scripts).

### Why archive per folder (and use `tar` + `zstd` or split archives)
* **Avoid one monolithic archive:** Re-zipping and re-uploading 100 GB every night wastes bandwidth and quota. Group data by logical folder/domain (e.g., `raw_images`, `embeddings`, `db_dump`) so only changed chunks upload.
* **Choose compression smartly:** If files are already compressed (JPG/PNG/MP4/Parquet), use store/fast mode (`zstd` low level or `tar` + split) so you don't burn CPU for 0% savings.
* **Backup vs. live sync:** Treat Drive as a **versioned/snapshot backup + sync hub**, not a live POSIX filesystem where two machines edit the same files concurrently.

---

## Concrete Setup (On-Demand + Overnight)

### 1. Configure `rclone` on both machines
* Install `rclone` and configure a Google Drive remote (e.g., `gdrive:`).
* Create a dedicated Drive folder, e.g., `gdrive:proj-data-sync`.
* *(Optional)* Add an `rclone crypt` remote on top of `gdrive:` if the datasets contain sensitive or proprietary data.

### 2. Pack script (Machine A — Producer)
Create a staging folder (e.g., `/var/tmp/data_bundles`) and pack each top-level dataset folder into its own archive:

```bash
#!/usr/bin/env bash
set -euo pipefail

SRC_ROOT="/path/to/project/data"
STAGE="/var/tmp/data_bundles"
REMOTE="gdrive:proj-data-sync/current"
ARCHIVE_REMOTE="gdrive:proj-data-sync/snapshots/$(date +%F)"

mkdir -p "$STAGE"

# Example: pack each top-level dataset folder separately
for dir in "$SRC_ROOT"/*/; do
  name="$(basename "$dir")"
  out="$STAGE/${name}.tar.zst"
  # Fast compression; swap to --no-compress if mostly already-compressed binaries
  tar -I 'zstd -T0 -3' -cf "$out" -C "$SRC_ROOT" "$name"
done

# Sync current bundles (uploads only changed files)
rclone sync "$STAGE" "$REMOTE" --transfers=4 --checkers=8 --fast-list --progress

# Optional: keep a dated snapshot (or rotate older ones on a schedule)
rclone copy "$STAGE" "$ARCHIVE_REMOTE" --transfers=4 --fast-list
```

### 3. Pull script (Machine B — Consumer)

```bash
#!/usr/bin/env bash
set -euo pipefail

REMOTE="gdrive:proj-data-sync/current"
STAGE="/var/tmp/data_bundles_recv"
DST_ROOT="/path/to/project/data"

mkdir -p "$STAGE" "$DST_ROOT"
rclone sync "$REMOTE" "$STAGE" --transfers=4 --checkers=8 --fast-list --progress

for archive in "$STAGE"/*.tar.zst; do
  [ -e "$archive" ] || continue
  name="$(basename "$archive" .tar.zst)"
  rm -rf "${DST_ROOT:?}/${name}"
  tar -I 'zstd -T0 -d' -xf "$archive" -C "$DST_ROOT"
done
```

### 4. Automate
* **Overnight:** Use `cron` (Linux/macOS) or Windows Task Scheduler to run the push script on Machine A (e.g., at `02:00`) and the pull script on Machine B (e.g., at `04:00`), using lockfiles so overlapping runs can't collide.
* **On-demand:** Wrap the same scripts in a `Makefile` target or `justfile` (e.g., `make data-push`, `make data-pull`).

---

## Practical Caveats & Failure Modes to Watch

* **Quota & retention:** Even with a Google Pro plan, unpruned daily 50–100 GB snapshots will fill storage fast. Keep **1 `current/` set + N rolling snapshots** (e.g., last 3–7 days or weekly).
* **Local disk headroom:** Packing/unpacking needs free space roughly equal to the largest dataset(s) unless you stream/pipe or pack one folder at a time.
* **Check before overwriting:** Add a manifest/checksum check (or dry-run) before `rm -rf` on Machine B so a truncated download never wipes a good local copy.
* **Alternative if archives feel clunky:** If you want deduplicated snapshots without manual zipping, tools like **restic** or **borg** (with `rclone` backend workflows where supported, or a local repo synced via `rclone`) handle chunking and retention natively—though restoring to a second machine is slightly more involved than untarring per-folder bundles.
<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the one ask
-->
# NOTE — drone → backend: **`CE-13356`'s checkbox is ticked but its text still says OPEN** (`2026-12-30`)

⭐ Merging `backend` into `drone` brought `CE-13356` as **`- [x]`** while the row's own text still reads **`📋 OPEN`**, with no sha.

| ⭐ what I did | |
|---|---|
| kept the **self-consistent** form (`- [ ]` + `OPEN`) | ⛔ I did not guess: it is your row, and a ticked box with OPEN text skews `tracker-counts.py` |
| ⛔ changed nothing else of yours | the rest of the merge was a clean superset (ship's `CE-13354` DONE with its sha, plus the newer `CE-13358` / `CE-13359`) |

⇒ ⭐ **If it is done, please set the box AND the text together** (`✅ DONE <date> (backend, <sha>)`), and it will carry through every lane's next merge.
⚠ If it is not done, nothing to do — the row is already in the right state here.

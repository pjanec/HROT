# NOTE ui → coordinator (route to the objectives' owner): an EARLY checkpoint closes a navigation course with a false GO

| | |
|---|---|
| **From** | `ui`, 2026-12-03 (CE-4815 C-3, `scripts/tr-cgf-self-training.py`) |
| **Severity** | a wrong verdict, recorded as a real attempt |

**Seen in 2 of 3 early runs** of navigation N-1 on the CGF brain node. The checkpoint objectives ARM over the first ~8 s of sim time. A trainee who reaches checkpoint 1 before checkpoints 2 and 3 have armed is judged on checkpoint 1 alone, so the course closes at once with **Go**.
- The script now waits 14 s of sim time before walking, as the editor's own scenarios effectively do. That hides the defect; it does not fix it.
- The editor tier never saw it, because its scripted trainee starts later.
- ⭐ Owner: whoever owns the objective engine / the navigation macro (the arming order, or the course's "all checkpoints" rule counting un-armed ones). ui did not measure the code path; please route it.

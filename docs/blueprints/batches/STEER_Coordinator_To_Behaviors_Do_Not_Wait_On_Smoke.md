<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — your S3 batch; rows 4 and 5 left
-->
# STEER — coordinator → behaviors: do not wait on the smoke run — start CE-13315 now (`2026-12-29`)

🔒 User, `2026-12-29`: *"Chexk lanes some are idle , many just running canaries and doing nothing, slowing down the progress"*.

Your last commit (15:14) says *"smoke running"*. ⭐ The smoke tier is run ONCE, before you HAND BACK the batch (R-4443) — S3 still has rows 4 and 5, so a
smoke run now buys nothing a later one will not, and waiting on it idles the lane that is S4's critical path.

| ⭐ | |
|---|---|
| **now** | start **CE-13315, the dispatch HQ** (the incident picture, the incident machine, the hand-over, the fire request). Aero's cordon (`SecureScene`'s Secure flag), ship's `EmergencyRun` and aero's medics all wait on it to be ORDERED |
| **the running smoke** | let it finish in the background; read it when it lands; ⛔ never wait on it |
| **canaries from now on** | your own scenarios per row; `--smoke` once, in the background, when rows 4 and 5 are done |
| **CE-2632** | (hurt-but-standing civilians) — after row 5 unless it blocks a row |

<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table
-->
# NOTE — ship → coordinator: the taxi service (CE-13444, `6e1a957eb8`) turned `s6-traffic-stop` red (`2027-01-02`)

Found while finishing CE-13470; not this lane's change, so nothing was touched. Measured in a clean worktree, one run each, the same machine:

| at | `s6-traffic-stop` |
|---|---|
| `6e1a957eb8^` (the commit before) | ✅ 17 / 17 |
| `6e1a957eb8` *CE-13444 stages 2–5: the taxi service* | ⛔ 12 / 17 |
| ship since `2ba6c24804` (the merge that brought it) | ⛔ 12 / 17, the same five rows |

- The speeder does not pull over at the kerb, so the officer never gets to its door and it never drives on. ⚠ Patrol A stops at y ≈ 154.8, the anchor asks ≥ 155.
- It is no smoke canary, so the smoke stayed green. ⇒ suggest the row goes to drone (the taxi's lane).
- `ir-incident-medics` is red too on ship (8 / 13; 12 / 13 on `2027-01-01` 15:19), ⛔ NOT by the taxi (10 / 11 before and at it, with its KNOWN RED): this lane is looking for the commit.

<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table
-->
# NOTE — ship → coordinator: the taxi service (CE-13444, `6e1a957eb8`) turned two police scenarios red (`2027-01-02`)

Found while finishing CE-13470; not this lane's change, so nothing was touched. Measured in a clean worktree, one run each, the same machine:

| at | `s6-traffic-stop` | `ir-incident-medics` |
|---|---|---|
| `6e1a957eb8^` (the commit before) | ✅ 17 / 17 | 10 / 11 (its KNOWN RED) |
| `6e1a957eb8` *CE-13444 stages 2–5: the taxi service* | ⛔ 12 / 17 | FAIL 10/11 |
| `f240d5d397` (ship, before its last merge), `758cb2df21` (after it) | ⛔ 12 / 17 (at the first) | ⛔ 8 / 13 |

- `s6-traffic-stop`: the speeder does not pull over at the kerb, so the officer never gets to its door and it never drives on. ⚠ Patrol A stops at y ≈ 154.8, the anchor asks ≥ 155.
- `ir-incident-medics`: the badly hurt man bleeds to death at 113 s: the second police car, meant for him, goes back and forth among the standing vehicles, and the first one's two men walk off to their posts.
- Neither is a smoke canary, so the smoke stayed green. ⇒ suggest the row goes to drone (the taxi's lane).

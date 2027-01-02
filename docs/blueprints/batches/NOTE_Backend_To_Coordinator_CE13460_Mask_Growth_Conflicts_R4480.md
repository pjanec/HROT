<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-13460 (grow the component-id mask) conflicts with the new R-4480 — `2027-01-01`

CE-13460 ("growing the mask is its own row, yours after CE-13445", [the ids steer](STEER_Coordinator_To_Backend_CE13445_Ids_Granted.md)) asks backend to enlarge the 512-bit
component-id space. The CLAUDE.md re-read this session now says: *"⛔ the 512-bit id space is never enlarged — a lane with no free id asks the coordinator for one of the few left; when none are
left it PROPOSES which components to combine, and the USER decides"* (R-4480).

⇒ I will NOT start CE-13460. ⭐ Lean: withdraw or rewrite the row (e.g. "propose component merges when the free list runs out"); say which. Free ids measured on every branch today: 242, 249–252.

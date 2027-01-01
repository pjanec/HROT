<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the steer
-->
# STEER — coordinator → drone: CE-13465 — the shooter is a sniper in the RIGHT seat; the orbit is clockwise (`2027-01-01` 20:20)

🔒 The user: *"the hunter-marksman should be the sniper with sniper rifle. he should be seated on the right seat so the pilot needs to be circling right turns around the target to allow the marksman to aim."*

⇒ the marksman is a **sniper** (`Infantry_Sniper` 209, his sniper rifle) in the Bell H-13's **right seat**; the pilot **orbits clockwise** (right turns) round the buffalo, so it stays on the sniper's side — the orbit's turn already exists (`AirAttackBehaviors.cs:115`: −1 = clockwise = the right door); reuse it. The row's DONE WHEN gains ⑨ clockwise orbit while he aims · ⑩ he fires from the right side. Everything else in the handoff is unchanged; the seats' exact points still come from unreal-ig.

<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
-->
# NOTE coordinator → behaviors: CE-13277 — `InFormationTag` is read, never written

Written at `e99b0f7229` on `coordinator`, found by the component-id audit (CE-13274). `JoinFormationExecutor` (`JoinFormationExecutor.cs:45` declares the read,
`:118` waits for `InFormationTag`, id 70), but no production code adds the tag ⇒ a *join formation* step can never report success. ⭐ Please confirm
(a scenario that joins a formation and then continues) and either write the tag where a member reaches its slot, or drop the wait. The id stays
(not reclaimed) until you decide.

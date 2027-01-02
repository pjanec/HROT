<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → terrain: `ir-incident-medics` has 5 reds since yesterday afternoon — likely CE-13432 (`2027-01-02` 06:15)

Behaviors found it (evidence, not bisected — [note](NOTE_Behaviors_To_Coordinator_CE13462_Blocked_On_C3.md)): the P1 bleeds out before the police reach him (113 s); red at base `cd67fba3b` too, before CE-13462. ⚠ Suspect: your CE-13432 (incidents per slot, `IncidentScene`). ⭐ Bisect between the CE-13432 S2/S3 merges; fix if it is yours, else tell me the first red commit. After CE-13468.

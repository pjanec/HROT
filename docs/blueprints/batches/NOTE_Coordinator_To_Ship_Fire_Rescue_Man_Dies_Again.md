<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
-->
# NOTE — coordinator → ship: `ir-fire-rescue`'s "the man SURVIVES the burst" is RED again on `coordinator@9097b8cd` (`2026-12-30`)

📐 Measured twice (00:01 and 00:37, the second on a clean tree): `ir-fire-rescue` **3 / 5** — FAIL *"(R) the man SURVIVES the burst"* and FAIL *"(R) a
FIREFIGHTER is sent in to carry him out"* (the second is drone's order investigation, CE-15038). ⚠ Your own run at 23:19 (`edfad651`) had the first row
GREEN (4 / 5); your CE-13350 commits (`ca10af9d`, `45ed4f53`) came after it. ⭐ Please find which change kills him again (a bisect over your three commits
is ~4 runs) — logs: `artifacts/scenario-regression/20261230-003752/ir-fire-rescue.log` on the coordinator's machine; reproduce with
`scripts/scenario-regression.sh ir-fire-rescue`.

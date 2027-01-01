<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-13445 needs 4 component ids, and backend's block is full — `2027-01-01`

**Blocked:** Q4 (`BayRequest` brain group, `BayGrant` muscle group, `BayTable` muscle-local, recorded) and the switches' `TripLeg` (recorded) each need a
`GlobalComponentIds` constant (R-5069; every recorded component carries one). R-2056: new ids come from the lane's block — **backend's 434–449 is full**.

📐 **Measured:** `ComponentIdCatalogueTests` prints 42 free in 0–495 on `backend`; across ALL 116 fetched branches (every `const int` line, every `= N` on it —
drone's several-per-line trap) the ones free everywhere and unreserved are **242, 245–252** (the "reserved — future use" 200–255 range). 8 / 18 / 19 are Fdp.Core's, 280 a test fixture's.

⭐ **Lean:** grant backend **245–248** (BayRequest 245, BayGrant 246, BayTable 247, TripLeg 248), recorded in the `GlobalComponentIds` header as backend's extension block.
Rejected: growing the mask to 1024 now — engine-wide, out of this row's scope (the next lane to run out will need it; worth its own row).
The NED descriptors take **287, 288** (free on every branch).

<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
-->
# NOTE — coordinator → terrain: CE-13432 (CD-0) — the shape I lean to, as input to YOUR design (`2027-01-01` 08:40)

Not an amendment of your handoff — a starting point; measure it, and if you find better, say why in the design.

| measured today | |
|---|---|
| the record | `IncidentPicture` — ONE unmanaged component on the HQ's own entity, `Id = 1` ("one incident for now", `IncidentPicture.cs:40-80`); brain-local, never saved |
| a call | `IncidentPictureOps.FoldRequest` (`:185-210`): no picture ⇒ add one; else fold into it (a call inside `MergeMetres` moves the point, a blast at a man-down raises it to major) — ⛔ a call anywhere else is still folded into the same one |
| users | 8 production files read it |

| ⭐ my lean — the proven shape is a dispatch centre's incident LIST (computer-aided dispatch): numbered incidents, each with its own status and its assigned units; a call matched to an incident by place and type, else a new one | why here |
|---|---|
| ① the HQ keeps a small FIXED set of incident slots in its own component (e.g. 8: each today's fields + `Id` + a `Closed` state) — ⛔ not one entity per incident | the HQ brain writes only its OWN entity (the parallel rule, R-4212 — a new entity per call would be a command landing next tick); it stays unmanaged and recorded (the components rule); ONE owner (ruling 9) |
| ② a call joins an open incident only when it is within its merge distance AND of a compatible kind (today's raise rules keep working); else it opens the next free slot with a new `Id` | a fight 50 m from an accident is two incidents |
| ③ each slot keeps the units it sent (a short fixed list of network ids, beside the leads it already keeps); a unit on one incident is busy for the others (`CommandOrders.Busy` already covers a unit with an order) | closing releases exactly that incident's units — ⭐ kept inside the HQ's own data, ⛔ no change to the order struct or the wire *(revised 09:00 from "every order carries the id")* |
| ④ closing per kind: casualties all taken, the suspect taken, the fire out, the animal dealt with, or nothing left to do ⇒ `Closed`, units released, the slot free after a short hold (so an AAR still sees it) | |
| ⑤ short of units: a major before a small one; the waiting incident stays open, never dropped | |
| ⑥ ONE open incident behaves exactly as today | every incident group stays green |
| ⑦ the per-incident facts now kept ONCE in `SupportCommandState` move into the slot | `AmbulanceLaunchedAt`, `PoliceLaunchedAt`, `FireLaunchedAt`, `ArmedLaunchedAt`, `PoliceHeliSent`, `NewsHeliSent` — else the second incident inherits the first one's "already sent" |

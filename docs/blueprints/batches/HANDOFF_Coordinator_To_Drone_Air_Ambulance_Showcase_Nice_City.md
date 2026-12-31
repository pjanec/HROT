<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — the features shown
-->
# HANDOFF — coordinator → drone: a showcase in the nice city — CE-13426 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13418**. 🔒 User: *"sure there could be no true showcase without nice city; same with other incidents/city-life"* (R-4477, extends R-4472).

| row | what |
|---|---|
| **CE-13426** | INCIDENT SHOWCASE IN THE NICE CITY — THE AIR AMBULANCE AT NIGHT: `lc-showcase-air-ambulance` (from `ir-air-ambulance` + `ir-searchlight`: the helicopter lands at a landing site in the town, the stretcher team loads the casualty, the police helicopter's searchlight on the scene); on `demo-city-green`, the SAME story as the feature test, no new behaviour (a defect it shows ⇒ fix it or report it), its own `checks.json` realism rows + golden + preview; R-4472 / R-4477. Done: `scripts/scenario-regression.sh <showcase>` passes; the feature row in `docs/CAPABILITIES.md` names it. |

⭐ The model: the seven showcases already on `demo-city-green` (`lc-showcase-street-robbery`, `-traffic-stop`, `-window-rescue` …) — same shape. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.

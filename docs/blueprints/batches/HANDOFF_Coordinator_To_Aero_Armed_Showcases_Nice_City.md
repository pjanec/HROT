<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — the features shown
-->
# HANDOFF — coordinator → aero: a showcase in the nice city — CE-13422 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13419**. 🔒 User: *"sure there could be no true showcase without nice city; same with other incidents/city-life"* (R-4477, extends R-4472).

| row | what |
|---|---|
| **CE-13422** | S6 SHOWCASES IN THE NICE CITY — THE ARMED ONES: `lc-showcase-armed-response` (from `s6-armed-response`: four gangsters attack two guards and hold a street; calls, a patrol rings it from a distance, the armed response team goes in by halves under the police ROE; who falls is an outcome, not judged), `lc-showcase-carjacking` (from `s6-carjacking`), `lc-showcase-weapon-in-view` (from `s6-weapon-in-view` + `s6-gunman-drops-his-pistol`); on `demo-city-green`, the SAME story as the feature test, no new behaviour (a defect it shows ⇒ fix it or report it), its own `checks.json` realism rows + golden + preview; R-4472 / R-4477. Done: `scripts/scenario-regression.sh <showcase>` passes; the feature row in `docs/CAPABILITIES.md` names it. |

⭐ The model: the seven showcases already on `demo-city-green` (`lc-showcase-street-robbery`, `-traffic-stop`, `-window-rescue` …) — same shape. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.

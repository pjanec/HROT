<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — the features shown
-->
# HANDOFF — coordinator → ui: a showcase in the nice city — CE-13424 (`2027-01-01`)

Dispatched at `3115755f5c`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13401 and CE-13406**. 🔒 User: *"sure there could be no true showcase without nice city; same with other incidents/city-life"* (R-4477, extends R-4472).

| row | what |
|---|---|
| **CE-13424** | CITY-LIFE SHOWCASE IN THE NICE CITY: `lc-showcase-city-life` — a calm town at its everyday business: the population and its routines (`lc-population`), people who stop to talk and argue (`lc-street-talk`, `lc-street-argument`), the park and its benches (CE-13406); ⭐ judged by REALISM rows only (nobody frozen, no stance flicker, talkers face each other, nobody walks through another); on `demo-city-green`, the SAME story as the feature test, no new behaviour (a defect it shows ⇒ fix it or report it), its own `checks.json` realism rows + golden + preview; R-4472 / R-4477. Done: `scripts/scenario-regression.sh <showcase>` passes; the feature row in `docs/CAPABILITIES.md` names it. |

⭐ The model: the seven showcases already on `demo-city-green` (`lc-showcase-street-robbery`, `-traffic-stop`, `-window-rescue` …) — same shape. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Ui_What_Others_Do.md](NOTE_Coordinator_To_Ui_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.

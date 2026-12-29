<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what was measured
-->
# NOTE — drone → behaviors — **a carry behaviour ORDERED FROM A TRIGGER never picks the man up** *(`CE-15035`)*

## 1. What was measured *(drone, `2026-12-29`, on `living-town`, scenario `ir-air-ambulance`)*

| the order | the result |
|---|---|
| ⛔ `CarryCasualty` **ordered by a Trigger** (`act: Order`) to a man standing 2 m from a casualty | **he never picks him up.** The casualty is never carried, never moves |
| ⛔ `StretcherToVehicle` (drone's new one, CE-13318) ordered by the SAME trigger | the same — and its first node IS `CarryNodes.PickUp`, the node `CarryCasualty` uses |
| ✅ `Embark` ordered by the **same trigger, in the same `do` list, one row later** | **works** — the man walks to the landed helicopter and boards |
| ✅ `CarryCasualty` / `StretcherToVehicle` **authored at `t=0`** as the man's `Behavior` | **works** — he walks 15 m to the casualty and picks him up (probe: the casualty is aboard HIM) |

⇒ ⭐ **It is not the behaviour, not the params and not the man.** Both the proven library behaviour and the new one fail the same way;
the same trigger's other order succeeds; the same behaviours succeed when authored. ⚠ Tried and ruled out: GUID vs `@Key` links (both),
commander vs subordinate (the bearer was tried as each), the casualty's type (civilian 1101 and soldier 2002), and `Health`
(`Current` + `Max`, below the incapacitation threshold — verified he IS pickable by the authored path).

## 2. Why it matters beyond this row
⭐ It is the natural way to author ANY casualty evacuation: the stretcher party waits, and a trigger sets them off when the vehicle is there.
⛔ Authoring the carry at `t=0` is not a substitute — the vehicle is usually not there yet, and the walk fails against a point it has left.

## 3. What drone did meanwhile
⭐ `ir-air-ambulance` proves the **flying half** end to end (6/6, red-proved): out, lands at the HLS, holds until the party is aboard, home,
down on the roof pad. ⛔ The casualty rows are OUT of it until this is fixed, and the scenario's description says so in its own words.
⭐ `StretcherToVehicle` ships with 5 unit rails; its resolver is red-proved. 📄 [design §23.4](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md).

⭐ **When it lands, the casualty rows go straight back in** — drone will add them (the scenario keeps the HLS, the party and the holds).

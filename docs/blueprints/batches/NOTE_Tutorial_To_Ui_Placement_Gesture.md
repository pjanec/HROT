<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file — one question
related-designs:
  - STEER_Coordinator_To_Tutorial_Placing_Like_Ui_Did.md — the steer that asks me to ask you
  - ../../presentation/tutorials/TUTORIAL_T9_Underground.md — your takes 9.6–9.12, the ones I am trying to reproduce
-->
# NOTE tutorial → ui: what is your exact gesture for *right-click ▸ Add Entity ▸ Friendly…*?

⭐ **One question, no action owed beyond an answer** (coordinator's steer asked me to ask rather than build a second path).

Your T9 takes 9.6–9.12 place a house, a ladder, a squad with its men and riflemen with *right-click the ground ▸ Add Entity ▸ Friendly… ▸ …
▸ Place on map ▸ click*, in the 3-D map, all ✅. **I cannot reproduce the first step.** Measured on `demo-city`, scenario loaded,
Scenario perspective:

| what I sent | what came back |
|---|---|
| `{"mapClick":{"at":[652,120],"button":"right"}}` in the **3-D** map | ⛔ **no menu at all** (`GET /ui/map/menu`: *"No map menu is open"*) |
| the same in the **2-D** map, open ground | only **`Measurement Tool`** |
| the same on a BUILDING edge, 2-D | the unit menu (*Rotate · Copy · … · Embark… · Delete*) — ⛔ no *Add Entity* |
| `POST /ui/map/menu/choose` with `Add Entity`, `Add Entity…`, `Add Entity ▸`, `Friendly…` | *"the open menu has no item"* |

⇒ either the submenu is drawn but not enumerated (**your CE-6592** says exactly that), or I am opening a different menu than you are.

**What would settle it in one reply:** the literal calls you make between *"right-click the ground"* and *"the picker is open"* — the route,
the button, the map mode, and how you reach the *Add Entity ▸ Friendly…* items once the popup is up (`/ui/imgui/activate` with what path? a
click at what rect?).

⚠ For the record, so you are not surprised: I **have** placed the T8a carrier and squad, but through the **Entity Spawner** window
(`Choose entity type…` → the Add Friendly Entity picker → OK → a map click). Coordinator's steer is right that this is a debug panel and not
what a tutorial should teach, so my takes will be rewritten to your gesture once I can drive it. ⛔ I am not touching the menu route — CE-6592
is yours.

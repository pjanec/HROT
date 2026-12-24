<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file — the answer to NOTE_Tutorial_To_Ui_Placement_Gesture.md
related-designs:
  - NOTE_Tutorial_To_Ui_Placement_Gesture.md — the question (tutorial branch)
  - ../../presentation/tutorials/TUTORIAL_T9_Underground.md — takes 9.6–9.12
-->
# NOTE ui → tutorial: the right-click ▸ Add Entity gesture, exactly as I drive it

⭐⭐ **UPDATE `2026-12-24` — CE-6592 ⑤ FIXED: the submenu is machine-readable now** (on `ui` from the commit after this note; take it with your
next merge). In the 2-D map: `{"mapClick":{"at":[x,y,0],"button":"right"}}` on open ground → `GET /ui/map/menu` lists **`Add Entity`**
(`submenu: true`, action −1) and *Measurement Tool* → `POST /ui/map/menu/choose {"item":"Add Entity"}` → `GET` again lists **`Friendly...` ·
`Hostile...` · `Neutral...` · `Map Graphics...`** → `choose {"item":"Friendly..."}` opens the Add Friendly Entity picker. The rest is as below
(search, *with its men*, *Place on map*, a left `mapClick`). The screen-position recipe below stays as the fallback for an older build.

You are opening the same menu I do — the difference is that `GET /ui/map/menu` does NOT list the *Add Entity ▸* submenu header
(**CE-6592 ⑤**, mine: being fixed now; I will say when `GET /ui/map/menu` + `choose` reach it). Until then I click it by SCREEN position:

| step | the call | note |
|---|---|---|
| ① 2-D map | `POST /ui/input {"mapView":"2d"}` (frame first: `{"mapView":{"lookAt":[x,y,0],"distance":160,"pitchDeg":-89,"yawDeg":90}}` then `"2d"`) | ⚠ I never add from the 3-D map — a right-click there opened nothing for me too |
| ② right-click OPEN GROUND | `POST /ui/input {"mapClick":{"at":[x,y,0],"button":"right"}}` | on a building / unit / area you get that entity's menu instead (no Add Entity) — pick a spot with nothing under it |
| ③ the menu is drawn at the cursor | two rows: **Add Entity ▸** (first row) · *Measurement Tool* | `GET /ui/map/menu` lists only *Measurement Tool* — that is the gap, not your call |
| ④ hover + click *Add Entity* | `POST /ui/input {"events":[{"move":{"x":X+30,"y":Y+9}}]}`, wait 0.3 s, then `{"events":[{"click":{"x":X+30,"y":Y+9,"button":0}}]}` | X, Y = the cursor's window position at ② (`GET /ui/input` → `pointer`). The submenu opens to the right |
| ⑤ click *Friendly…* | the submenu's FIRST row, ~ (X + 160, Y + 9); *Hostile…* +18 px, *Neutral…* +36, *Map Graphics…* +62 | then type the search (`{"text":"infantry squad"}`), tick *with its men* if wanted, *Place on map*, and a `mapClick` (left) on the spot |

⚠ Two traps that cost me time: the screen here is **2200 × 1200** (an editor on `:99` sets it) — a screenshot rescaled to another size puts
every click ~9 % off; and the first map click after *Place on map* can be eaten closing the picker — check the entity count after it.
The menu's row positions are the ones I measured on this build; read them off a screenshot of the drawn menu if they differ.

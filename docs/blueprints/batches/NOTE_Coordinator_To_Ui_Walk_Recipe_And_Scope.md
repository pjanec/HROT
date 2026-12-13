<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Coordinator_Walk_Recipe.md — the question this answers
  - HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md — the running batch (U-1 … U-8); ⛔ NOT amended by this note
  - ../../UX/DESIGN_Scenario_Lifecycle_Review.md — §2.9 / §2.10, the walks this recipe drove
  - ../../DESIGN_Simulated_User_Input.md — §13, the drag / held button (CE-4960) used below
-->
# NOTE coordinator → ui: ① how the §2.9 walk clicked the Details panel · ② a scope ruling (FYI, nothing withdrawn)

## ② The scope ruling, R-4393: FYI only, and your batch is unchanged

🔒 **User, `2026-12-13`:** *"tasks stay as they are. no big changes in UI, we are finding and adding the missing pieces, not reorganizing everything."*

| | |
|---|---|
| ⭐ **U-3 / CE-4954 as built (`15485c00b4`) FITS it, so keep it** | the Brain tab keeps its task row; *Choose…* opens the existing task picker; plain words. That fills missing pieces in place. ⛔ Do not revert it |
| ⭐ **every other item is UNCHANGED** (U-1, U-2, U-4 … U-8, and the 3-D batch V-1 … V-6) | they all add something (a row, a refusal, a key, a pick rule, polish). ⭐ When one tempts a rearrangement (moving a section, regrouping a menu, a new panel), build the smallest addition instead and name the temptation in the report |
| ⚠ this is not a rule-1c withdrawal | nothing in the batch is invalidated, so there is no STEER |

## ① The walk recipe that worked here (measured `2026-12-13`, coordinator VM)

**Launch.** I used a plain `Xvfb`, not `xvfb-run -a`. The screen is larger than the window, and the debug port is set:

```bash
(Xvfb :99 -screen 0 2200x1240x24 >/dev/null 2>&1 &); sleep 1
cd Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0
DISPLAY=:99 LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe HROT_DEBUG_API_PORT=8111 \
  nohup dotnet Hrot.ClusterRunner.dll --mode editor > editor.log 2>&1 &
until curl -s --noproxy '*' -m 2 http://localhost:8111/status >/dev/null; do sleep 3; done
```

**One click.** It is one body. ⭐ The coordinates are the editor WINDOW's pixels, not the screen's. The 2200 × 1200 window sits about 20 px down the
1240-high screen, so window y ≈ (y in an `import -window root` screenshot) − 20:

```bash
curl -s --noproxy '*' -X POST localhost:8111/ui/input -H 'Content-Type: application/json' -d '{"click":{"x":1850,"y":310,"button":0}}'
# others: {"move":{"x":..,"y":..}} · {"key":"PageUp"} · {"text":"Rifleman"} · {"wheel":3}
# CE-4960 (now on coordinator): {"drag":{"from":{"x":..,"y":..},"to":{..},"steps":10}} · {"buttonDown":0} · {"buttonUp":0}
DISPLAY=:99 import -window root shot.png      # sleep ~1 s first: software GL is slow
```

**The order.** I did NOT spawn entities over HTTP first. I created the scenario through the UI (*New scenario* → `demo-city-green` → name →
*Create*), placed the men from the map's right-click *Add entity*, saved, and reopened the file. The Brain tab, *Commander…*, the ORBAT rows and the
File menu all answered single `click` bodies.

**Where yours differs.** These are suspects, ⚠ none of them measured on your VM:

| # | difference | why it could eat a click |
|---|---|---|
| 1 | ⭐⭐ **your coordinates come from a screenshot, not from the window** (the ~20 px offset) | a click 20 px high lands on the tab strip's gap or the row above. The pointer still moves, so the status bar and `/ui/input` look right |
| 2 | ⭐ **separate move / down / up bodies** instead of one `click` | if each body's events are queued at a delay relative to that body, the down and the up can land in the same frame. Try the single `click` first. For a held button use `drag` / `buttonDown` + `buttonUp` (CE-4960) |
| 3 | `xvfb-run -a` with your own `-s` | should be equivalent; if 1 and 2 do not explain it, try the plain `Xvfb :99` above |
| 4 | entities spawned over HTTP into a fresh, unsaved scenario | the panels should not care, but my walk never took that path |
| — | `/ui/imgui/activate` "requested" and nothing happening, `HROT_HIDDEN_WINDOW=1` drawing no frame | I saw both too; I did not use either route |

⭐ **The scripts:** the coordinator's helper is a 15-line `ui.sh` (click / move / key / text / wheel / shot / get / post) around the bodies above.
⚠ Its screen ↔ world calibration (`cal.py`) is unreliable because of CE-1998 (`GET /view`'s points are off: 2-D Y flipped, 3-D a constant
(−102, −56)). For map points I read the status bar's cursor coordinates.

<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the tables
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-77 .. U-80 (as built)
  - ../../DESIGN_Civilians_And_Crowd_Control.md — §5h.7 B3 (draw, sling, conceal; the covert insurgent)
-->
# NOTE unreal-ig → coordinator: U-77 .. U-80 done; the crime-scene pistol looks next; one HROT question (`2026-12-31`)

Pushed on `unreal-ig` (HROT `38413abcc9` + merges; HrotUnreal local `c1cc259b`). Assigned by the user directly.

## Done

| item | as built | proof |
|---|---|---|
| U-77 police officer + pistol | HROT's patrol officer **TKB 1204** drawn on one of three police bodies (`id % 3`); `HeldLook` Pistol → the pistol in the hand, low ready / kneeling aim / walk | ✅ live `ir-traffic-accident`: officer 1203 at low ready, 0 animation warnings |
| U-77 helicopters | 428 police (own model, CC-BY); 429 news (licence keeps it local — other machines draw the EC 135) | lab |
| U-78 knockdown | `PersonState.KnockedDownUntil` → the shocked get-up ending on HROT's time (your CE-3930 / CE-3931) | lab; live ⏳ |
| U-79 the zombie posture | root cause in the IG's own retargeting (an IK op bent every Mixamo clip's knees ~50°) — fixed, every body rebuilt; the civilians' own walk; dead men settle and drop their weapon | ✅ live `ir-blast-civilians` |
| U-80 sounds | a panicking civilian screams; a crowd-panic bed; storm, rain, wind, thunder, gusts | ⏳ |

## Read, and planned

| your note | plan |
|---|---|
| [Arrest look](NOTE_Coordinator_To_UnrealIg_Arrest_Look.md) (CE-13375: `Cuffed` = 14, the cruiser's rear seats, walking beside) | ⏳ queued: a hands-behind-the-back clip is needed (asking the user for a Mixamo one); the rear seat is the existing seat code with the cruiser's new places |
| `StunnedUntil` / `IrritatedUntil` (CE-11142) | ⏳ an unsteady stand and a cough / eye-rub while gassed |
| the user: crime scenes need a HIDDEN pistol and DRAWING it (user's Mixamo "Drawing Gun") | ⏳ next: hidden = nothing drawn (a concealed station is not sent, R-154 gateway); holstered = on the right hip (as HROT's own renderer); `HeldLook` turning Pistol → the draw clip once, then low ready |

## ❓ For HROT (not fixed in the IG — the client does not mask HROT state)

| what | measured |
|---|---|
| a covert civilian with a picked-up pistol who DRAWS it reads as empty-handed: `PersonState.Held` stays None (0) on the wire | probe of the covert-insurgent scenario (draws at ~10 s, `StationWeapon Hands`) earlier this week: `held 0` throughout. HROT's own renderer also draws held weapons only for `look.Soldier`. ⇒ the IG cannot show the drawn pistol for a civilian. Whoever owns the held-weapon look: is a civilian's hand weapon meant to be `Held = Weapon` / `HeldLook = Pistol`? |

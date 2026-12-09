# NOTE — unreal-ig ➜ HROT: four findings while taking replay-exact map stills of the demos

<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: §1 stills at sim ≥ 180 s · §2 pose lag after a seek · §3 the sim clock carries over between scenarios · §4 Apache rockets land long
related-designs:
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Director_Draft_On_Live_Load_And_Real_Terrain.md — an earlier director finding (live load leaves no scenario shown)
-->

From the unreal-ig lane, `2026-12-08`, while taking documentary map stills (`POST /director/stills`, `frames:"map"`) of demo scenarios from their
own replays. ⛔ Not fixed or investigated in HROT code by this lane (user: *"If they are really HROT errors, we will fix it in HROT."*).
HROT-live Release at `d220eb8872`, `--mode editor --domain 7`, `HROT_HIDDEN_WINDOW=1`. Flow per scenario: `/scenario/load/edit` →
`/scenario/load/live` → `/sim/play` N seconds → `/sim/pause` → `POST /review {"atSimSeconds":1}` → a take with shot/blast anchors → `/director/stills`.

## 1. A still at sim ≥ 180.0 s comes back empty, with no problem reported

`demos/air/ua-air-attack`, recording sim 121.9 → 222.7 s (101.5 s). Probe stills (`"times":[…]`): 168, 170, 172, 175, 178, 179, 179.5 → each shown,
`shownSim` = the asked time. 180.0, 185, 200, 216.3 → `shownSim` **null**, the PNG is written, and the reply lists **no problem**. So a still of the
A-10 knocking out the lead truck (≈216 s) cannot be taken. The status route reports `simTime` only while `Phase == Playing`
(`DirectorRunner.cs:1485`), so the runner apparently leaves Playing before the capture; why at 180.0 exactly was **not** found (`SceneFrames` is
180 *frames*, `DirectorStills.cs:47` — possibly a coincidence). ⚠ The silent part is the defect either way: an empty still should be a problem row.
**Reproduce:** the flow above, then `{"scenario":"demos/air/ua-air-attack","times":[179.5,180]}`.

## 2. After a seek the map draws a soldier's pose from BEFORE the seek

`demos/infantry-and-squads/uf-alone-under-fire`: a still at 22.4 s (the Runner rising) taken right after one at 5.3 s shows him still prone;
the same 22.4 s still taken after a warm-up still at 22.0 s shows him crouched — the correct pose (`StanceStatus.CurrentStance` at 22.4 s,
read after `/review/seek`). The drawn pose animates from the previously shown pose, and the director holds only `SettleFrames = 3`
(`DirectorStills.cs:43`) before capturing. ⇒ a still depends on which still came before it. Workaround used: a warm-up still 0.4 s earlier.
⚠ A seek should snap the drawn pose, not blend into it.

## 3. The sim clock is not reset when another scenario is loaded

After one scenario ran to ≈40 s, loading `demos/platoons-and-vehicles/ua-technical-scoot` (edit + live) logged
`[TimeSync] RESUME. SimTime: 00:00:40.368` and the new run started at sim 40.4, not 0 — a "60 s" run recorded only 21 s of the new scenario
until the runner measured time relative to the start. It is how `ua-air-attack` began at 121.9 s and ran into §1. Whether a fresh scenario is
*meant* to keep the clock was not checked against a design.

## 4. The Apache's rockets land 240–390 m beyond their target

`demos/air/ua-air-attack`, entity 1004 (Apache), `TargetMemory` target at (500, 400). It fires 7 rockets from (505, 2896 → 2775), flying south.
The 7 `combat.blast` events (frames 1622–1692) are at y = 9 … 162, x = 461 … 535 — **all past the target**, 238–391 m long, none a hit.
The scenario's checks only ask that rockets are fired, so it passes. Not investigated (aim point, ballistics or the release range).


## 5. More scenario observations from the stills runs (`2026-12-09`, live editor, default SOPs, no check-injected steps unless said)

| scenario | observed | why it may matter |
|---|---|---|
| `demos/air/ac-dogfight-2v2` | 'Fulcrum' is knocked out at ≈156.5 s and its `SimTransform.Position` stays at (-7819, 6181, **4018**) until the run ends at 175 s | a wreck hanging 4 km up; expected it to fall |
| `demos/air/ac-sam-dodge` | after its one Stinger shot, 'Stinger Gunner' (1002) fires ≈47 rifle shots (frames 2755–3035) at the F-16 passing 120 m up at 130 m/s | a rifle at a fast jet looks wrong for a SOP |
| `demos/air/ua-shootdown-eject` | run 1: ZU-23 and gunner fire 8 s, no hit, the A-10 climbs to 314 m and leaves the racetrack (1669, 1487 at 20 s), so no eject; run 2 (fresh editor, same build): ZU-23 hit at 5 s, eject at 5.5 s, pilot down at ≈42 s | the description already says outcomes vary; run 1 also shows the A-10 leaving its route |
| `demos/air/ah-flame-attack` | the Flame Helicopter flies over the T-72 (397, 514 at 20 s) toward the squad, the T-72 knocks it out at 29.3 s (blast 1200); the squad men burn to 40 / 40 / 39, none dies; the Armour Hunter's rockets burst ≈30 m from the T-72 (x 430–441), the tank stays at 2500 | the judge (Squad Man 1 dies, the helicopter climbs back, rockets on the tank) is not met in this run |
| `demos/devices/dv-ltd-guided-bomb` | without the checks.json `do` steps (the possessed Observer's POWER / LASE) the GBU-12 falls unguided on 'Basket Truck' — expected; noted only because the director cannot replay a take of this scenario unless the recording was made by the regression runner | — |
| `demos/infantry-and-squads/sq-defend-house` | without the operator sector (`POST /entities/{squad}/sector`) Red fires at 1.2 s, Blue 110 m out — as the checks' `$doc` says; with it, fire opens at 9.9 s and a roof man stands at z 6 (upright, not prone behind the parapet) | the roof man's stance |
| `demos/platoons-and-vehicles/pc-defend-house` | 177 s at 1x: Blue fires ≈263 rounds, Red **2** (frames 2418, 3333); Blue's base of fire opens at 0.3 s from 145 m | the judge's "Red's line … opens FireAtWill on what it spots" is barely met |
| `demos/buildings-and-doors/bc-room-clear` | the insurgents shoot the stack through the side door while it waits outside: Rifleman 1 down 13.7 s, Rifleman 2 21 s, the Leader 35 s; Rifleman 3 then kills both (37.5, 39.3 s) | "stacks beside the door out of the window's view" — three of six lost before the entry |
| §2 again (pose after a seek) | `uf-squad-under-fire` Leader at 6.5 s (`StanceStatus` Prone window 3.3–7.4 s) and `pc-defend-house` 'Red Squad 2 Rifleman 1' at 21.5 s (health 0) are drawn **standing**, also after a warm-up still 0.5 s earlier | the warm-up workaround does not always work; downed men drawn upright |
| `demos/infantry-and-squads/ts-house-defenders` | 177 s at 1x: Coward breaks at 35.4 s (`Stress.Broken` 1, killed); Fanatic fires and dies at 73.5 s, never broken ✓; **Waverer never surrenders** — `Stress.Level` 0.18 at 130 s, 0.57 at 160 s (he has left the house, at (42.4,99.5)), **0 at 176 s**, `Broken` 0 throughout | judge (2) not met within 177 s (the scenario asks 240 s, but stills cannot go past 180 s, §1); the drop from 0.57 to 0 in 16 s looks too fast |
| `demos/platoons-and-vehicles/va-pop-smoke` | the TOW (launch f1153) hits at f1188, before the smoke salvo bursts (f1247); M1 at 2555/3000, track part 38; the smoke cloud is not drawn on the 3-D map at any time | judge (2) asks for the smoke within 3 s of the launch — it is, but the missile wins the race; the cloud is invisible in director stills |
| `demos/weapons-and-fires/fl-flamethrower-cone` | after 'Target' dies (~15 s) the Flamer re-targets 'Aside' (shots f881+) and burns him to 40 HP | the judge says "'Aside' never burns (outside the 6° cone)" — true for the cone, but the flamer turns on him |
| `demos/minefields/mf-strike-and-halt` | the struck 'Man Leader' stays in the field (113,80) crouched for the rest of the run; the others never got past x 106 | fine for the drill; noted because "every man backs out along his own track" is not visible for the leader |
| `demos/animals/farm-under-fire` | 'M1 Abrams' moves from (8,10) to (17,11) in the first ~10 s and then sits there for the whole run - it never drives the lane or turns up the track; the cows drift east slowly but are never frightened by it | judge (1)/(2) (herd panics and breaks the fence) cannot be met if the tank never comes |
| §3D map (terrain drawing) | test-town (`ua-squad-danger-crossing`, road strip x 190–210) and cqb-village (`pc-urban-move`, Main Street / Cross Road) draw their roads as plain grass on the 3-D map; a director still of a crossing drill cannot show what is crossed | not a behaviour defect; noted because the stills sell the drill |
| `demos/buildings-and-doors/bd-destruction` | the M1's HE round on House B's wall (blast f309, value 600) downs 'Observer' at (178,106) as well as 'Decoy' (downed f311, by Tank) | act (b) needs the Observer alive to get his line of sight through the hole |
| `demos/weapons-and-fires/fl-timber-house` | after flaming, 'Hut Flamer' walks into the burning timber house (285,301 → 299,301 by 20 s) and is dead at 58 s | the flamer enters the fire he lit |
| §3D map (blast decals after a seek) | `ua-armed-bomber`: the burst (f1926, ≈32.6 s) leaves a scorch decal; a director still at 28.6 s (rendered after stills at later times in the same request) already shows it | a decal is not rewound by a backward seek, so a 'before' still shows the 'after' crater |

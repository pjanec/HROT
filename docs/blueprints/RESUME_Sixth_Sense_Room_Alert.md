<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: ⭐ AS BUILT `2026-12-15` — docs/DESIGN_Thermal_And_Acoustic_Sensing.md §8.8b (the rule is "COMING INTO the room", read from velocity; two brain changes); §1 the goal · §3 the original lean (symmetric — SUPERSEDED by §8.8b)
stale-below: nothing
known-rot: none yet
known-conflict: none
related-designs:
  - docs/blueprints/Architect_Question_104_Area_And_Building_Combat.md — §8 / §8.8: the PARKED "defender waits inside" build (H + the waiting man's advantage) this replaces; its measurements are the evidence below
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS hearing (R-205, R-207); this adds one rule to it ("the wire is the RESULT, never the stimulus")
  - docs/DESIGN_World_Survey_Sensor.md — OWNS BuildingLayout (rooms, portals incl. stairs) the muscle reads; the brain never reads geometry (R-2037)
  - docs/DESIGN_Peek_And_Fire.md — OWNS what a posted / window man does with a contact (the reaction this relies on)
-->

# RESUME — the "6th sense": a defender hears an enemy who comes into his room or the next one *(behaviors, `2026-12-15`, tracker CE-2583)*

> For the lane that picks this up. Written at `behaviors@e26150c217` + this doc. ⛔ **Nothing here is measured in that lane yet — investigate
> before building** (the user: *"do not check now, the other lane will investigate"*). Every claim below says where it came from.

## 1. The goal — in the user's words

🔒 User, `2026-12-15`, on tutorial T1 (`scenarios/tutorials/tut-1-house-duel`: one defender upstairs, one attacker walks in and kills him):

- *"either we do it simple way (some kind of cheating) or not at all"*
- *"maybe easier would be to give the defender a '6th sense' that turns his attention to the incoming enemy only when the enemy is just coming to his floor/room, i.e. a bit of faking but unless the enemy is a silent ninja"*
- *"what if floor has multiple rooms, would that work for individual rooms? … alert just the defenders on same floor and in the same room?"*
- *"will that work for cluster split - brain does not know geometry of rooms?"*
- ✅ the agreed reading (user's words, confirmed): *"the hearing sense will be extended by detecting special event of enemy incoming to the room and sent as normal hearing events, no new topics and no brain changes"*
- ⛔ *"we do not need to optimize for 1:1 duel … more often there are multiple enemies and multiple defenders"* — so it must be per man, and work for squads with no squad logic.

⚠ **Not yet a "go".** The user asked for this doc instead of the build. Confirm scope with the user before coding if anything below is in doubt.

## 2. Why the earlier attempt was dropped (so it is not repeated)

[AQ104 §8 / §8.8](Architect_Question_104_Area_And_Building_Combat.md) — "H": a squad turned inward to interior posts (stair head / doorway) when an
enemy was known inside. Built, measured, **reverted and parked by the user** (*"let's pls stop this, it is not important"*). What it taught:

| measured (behaviors, `2026-12-15`) | consequence for this design |
|---|---|
| the attacker's SHOTS from the street reach an upstairs defender as a heard contact flagged **"heard through an opening"** (`SquadContact.HeardThroughFlag`), placed at the stairwell, ~0.3 s of reports | ⛔ "a contact inside the house" is NOT a safe trigger from today's hearing; the new rule must use the enemy's TRUE room, not a heard estimate |
| his STEPS on the stair are also heard-through, re-reported every frame | the same flag means two different things; do not build on it |
| survey room quads lie **0.4 m inside the walls**; a man at a window's frame stands in that margin (📐 x 631.7 vs the room's 631.85) | a room lookup by point needs a margin (the reverted build used 0.6 m, nudged toward the room centre) |
| in T1's house the door opens almost into the stairwell: steps heard 51 s → attacker on the stair 54 s → defender hit 55.2 s | lead time is seconds; walking to a new post is too slow — the 6th sense must make him FACE the way in, not move |
| the whole squad turning inward emptied the windows (and reddened `pc-defend-house`, `ia-house-hunt`) | per man, by room — never squad-wide |

## 3. The design to build (lean — confirm with the user)

**The rule (muscle side, inside hearing):** for each listening unit inside a building, an ENEMY unit (other force, in the fight) whose TRUE position
is in the listener's own room, or in a room joined to it by a walkable portal (door, gap, stair — door state ignored), is **heard clearly**: one
hearing answer at the enemy's true position (no smear), every frame while it holds. Nothing else changes.

| point | lean | rejected (one line each) |
|---|---|---|
| who is alerted | only listeners in the enemy's room or the rooms one portal away | the whole floor — men far away react to what they cannot know · a radius — goes through walls, misses a stair one floor down |
| stairs | a stair is a portal like a door: the man in the stair-head room is alerted when the enemy enters the room at its foot | only same-floor rooms — too late (T1: 1–3 s from the stair foot to the shot) |
| what crosses the split | the existing hearing result (`AudioTargetDetected` → `SoundContactEvent` → memory); no new topic, no new component | a sighting (identified) — possible, but the user agreed "normal hearing events" |
| friend vs foe | as hearing already does: a listener never hears his own side (`AcousticPerception.cs:167`) — itself a built-in cheat; the user knows (asked "how do we recognise own guys … without the 6th sense cheating?") | "a sound where no friend is known to be" — the honest rule, engine-wide, a separate item |
| the brain | **no change** — the defender reacts to a close, well-placed heard contact as today's posture logic does | ⚠ see §4: this is the one thing not yet proven |

## 4. The open risk — measure FIRST

⚠ **Whether today's brain reacts to such a contact well enough is unmeasured.** In T1 the defender, with heard(-through) contacts in his pool,
stood `AtEase` at his window until shot. If a clean, close heard contact does not turn him toward the way in (weapon Ready, facing it), the smallest
fix is brain-side (his posture logic: a heard enemy this close ⇒ face it, weapon up) — ⛔ **that breaks "no brain changes": tell the user before
adding it.**

## 5. The first steps for the picking-up lane

1. ⭐ RELEARN; read this doc, AQ104 §8.8, the Thermal & Acoustic Sensing design (§5–§6, the hearing wire).
2. Inventory (graph + grep): `AcousticPerception` (`FDP/Toolkits/Fdp.Toolkits/Perception/Sensors/AcousticPerception.cs`, registered on the
   muscle at `Hrot/Subsystems/Hrot.SimHost/Modules/EqsModule.cs:89`), `SensorMemoryStage`, `SoundContactEvent`, the `AudioTargetDetected`
   egress / ingress translators (`Hrot/Network/Hrot.Network.NED/SimHost/`), `BuildingLayoutCache.BuildingAt` and the layout's rooms and portals
   (`FDP/Toolkits/Fdp.Toolkits/Terrain/BuildingLayout.cs`) — find how the muscle maps a point to a room (it may already exist; the brain-side
   `HouseSurvey.RoomAt` built 2026-12-15 was reverted).
3. ⚠ Verify the claims in §2 / §3 that matter before building: that hearing runs on the muscle on the split AND in the editor; that the hearing
   answer can carry an exact position; that the memory stage keeps a close heard contact usable for aim.
4. Measure §4 with a hand-made close heard contact before writing the rule.
5. Build the rule (hot path: no LINQ, no allocation — R-2084; per-entity parallel rules — R-4212/R-4225), its rails (red-proved), and a
   feature-test scenario (R-4277): T1's layout (copy `tut-1-house-duel`) plus a two-room variant. Expect rows: the man in the stair-head room faces
   the stair before the attacker arrives · a man in a room two portals away is NOT alerted · the defender fires first. Re-run the house scenarios
   that went red last time (`pc-defend-house`, `ia-house-hunt`, `rf-wall-hugger`, `bc-house-defended`, `bt-window-duel`, `tut-1-house-duel`).

## 6. Pitfalls met on 2026-12-15 (save the hour)

- ⛔ The SquadManeuverTests harness's `Pause` advances sim time but NOT the perception tick clock — a contact stays "fresh" by ticks.
- ⛔ A contact stays "fresh" for 3 s after its last report — "fresh" ≠ "still being reported".
- ⛔ Build the TEST project, not the production one, before `--no-build` tests (CLAUDE.md stale-binary traps); the scenario runner needs its own
  rebuild (`Hrot.ClusterRunner`) after a code change.
- ⚠ `scenario-regression.sh` refuses a capture while a check fails; `--verify-capture` on `Hrot.ClusterRunner.dll` directly (with a check that holds)
  gives a golden with positions every N s — the fastest timeline.
- ⚠ Scenario children log to `<out>/<scenario>.log`, not to the runner's stdout (env-gated probes appear there).

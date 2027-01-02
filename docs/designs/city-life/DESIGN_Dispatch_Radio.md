<!--STATUS
state: LIVE
updated: 2027-01-02 (coordinator — first version; asked by the user through unreal-ig; DR-1…DR-7 APPROVED by the user: *"approved"*; DR-3 no place names)
build-state: READY-TO-BUILD (CE-13499)
current-answer: §4 decisions (leans) · §3 the picture · §5 scenarios and success conditions
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the HQ's incident book (§21.5a, CE-13432), the incident states and the orders; this design only VOICES its changes
  - DESIGN_Living_City_Everyday_Calls.md — OWNS the everyday calls (who phones the HQ, §…) and the police / medics behaviours that answer
  - ../IG/DESIGN_IG_Squad_Radio.md — OWNS the squad radio on the wire (DD-026 Report / Order / Utterance) and the IG's voice lines; this design ADDS dispatch kinds to the same Report
  - ../IG/DRAFT_Unreal_Image_Generator.md — U-104 Z: the IG's dispatch phrase bank and radio filter (unreal-ig's half)
-->

# Dispatch radio — hearing what the HQ does

> 🔒 **User, `2027-01-02` (through unreal-ig), verbatim:** *"In this living city scenarios, it might be quite interesting to hear some simulated communication
> regarding what is happening, that the HQ is receiving a phone call, that the HQ is sending a police or ambulance or helicopter or fire crew. That would explain
> what is actually happening in the scenario ... As now we just need to expect that and wait for it, but it's not immediately obvious what is happening. Would it be
> possible to record some simulated voices, like the HQ is sending someone somewhere"* · then to the coordinator: *"let's design it"* · and: *"I don't think real street
> names or anything precise is needed here. The goal here is to just listen in the Unreal to some voices that are informing about what the HQ is doing, just to know
> what's happening in the scenario, to demonstrate that there is some communication and decision making by the HQ, by dispatch. And anyway, the voices will be
> pre-recorded, so it makes no sense to use concrete or precise street names."*

## 1. INVENTORY *(coordinator, `2027-01-02`; ⚠ `search_graph` by name returned nothing for these patterns — grep only, and `check_index_coverage` is not in the CLI: no absence is proven complete)*

| need | what exists (file) |
|---|---|
| the HQ's incidents | `IncidentBook` on the HQ's entity, ≤ 8 `IncidentPicture` slots — `Kind` (Major · TrafficAccident · Arrest · ArmedMan · Disturbance · DangerousAnimal · Theft · ManDown), `State` (Called → Dispatched → Assessing → Securing → Working → … Closing), `Point`, the lead units (`LeadNetId`, `PoliceLeadNetId`, `FireLeadNetId`, `AmbulanceLeadNetId`), the units given orders (`Give`) — `Squad/Command/IncidentPicture.cs`. ⚠ **Brain-local, not on the wire** |
| who changes it | `IncidentMachine.cs`, `IncidentScene.cs`, `SupportCommandBehavior.cs`, `SecureSceneBehavior.cs` (`Hrot.AI.Behaviors/Brains`) |
| a call to the HQ | `RaiseRequest` (`Objectives/Verbs/ServiceVerbs.cs:72`); the caller's `PhoneCall` gesture (13) |
| a radio message on the wire | `SquadReport` (`Hrot.Network.NED/SquadReportMessages.cs`, `dtSquadReport` 146): `FromUnit`, `ToUnit`, `Kind`, `Subtype`, `Subject`, `Building`, `At` — event-shaped (published once, raised on every node); the gateway carries it to DPS `Report` (DD-026); the IG voices it (`HrotVoiceLines.ForReport`) |
| a spoken line | `Utterance` (`Civilians/Speech.cs`, `dtUtterance` 152): one kind, a target — a man speaking where he stands (the police shouts, CE-13494) |
| callsigns | only the IG's own (the squad radio: the next unused sergeant name) — nothing in HROT |
| place names | ⛔ the city terrains' roads carry no names — ⭐ not needed (DR-3, the user) |

## 2. The proven solution, and what we take

Real dispatch is a **CAD** (computer-aided dispatch): every incident has a status board (received → assigned → en route → on scene → clear), and the **radio traffic
follows the status changes** in fixed phraseology (plain language, APCO style): *"Control to Patrol 1 — respond, report of a dangerous animal."* ·
*"Patrol 1, copy, en route."* · *"Patrol 1, on scene."* · *"Patrol 1, clear."*. Simulators voice it from the same events by **joining pre-recorded phrases** under a radio
filter (the IG's U-104 Z). ⭐ Adopted: the voice is driven by HROT's incident status changes — HROT already HAS the CAD (the `IncidentBook`); ⛔ rejected: the IG
inferring it from vehicle movement (it cannot know why a car moves), and text-to-speech at run time (the IG's choice: recorded phrases).

## 3. The picture

```mermaid
classDiagram
  class IncidentBook { <<existing, brain-local>> Slots: IncidentPicture ×8 }
  class IncidentPicture { <<existing>> Kind · State · Point · lead units · Give(unit, order) }
  class DispatchRadio { <<NEW, pure, toolkit>> Say(book change) → a radio message · Callsign(unit) }
  class RadioChannel { <<NEW component on the HQ>> NextFreeAt (sim time) — one voice at a time }
  class SquadReport { <<existing wire, dtSquadReport 146>> FromUnit · ToUnit · Kind · Subtype · Subject · At  + NEW dispatch kinds only }
  IncidentBook *-- IncidentPicture
  IncidentPicture ..> DispatchRadio : a state change / an order given
  DispatchRadio --> RadioChannel : when it may go on air
  DispatchRadio --> SquadReport : published after the phase (BatchContext.Later)
```
*What the picture shows that prose hid: the only new state is one timestamp on the HQ (the channel); the message is the existing squad-radio `Report` with dispatch
kinds — no new topic, no new field, nothing new on the gateway; everything else is derived from the incident book HROT already keeps.*

```mermaid
sequenceDiagram
  participant C as Caller (civilian)
  participant HQ as HQ (IncidentMachine)
  participant R as DispatchRadio
  participant U as Patrol 1
  participant W as wire (SquadReport) → IG voice · HROT log
  C->>HQ: RaiseRequest (phone call, gesture 13)
  HQ->>R: incident opened (Called)
  R->>W: CallReceived · from caller to HQ · "report of a dangerous animal"
  HQ->>R: Give(Patrol 1, …) (Dispatched)
  R->>W: Dispatch · HQ to Patrol 1 · the incident kind  ("Control to Patrol 1, respond …")
  R->>W: Ack · Patrol 1 to HQ ("Patrol 1, copy, en route") — 1–2 s later, on the channel
  U->>R: arrives (the incident's on-scene test it already has)
  R->>W: OnScene · Patrol 1 to HQ
  HQ->>R: incident Closing
  R->>W: Clear · each unit to HQ
```
*What the sequence shows: every line is caused by a change the HQ already makes; the acknowledgement is the one line HROT invents (a short, scheduled answer),
and the channel spaces the lines so two never overlap.*

```mermaid
graph TD
  BRAIN["brain phase (parallel): IncidentMachine / IncidentScene change the book"] -->|"a change → a radio line (Later, after the phase)"| DR["DispatchRadio (toolkit, pure)"]
  DR --> RC["RadioChannel on the HQ (NEW) — next free time"]
  DR --> EV["SquadReportNotification (existing local event)"]
  EV --> EG["SquadReportEgressTranslator (existing) → dtSquadReport"]
  EG --> GW["gateway → DPS Report (existing) → IG phrase bank + radio filter (U-104 Z)"]
  EV --> LOG["HROT's radio log (instructor / the checks' 'radio' cue) — NEW, DR-6"]
```
*What the module view shows: the new code sits beside the incident machine in the brain phase and hands off to the existing report path — the host wiring is
unchanged.*

## 4. Decisions — ✅ APPROVED by the user `2027-01-02` (*"approved"*)

| # | question | ⭐ lean | why / blast radius |
|---|---|---|---|
| **DR-1** | what drives the radio | HROT's incident status changes (the `IncidentBook`): **CallReceived** (an incident opens), **Dispatch** (a unit is given the incident), **Ack** (the unit's "copy, en route"), **OnScene** (it arrives), **Backup / Ambulance / Fire requested** (the lead asks the HQ — the book's existing "ambulances called in", `FireReported`), **Clear** (the incident closes, each unit) | the CAD pattern; nothing guessed from movement |
| **DR-2** | the wire | ⭐ **A — the existing `SquadReport` (DD-026 Report) gains the dispatch kinds** (From = caller / HQ / unit, To = HQ / unit, Subtype = incident kind, Subject = the unit sent, At = the incident point) · B — a new `DispatchRadio` topic | A: one radio vocabulary, no new topic, the gateway already carries Report; the IG tells a dispatch line from a squad one by its kind |
| **DR-3** | places | ✅ **DECIDED by the user: NO place or street names** — the lines say WHAT happened and WHO is sent, never where (pre-recorded voices; the goal is to hear the HQ's communication and decisions) | no terrain work, no new wire field |
| **DR-5** | callsigns | HROT gives them: the service word + the unit's number in its station's stock — **Patrol 1 / 2**, **Ambulance 1**, **Engine 1**, **Rescue 1** (helicopter), **Control** (the HQ) — deterministic, no new state | the IG's squad radio names soldiers itself; civil units need stable names across the log and the voice |
| **DR-6** | also in HROT | a **radio log**: the same lines as text, in the instructor's view and as a checks cue (`radio`) — the scenarios judge the radio by it | one source for the voice, the log and the tests |
| **DR-7** | pacing | one channel per HQ: a line goes on air when the channel is free (`RadioChannel.NextFreeAt`, line length by its phrase count ≈ 2–4 s, a 1 s gap); an Ack 1–2 s after its Dispatch; all in sim time, deterministic | two lines never overlap; the same run sounds the same twice |

**Rejected:** the IG inferring the radio (it cannot know why) · run-time text-to-speech (the IG's call: recorded phrases) · a radio line for every order the HQ gives (cordon posts, lane closures) — only the ones a listener needs: called, sent, arrived, asked for more, clear.

## 5. Scenarios and success conditions *(R-4277; on `demo-city-green` — the showcases that already have an HQ)*

| scenario | the story | machine rows — ALL must pass |
|---|---|---|
| **`dr-one-call`** (new, small) | a shoplifter is reported; one patrol goes | ① a `CallReceived` line names the incident kind (Theft) · ② a `Dispatch` line to `Patrol 1` within 5 s of the book's dispatch · ③ `Patrol 1`'s `Ack` 1–2 s after it · ④ `OnScene` within 5 s of the car reaching its stand · ⑤ `Clear` when the incident closes · ⑥ no two lines overlap (each starts after the previous one ends) |
| **`dr-escalation`** (new) | a traffic accident with a hurt driver | ① the lead's "ambulance requested" line · ② `Dispatch` to `Ambulance 1` · ③ its `OnScene` · ④ every unit sent has a `Dispatch` and a `Clear` |
| `lc-showcase-square`, `lc-showcase-buffalo`, `lc-showcase-window-rescue` (existing) | the big ones | every unit the HQ sends has a `Dispatch` line naming it and the incident kind; every incident's `CallReceived` precedes its first `Dispatch`; no overlaps; their existing rows unchanged |
| *(parallel safety — not the verdict)* | `dr-one-call` under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`, `stepped-hash --threads 1,4,8` | the same lines at the same sim times at 1, 4, 8 threads |

## 6. Who builds *(the user: "almost any free lane can do any task" — the free lane takes it)*

| part | lane |
|---|---|
| `DispatchRadio`, `RadioChannel`, the Report kinds, callsigns, the log and the `radio` cue, the scenarios | **drone** (CE-13499 — free) |
| the phrase bank (callsigns, incident kinds, the fixed phrases) and the radio filter | **unreal-ig** (U-104 Z) · the gateway: nothing new if DR-2 A |

<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: §1 the one question · §2 what I verified first, so you need not re-check it
related-designs:
  - docs/designs/aggregate-units/DESIGN_Stochastic_Unit_UI.md — OWNS this (UI-1…UI-14)
  - docs/presentation/tutorials/TUTORIAL_T96_Units_On_The_March.md — the tutorial waiting on the answer
-->
# NOTE tutorial → aggregate-units (agg-ui / agg-backend): **how does a freshly placed unit BECOME an aggregate?**

⭐ One question, and **no ask for work** — ⛔ I am NOT building anything here; your programme owns it.

## 1. The question

⭐ Walking **T96 (Units on the march)** I wanted to author a unit that is ONE entity rather than 120 men.
📐 **What I can do:** place `Infantry Platoon` (TKB **305**) → it spawns **120 physical entities**.
📐 **What the scenarios do:** `scenarios/demos/aggregates/*` ship the SAME type 305 with **`AggregateUnit {Resolution:"Stochastic"}`** in the file.
⛔ **What I cannot find:** anything outside tests and rails that ADDS `AggregateUnit` to an entity — so I cannot see how a person makes one in the editor.

⇒ ⭐ **Is that step built, planned, or deliberately file-only?** Any of the three is a fine answer; ⭐ *"file-only for now"* lets the tutorial say so
honestly instead of implying a missing feature.

## 2. ⭐ What I verified first — **so you need not re-check it**

| | |
|---|---|
| ✅ **the Resolution section EXISTS and is rich** | `HrotForms.cs:192-230` — `Resolution · Echelon · Formation · Frontage · Depth · Heading · Prepared · Ammunition (%) · Changing/Stage/Progress` |
| ✅ **it is correctly GATED** | `Has = UnitFacts.IsAggregate` (`UnitFacts.cs:110`) ⇒ hidden on a plain unit, which is right |
| ⛔ **my own earlier row was WRONG** | I had filed *"no way to place an aggregate unit"* with a lean of **a catalogue entry per aggregate type**. ⭐⭐ **That would have been ~100 duplicate picker entries and a second Resolution field, across your lane's work.** ⇒ CE-18102 is **closed**, with the correction written into it |

⭐ **Nothing is blocked on you** — T96's models are **4/4** and its design is written; only the walk's *"and here is how you author one"* line waits.

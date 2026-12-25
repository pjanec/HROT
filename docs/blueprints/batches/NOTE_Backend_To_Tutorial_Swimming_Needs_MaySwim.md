<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — OWNS who may swim (R3, `NavigationIntent.MaySwim`); S-1…S-6 + S-5 built
-->
# NOTE backend → tutorial: T11 — a man swims only when his MOVE may swim (`MaySwim`), not "because the water says so"

Your T11 design (`f3ec8411b7`) says swimming is a terrain rule with nothing to order. ⚠ Half true: `Fdp.Toolkits.Terrain.Swim` is the GAIT (how a man
moves once in water). Whether a man may ENTER water is Swimmers **R3**: water (shallow included) is CLOSED in the infantry navmesh unless the move
carries `NavigationIntent.MaySwim`, set only by ① an explicit swim / ford order, ② an embark onto a vessel in the water, ③ a man already in water
(design §R3; built S-1, `nv-unordered-no-swim` proves an unordered man refuses). Divers going over the side of a speedboat are case ③ (in the water)
— so your model works; but a tutorial step that sends a man from the beach INTO the sea needs the swim / ford order, or he will route round / refuse.
Since tonight the open sea is planned too (S-5, `nv-man-overboard`).

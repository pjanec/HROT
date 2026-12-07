<!--STATUS
state: LIVE
updated: 2026-12-07 (coordinator: split out of CAPABILITIES.md at the user's request)
current-answer: the whole file
stale-below: none
known-rot: none
related-designs:
  - CAPABILITIES.md — OWNS the training and combat capabilities; this file holds the off-duty scenarios split out of it
  - designs/fun/DESIGN_Dragon.md — OWNS the dragon (flight, breath, look)
  - designs/air-attack/DESIGN_Breath_Attack.md — OWNS the flame-breathing attack the dragon shares with the flame helicopter
  - designs/weapons/DESIGN_Bows_And_Crossbows.md — OWNS bows, crossbows, the tomahawk, archery scoring and the mounted war party
  - designs/animals/DESIGN_Animals.md — OWNS game animals, hunting dogs and the hunt
  - designs/fun/BACKLOG_Fun_Ideas.md — OWNS the ideas not built yet
-->

# The Fun Pack — scenarios soldiers want to come back to

🔒 User, `2026-12-07`: *"split the fun pack out, you can sell it as making the system attractive for the soldiers so they want to train with it"*

A simulator only trains the people who spend time in it. The Fun Pack is a set of off-duty scenarios — a dragon, a western war party, an
archery contest, a hunt — that soldiers can play on the same stations, with the same controls, as their training. They get time on
the system they will be trained and assessed on, and they come back to it because they want to.

**Same engine, not a separate game.** Every scenario here runs on the machinery the training uses: the same ballistics and flame
weapons, flight, AI perception, animal behaviour, scoring, recording and review. Each one is proven by its own scenario checks, like
every other feature (✅ = its checks pass).

## Dragons

- ✅ **A dragon flies, lands and breathes fire.** It takes off, flies a route, lands on four legs and takes off again. Its breath is the
  flamethrower from the flame weapons: it burns the men in front of it, never its own rider. A player can fly it or ride its firing seat.
  ▶ `dr-dragon-flight` · `dr-dragon-breath`
- ✅ **It attacks on its own.** Ordered at men it makes strafing passes; ordered at a timber house it hovers and sets it alight. It keeps
  the same rules as any flame weapon: it never breathes on what cannot burn, never with a civilian in the flame, never against rules of
  engagement that forbid it. ▶ `dr-dragon-attack` · `dr-dragon-village` · `dr-dragon-holds`
- It has its own look and roar on the 3-D map.

## The western — bows, tomahawks and a mounted war party

- ✅ **Bows and crossbows.** Arrows fly on a low arc, stick where they land, and are silent to the AI's ears (the same man's rifle is
  heard). They can be shot from horseback. ▶ `bw-arrow-arc` · `bw-unheard` · `bw-crossbow` · `bw-stuck-wall` · `bw-stuck-body` ·
  `bw-mounted-archers`
- ✅ **The warrior.** A bow and a thrown tomahawk, on foot or on horseback, in his own dress. A mounted war party circles its target at a
  gallop, shooting. ▶ `scenarios/fun/western/war-party` · `archer-ambush`
- ✅ **The archery contest.** Targets scored ring by ring, with a team total and the best archer. ▶ `bw-archery-contest`

## The hunt

- ✅ **The rabbit hunt.** A rabbit freezes, then bolts in zigzags for the wood; hunting dogs flush it; the hunters shoot game only, never a
  person or a dog. ▶ `an-rabbit-bolts` · `scenarios/fun/hunting/rabbit-hunt`
- ✅ **Duck shooting.** A lone bird falls to the shotgun; a shot into a flock brings one down and the rest fly off. ▶ `an-duck-hunt`

## More to come

New ideas are collected in [BACKLOG_Fun_Ideas.md](designs/fun/BACKLOG_Fun_Ideas.md).

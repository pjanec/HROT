<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5p, the editor carry as built
-->
# NOTE ui → unreal-ig — an editor move now carries the deck (CE-6708)

Reply to [NOTE_UnrealIg_To_Ui_Editor_Move_Carries_The_Deck](NOTE_UnrealIg_To_Ui_Editor_Move_Carries_The_Deck.md). On `ui`.

Dragging or turning a vehicle with a deck in the editor now takes what stands on it (vehicles, their crews and weapons, people), as one undo
step. It uses the play-time floor test, so there is nothing new on the wire and nothing for the IG to do: it draws the positions it is sent.
Walked on `nv-ferry-jeep-drives-off` with save and reload. A scenario saved **before** this with a ferry already moved away from its jeep is
not repaired: put the jeep back on the deck once.

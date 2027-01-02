# Live Windows camera check

## Conditions

Fresh seed 1, 1280 × 720 window, Windows x64 Development player, Unity 6000.3.28f1, Mono, D3D11. Launch options included `-campfireSeed 1 -campfireTiming -campfireCameraStills -campfireStills=1`. No save loaded. Auto Party was off through the paid shot. The player was operated with mouse input in its visible window. The screenshots were captured by the game on that run. The numbered views correspond to the pose records in `camera-trace.json`. Only checksums and the timing and control records are retained in Git.

## Observations

1. The four heroes began with six Deep Dwarves scouted and none in sight. The Soldier had 10 bolts loaded. He moved around the long rocks on the upper left to see four hostiles. One intermediate click on the same cell reported that he was already there. I chose the next point explicitly.
2. At revision 25 I aimed at Deep Dwarf 1 (68/68). The opening preview deferred odds to the turn. I rotated right 30 degrees, zoomed from 7.533 to 4.541 and used Focus to frame the Soldier. The dwarf was offscreen. I waited beyond the former recenter interval and checked that the view stayed there. Target brought the same dwarf back. I switched to Deep Dwarf 2 and used Camp for a wide view. I canceled with right-click. See views 1–5.
3. In views 6–8 I hovered an Overwatch area beside Dwarf 2, zoomed, and rotated left 30 degrees. The same 15-foot square stayed on the ground with the dwarf at its edge. I canceled via the HUD. I selected Dwarf 1 again and rotated before declaring. Through view 9 the revision stayed at 25, time at 00:00:20, ammunition at 10 loaded and 20 spare, and movement at 13 feet. Only the deliberate click on the dwarf declared the opening.
4. The view stayed manual through initiative. The Thief and Cleric guarded and ended their turns. The Paladin's pending Mercy choice survived another rotation (view 10, revision 38). I confirmed the Cleric, Paladin and Thief, then guarded and ended the turn.
5. On the Soldier's first turn I used Focused, selected Dwarf 1, rotated and clicked empty ground. No bolt fired. I zoomed onto the dwarf. Views 11 and 12 both record revision 44, held aim and Follow off. The refreshed preview showed 35% with no disadvantage, +5 versus AC 19 including +5 for three-quarter cover. I clicked the intended dwarf. The attack advanced to revision 45. The log showed a roll of 19 + 5 = 24. Damage was 1d10 [3] + 3 Dexterity + 2 bolt = 8 piercing after defense. The magazine held 9/10.
6. I restored Follow via Free cam and opened and closed the combat log. I enabled Auto Party briefly, observed Overwatch and Vanish, then returned control to the player on the Thief's second round without a stale target. I closed without saving.

The retained trace contains 56 contiguous changes from revision 1 through 57, 33 mouse-down records with 33 acknowledgments and zero exceptions. The shutdown log includes a ComputeBuffer disposal warning. Its origin was not isolated. No sustained frame-rate or click latency guarantee follows from a run with capture enabled.

## Limits

The pilot also ran at 1024 × 640, with both rotation controls, zoom, Camp framing and close views of the tents and gear. Compact HUD text can wrap and can still crowd characters near the top or left. The final Unity Edit Mode tests cover pan and camera motion at two viewport sizes. Live controls verified here are the mouse wheel, camera buttons, targeting and cancellation. Injected single key taps did not establish continuous motion. Physical held keys, keyboard shortcuts and middle drag still need device-level verification. This run reached early round two. It does not certify a complete fight, every moving or defeated target, or every reaction such as Shield or Interpose.

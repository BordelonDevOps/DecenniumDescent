# Campfire z1 save continuations

All eight historical z1 encounters resumed at revision 124 under the new TEST_ONLY release. The original opening and terminal save bytes matched for all eight seeds. The continuation runner used the original party profile and selected native commands until combat ended. It compared 3,869 commands with the Unity evidence in commit `e8e175ce8`. Preparation was already present in the opening saves.

| Seed | Outcome | Rounds | Last revision | Commands | Opening and terminal bytes |
| ---: | --- | ---: | ---: | ---: | --- |
| 1 | Victory | 17 | 612 | 488 | Exact |
| 2 | Victory | 12 | 512 | 388 | Exact |
| 3 | Victory | 16 | 678 | 554 | Exact |
| 4 | Victory | 13 | 558 | 434 | Exact |
| 9 | Victory | 14 | 590 | 466 | Exact |
| 14 | Victory | 16 | 624 | 500 | Exact |
| 19 | Victory | 19 | 704 | 580 | Exact |
| 816 | Victory | 14 | 583 | 459 | Exact |

The C# continuation and Unity reference can print the roster in different orders after save decoding. This occurred in 8 cases. The opening display key changed in 8 cases because it includes that text. The comparison verified each profile, the opening hash line and the player and enemy positions independently of roster order.

All lines from the column header through the terminal state match after accounting for 3 reordered lists of simultaneous HP changes. The [summary](summary.json) records the raw file hashes, save hashes, normalized trace hashes and source fingerprints. The [runner report](continued.json) and [assembly hashes](dlls.json) are included.

This is a C# compatibility test of the prior z1 saves. Fresh Shelter Unity encounters and player validation are separate.

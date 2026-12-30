# Campfire y1 save continuations

All eight historical y1 encounters resumed at revision 124 under the new TEST_ONLY release. The original opening and terminal save bytes matched for all eight seeds. The continuation runner used the original party profile and selected native commands until combat ended. It compared 3,816 commands with the Unity evidence in commit `e2fca2658`. Preparation was already present in the opening saves.

| Seed | Outcome | Rounds | Last revision | Commands | Opening and terminal bytes |
| ---: | --- | ---: | ---: | ---: | --- |
| 1 | Victory | 14 | 601 | 477 | Exact |
| 2 | Victory | 12 | 524 | 400 | Exact |
| 3 | Victory | 15 | 633 | 509 | Exact |
| 4 | Victory | 14 | 571 | 447 | Exact |
| 9 | Victory | 16 | 606 | 482 | Exact |
| 14 | Victory | 16 | 597 | 473 | Exact |
| 19 | Victory | 14 | 573 | 449 | Exact |
| 816 | Victory | 20 | 703 | 579 | Exact |

The C# continuation and Unity reference can print the roster in different orders after save decoding. This occurred in 8 cases. The opening display key changed in 8 cases because it includes that text. The comparison verified each profile, the opening hash line and the player and enemy positions independently of roster order.

All lines from the column header through the terminal state match after accounting for 0 reordered lists of simultaneous HP changes. The [summary](summary.json) records the raw file hashes, save hashes, normalized trace hashes and source fingerprints. The [runner report](continued.json) and [assembly hashes](dlls.json) are included.

This is a C# compatibility test of the prior y1 saves. Fresh z1 Unity encounters and player validation are separate.

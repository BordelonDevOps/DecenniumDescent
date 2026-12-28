# Cleric healing and defense · December 28, 2026

**Sacred Chant helped nearby allies recover small amounts of HP. Cleric survival remained unchanged.** The Cleric died on seeds 3, 4 and 9 in all three runs. All three profiles won all eight battles. Each followed the same planned opening under Auto Party. This comparison cannot establish general balance or what a human player would do.

## Where the healing went

The [trial](../../CAMPFIRE_SACRED_CHANT.md) produced 11 starts and 20 maintained pulses. Each of the 31 pulses could reach four party members. Of those 124 opportunities, **36 restored 1 HP, 73 found full HP, none found zero HP and 15 left an injured character without a gain**. Two pulses healed nobody, 24 healed one character, three healed two and two healed three.

| Character | HP restored | Full before pulse | At zero | Injured without gain |
|---|---:|---:|---:|---:|
| Paladin | 23 | 8 | 0 | 0 |
| Cleric | 10 | 21 | 0 | 0 |
| Soldier | 0 | 31 | 0 | 0 |
| Thief | 3 | 13 | 0 | 15 |

All 15 missed opportunities involved the Thief. The last recorded actor positions put the Thief 20 feet away seven times, 30 feet away five times and 35 feet away three times. All three successful Thief heals occurred at 15 feet. In [seed 1](traces/healing1.tsv#L112-L177), the first two pulses healed the Paladin and Cleric. The Thief moved from (2,7) to (5,6) and gained 1 HP on pulse three at revision 298. The Cleric stayed at (8,5).

The [target check](../../../../engine/com.decennium.foundation/Laboratory/Model/SourceCampfireChant.cs#L28) uses [actual poses](../../../../engine/com.decennium.foundation/Laboratory/Model/SourceApproachSpatial.cs#L11), hearing, line of effect and healing restrictions. Trace positions support the range explanation. They cannot independently establish every eligibility condition.

## Resources and survival

| Across eight fights | j1 prior | k1 Conviction only | k2 healing |
|---|---:|---:|---:|
| Cleric healing, HP | 406 | 335 | 380 |
| All party healing, HP | 483 | 410 | 475 |
| Party members standing at victory, out of 32 | 26 | 27 | 28 |
| Cleric deaths | 3 | 3 | 3 |
| Fights ending at zero Cleric RP | 7 | 7 | 7 |

The [healing trial](HEALING.json) gained 45 Cleric healing over the [control](CONTROL.json). Chant supplied 36 directly. Healing Rite rose from 217 to 244 HP while Invocation fell from 118 to 100 HP. The two profiles made different choices after the first gains. Only the 36 HP can be attributed directly to pulses. Seed 816 supplied 13 of those 36 HP.

In k2 the Cleric spent 11 RP starting chants, 44 on 22 Rites and 15 on five Invocations. That left 2 of 72 starting RP across eight independent battles. Sermon awarded 10 Conviction. The Cleric never used Consecrate in these runs, so they give no measure of its contribution. See [paired totals](SUSTAINABILITY.json#L853).

**[Seed 9](HEALING.json#L2533)** had identical k1 and k2 combat rows. The Cleric never started a chant. Two opening Smites missed. Invocation in round 3 and Rites in rounds 4–6 restored 50 HP and exhausted all 9 RP. Two natural 20s had already hit the Cleric in rounds 3 and 5. In round 7 the Cleric fell from 21 to 14 to zero HP at revisions 326 and 329. The Thief and Soldier won in round 21. Increasing pulse strength alone would have changed none of these turns.

## Does a safer position help?

In a second [eight-fight trial](POSITION.json), the only extra player input was a legal five-foot step west for the Cleric before preparing Overwatch. This placed her at (7,5), in line with the Paladin at (7,7), instead of (8,5). All other opening positions, the Cleric's resources and the opening RNG matched. The step and its clock advance added two revisions. Enemies and party members then made their own decisions. We tested the three original Cleric deaths first and added the remaining five seeds after seeing the results on 3 and 4. This is an exploratory comparison with no change to the game or its default formation.

| Seed | Cleric HP at victory, original → west | Party standing, original → west | Total party HP, original → west | Rounds, original → west |
|---|---:|---:|---:|---:|
| 1 | 23 → 25 | 4 → 3 | 89 → 81 | 15 → 15 |
| 2 | 35 → 35 | 4 → 3 | 129 → 81 | 13 → 14 |
| 3 | 0 → 20 | 3 → 4 | 56 → 77 | 16 → 18 |
| 4 | 0 → 35 | 3 → 4 | 83 → 109 | 13 → 12 |
| 9 | 0 → 0 | 2 → 2 | 32 → 24 | 21 → 29 |
| 14 | 35 → 0 | 4 → 2 | 102 → 67 | 15 → 18 |
| 19 | 18 → 35 | 4 → 4 | 93 → 106 | 12 → 13 |
| 816 | 33 → 35 | 4 → 4 | 134 → 118 | 12 → 14 |

Both formations won all eight fights. Total actual Cleric HP lost fell from 234 to 123, counting damage up to current HP on each hit. Cleric deaths fell from three to two. Party members standing at victory fell from 28 to 26, drops to zero rose from 5 to 11 and the number of battles ending with no RP rose from 7 to 8. The alternative put more pressure on the Paladin, who ended at zero four times instead of once.

In [seed 3](traces/defense01-seed3.tsv) the Cleric still went down. At revision 441 the Paladin used Lay on Hands to bring her from 0 to 5 HP. In [seed 4](traces/defense01-seed4.tsv) she took no HP damage. In [seed 9](traces/defense01-seed9.tsv) the Cleric revived the Paladin in rounds 3, 4 and 5 and ran out of RP in round 6. She fell in round 13. The [original run](traces/candidate01-seed9.tsv) had her fall in round 7. Both frontliners still died. Neither run used Chant.

**Keep the original formation available.** A fixed move can protect the Cleric while exposing the Paladin. A useful defensive test should measure pressure on both of them and the party's access to rescue, including their actual positions when one goes down.

## Defense and next tests

[Auto Party](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfirePartyDivine.cs#L80-L111) maintains an active chant before choosing a regular Action. It gives urgent healing priority over a new chant and looks for missing Conviction, an injured ally and enough RP to preserve a Rite or use the last point. That logic can leave no opening for Chant under pressure.

The [Cleric roster](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs#L260-L268) lists Arcane Ward, Sanctuary, Shield and Spare the Dying. The [Campfire cast option](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfireActionPresentationCatalog.cs#L111) currently requires [Paladin Blessing of the Meek](../../../../engine/com.decennium.foundation/Runtime/Core/CampfireBlessingProfile.cs#L11-L17). The Cleric cannot use those defensive or stabilization spells here.

Next, test whether the Cleric can reposition when threatened while remaining close enough for Paladin protection. Measure enemy hits on the Cleric, the first round without RP, Thief coverage and successful rescues. Test manual choices alongside automation. Qualify the selected defensive spells separately before proposing changes to Chant range or healing.

## Reproduction

For each seed, begin at 40/35/40/35 HP in table order. Apply every recorded [HP change](probes/battle.cs.txt#L118-L126) in revision order. Classify each actor immediately **before** each start or maintenance, then record the actual gain. Check each prior value and final HP against the trace and the corresponding metrics. The [retained traces](traces/) include both profiles and the westward step. The two original seed 1 traces are named healing1 and control1. The retained JSON reports include individual trace hashes, pulse recipients, resource use and outcomes.

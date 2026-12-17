# Campfire Ambush · Scouted approach and a two-front opening

**TEST_ONLY · Windows development player · 07c4ac23fd05d11df8614684842f5c52a1400337**. This fresh encounter has its own `s1-` fingerprint under the bounded wire-134 rules. Earlier saves keep their profiles. The four Level 4 builds and six CR 2 Deep Dwarves have their original stats. See [Level 4 coverage and gaps](LEVEL_FOUR.md) for what actually works, what costs resources and what remains.

![The four companions see six scouted positions before entering camp](Scout.jpg)

## Play the opening

1. Start fresh. Select the Thief, prepare poisons and finish the eight-hour Watch. Save the doses for later. Enter the campsite, wait for the next action and use Hide. Allow it to finish. The crouch shows an attempt. A successful check against a particular observer stays private.
2. Position all four before declaring. A scouted dwarf has an amber ring. It takes direct sight to expose health or aim a targeted opening. The dwarves remain occupied during staging. Real steps take time and obey occupancy and obstacles. The fire cell cannot be used for staging.
3. Use the Thief to apply Bloodleech to his shortsword just before attacking. Wait for the next available action if needed. The Cleric drew her mace here for close combat. This draw is optional for the formation and independent of casting.
4. Aim the Thief’s weapon at Deep Dwarf 3 within 5 ft. Confirm the targeted declaration. Initiative comes first. Resolve any tie, choose the acting character’s stance and confirm the opening on the actual turn. On seed 1 choose Aggressive for the Thief. Enable **Auto Party** after the attempt to follow this run. Esc returns manual control.
5. Alternatively, before declaring, select the Soldier on the opposite approach and declare Sniper Shot. Confirm on his own turn with a legal target. The first bolt leaves nine loaded. There is no automatic facing bonus or free pre-initiative attack.

The [recorded positions](Formation.jpg) use map coordinates, independent of camera rotation. Each letter represents one paid grid step. North increases y. East increases x.

| Companion | Route from spawn | Destination |
|---|---|---|
| Thief | `NWWWNNEEEENNNN` | (5, 9) |
| Soldier | `EEEEEEEEE` | (12, 2) |
| Paladin | `NWWNNNEEEEENN` | (6, 7) |
| Cleric | `NEEEEENNNW` | (8, 5) |

## Results

- [Unity Play Mode](FIELD.txt) used actual point navigation, a targeted declaration and the Auto Party control. All six began scouted with zero direct sightings. All four staged in 46 steps. The [Thief aimed](Aim.jpg) and [attacked](Strike.jpg) at revision 113. The [Soldier fired](Flank.jpg) at revision 118. These frames and the [1,281 samples](frames.tsv) predate the additional history-limit handling. The samples include frame readback overhead. They are unsuitable for a performance benchmark.
- [Player assemblies](SCOUTED.json) continued the same route through **Victory in round 16**. The Thief earned advantage but missed on 3 and 2. He subsequently made three qualifying Sneak Attacks. The Paladin used Guarded and attacked with sword and shield 16 times. The Cleric restored 15 HP to the Paladin across two Invocations. The Soldier fired five Sniper Shots and reloaded once. Paladin 20 HP and Soldier 40 HP remained standing. The Cleric and Thief were down at zero and alive.
- The [518-command trace](scouted.tsv) repeated exactly with strict restores while staged, after declaring and after striking. A [separate Soldier opening](soldier.tsv) exercised the other approach. The Windows checks call the compiled gameplay assemblies. The rendered rehearsal stops after the first shot. It uses programmatic UI callbacks. The fresh Windows player was separately opened and visually checked at preparation, with no personal save loaded. Physical pointer testing through victory and standalone performance qualification remain open.
- Enemies targeted the Paladin 11 times, Cleric 20, Thief 13 and Soldier zero. The party can coordinate and win. It cannot force aggro. Righteous Challenge still needs its own implementation and review.
- Changing the Cleric route to `NEEEEENNNWWW` at (6, 5) reproduced the [original cutoff](DIAGNOSTIC.json) at [revision 697](limit.tsv). In round 26 the party was down, three still alive. Regular start 254 exhausted the ordinary turn history. The [restored encounter](LIMIT.json) remains active and byte-identical. With no lawful choice or exit, the [pause screen](Limit1024.png) stops automation and navigation. Saving explicitly replaces the existing slot. A new ambush starts fresh. No automatic save, defeat or extension occurs. The ceiling remains a limitation.

## Boundaries and reproduction

The [review](ACCEPTANCE.json) records the scoped exception for a declared first-turn finesse attack after a successful Hide against that opponent. It costs the normal action. Movement, another intervening action, discarding the declaration or losing first place removes the exception. The advantage is spent even on a miss. Ordinary visibility returns at handoff. Damage uses [existing Sneak Attack rules](../../../../engine/com.decennium.foundation/Laboratory/Model/SourceMeleeClassRules.cs). The [focused test](../../../../engine/com.decennium.foundation/Tests/EditMode/CampfireScoutedCases.cs) includes natural hits and misses, a failed Hide, another first actor, a tie with the Paladin first, cancellation, replay and restore.

Use [Check-CampfireScouted.ps1](../../../../engine/UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1) in PowerShell 7 with `-CompiledRun` pointing to the player’s Managed directory and `-OutputDirectory` pointing to a fresh folder. Repeat separately with `-CheckHistoryLimit` to generate the nonterminal trace and a disposable save. The [Unity probe](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireTests/CampfireStanceProbe.cs) expects this latter fixture under `engine/artifacts/campfire-scouted/capacity-test`. It checks the paused UI, unchanged state on Update and an explicit fresh restart without pressing Save on a personal slot.

[Source hashes](SOURCE.json) · [Compilation](UNITY_COMPILATION.json) · [Foundation](FOUNDATION.json) · [Compatibility](LEGACY.json) · [Package](PACKAGE.json) · [Build](BUILD_RESULT.json) · [Player files](PLAYER_MANIFEST.json) · [HUD probes](PLAYMODE.txt) · [Turn limit](HUD_LIMIT.txt) · [Original five-shot](AUTO.json) · [Ten-shot](PINCER.json) · [Poisons](POISONS.json)

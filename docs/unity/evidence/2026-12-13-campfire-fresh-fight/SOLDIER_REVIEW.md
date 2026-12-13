# Soldier firing and feedback review

The retained run contains five committed crossbow shots. At the last inspected continuation state (revision 245), the Soldier has 0 HP, `Dead=false`, `Stable=false`; this is a living downed actor, not a recorded death. The review identifies a missing projectile cue, not evidence that the Soldier never fired. No balance conclusion follows from this one approach and the assistant's continuation strategy.

## Verified command ledger

The first shot was coordinator-operated mouse gameplay. The four Sniper shots came from the explicitly labeled API-assisted continuation using admitted `View.Execute` options. Loaded counts for the first shot were verified by the coordinator; the four later before/after counts and target life rows were independently inspected in the cited JSON reports.

| Committed revision | Command / target | Loaded bolts | Target HP before → after | Evidence |
|---|---|---|---|---|
| 129 | AttackRepeatingCrossbow / Deep Dwarf 3 | 5 → 4 | 68 → 68 | [Before](../../../../engine/artifacts/campfire-fresh-fight/run-20261213/state-20261213T141718519Z-r128/state.json), [after / command identity](../../../../engine/artifacts/campfire-fresh-fight/run-20261213/state-20261213T141755240Z-r129/state.json) |
| 159 | SniperShot / Deep Dwarf 6 | 4 → 3 | 45 → 45 | [Continuation, command index 1](../../../../engine/artifacts/campfire-fresh-fight/continuation-20261213T142119567Z/report.json) |
| 186 | SniperShot / Deep Dwarf 6 | 3 → 2 | 23 → 23 | [Continuation, command index 5](../../../../engine/artifacts/campfire-fresh-fight/continuation-20261213T142323784Z/report.json) |
| 213 | SniperShot / Deep Dwarf 1 | 2 → 1 | 68 → 59 | [Continuation, command index 10](../../../../engine/artifacts/campfire-fresh-fight/continuation-20261213T142609016Z/report.json) |
| 235 | SniperShot / Deep Dwarf 1 | 1 → 0 | 59 → 59 | [Continuation, command index 1; final revision 245](../../../../engine/artifacts/campfire-fresh-fight/continuation-20261213T142948497Z/report.json) |

Unchanged HP is **not classified as a miss here**. These summaries do not expose the native ranged `Attack.Hit` result; the four no-HP-loss outcomes need that retained record before being described as misses, defended hits, or another outcome. The r213 transition records 9 actual HP lost, not a claim about rolled damage.

## Confirmed presentation findings

- **No launched bolt/tracer cue is wired into these commands.** [ShowCommand](../../../../engine/com.decennium.foundation/Laboratory/Unity/CampfireTacticalWorld.cs#L99) selects an actor animation and faces the target, but does not create a projectile. The supplied [PlaceholderProjectile.Launch](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireModels/Runtime/PlaceholderProjectile.cs#L16) helper exists; no Campfire runtime caller was found. The imported firing clips have empty animation-event lists. This is a concrete missing feedback feature that can make a shot hard to perceive.
- **The animation names are correctly bound.** Ordinary fire maps to `CrossbowFire`; Sniper maps to `SniperShot`. The [Soldier controller](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireModels/Generated/Controllers/Soldier.controller) references the matching non-null clip IDs in [Soldier.fbx.meta](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireModels/Models/Soldier.fbx.meta), and the [prefab](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireModels/Generated/Prefabs/Soldier.prefab#L1184) references that controller. This static binding check does not prove the clip was visible on screen during each shot.
- **Actual misses have a cue; zero-delta hits do not.** [CombatFeedback](../../../../engine/com.decennium.foundation/Laboratory/Unity/CampfireCombatFeedback.cs#L131) emits actual HP/TEMP deltas and explicitly emits `MISS` only for `Attack.Hit=false`. A hit changing neither pool has no landed/blocked/zero-damage popup. That is a conditional feedback gap; this review has not established that any of the four zero-HP-loss shots entered it.
- The firing cue has a fixed 0.85-second window; [animation selection](../../../../engine/com.decennium.foundation/Laboratory/Unity/CampfireTacticalWorld.cs#L499) gives movement and HitReact precedence. The displayed result can therefore depend on playback/frame timing. No Animator-state capture was performed here, so suppression/truncation during the actual shots remains unverified. Target popups are knowledge-filtered, but do not recenter the camera or guarantee an on-screen target.

## Continuation and framing limitations

The assistant driver prioritizes an admitted Soldier shot, then on its next invocation can greedily move toward the nearest visible enemy after the Action is spent. It has no ranged hold-position or retreat strategy. The first tail command explicitly moved the Soldier from the r129 position (9,4) to (8,5) using Tactical Reposition, immediately after the manual shot. This was an assistant positioning choice, not required follow-through for firing. See [driver selection](../../../../engine/UnityLaboratory/AgentScripts/CampfireFreshFightContinuation.cs#L56) and [first tail, index 0](../../../../engine/artifacts/campfire-fresh-fight/continuation-20261213T141926055Z/report.json).

The coordinator also reported that the camera often remained framed on the Cleric while the Soldier was off screen. That is an attributed observation, not independently verified frame-by-frame in this review. The current evidence cannot distinguish every missed visual cue from off-screen framing. It does not support changing combat balance, inventing guaranteed hits, or describing the Soldier as dead.

## Inspection boundary

Read-only source/assets/report inspection; no Unity calls, replay, gameplay execution, native mutation, or code changes. Native hit/miss values and actual firing playback remain follow-up evidence. Raw SHA256 identities inspected:

- World: `66ff0add8a1a9f055f4c81e7d51d77a0b565512a481496b28c226e8cf1a05389`
- CombatFeedback: `1066918763cda761c3493d2da974428f7e15510c023e358d5df7a2ab4bd7c2dc`
- Soldier controller: `8173d4d7758525d0dbfd8469e9143907735fb0339c4ea5f1b45e51a0a9794c56`
- Soldier FBX import metadata: `9646850abc22d71d053b4a7d70cdf0434e8f2c7b74bb249be55114cccbbcae52`
- Continuation driver: `19936ef9e2f01717813ba9ebad87d16cdfbbff27c1dd7ccc85720c9c4397741f`

## Subsequent native attack readback (2026-12-13)

The later [retained native-record readback](SOLDIER_ATTACK_RECORDS.json) resolves the earlier unknown-hit boundary: **four misses and one noncritical hit for 9 damage**. It decoded the genuine final revision-249 snapshot using the exact Core/Persistence binaries bound by the completed replay; decode/encode preserved every byte. This is subsequent read-only evidence, not a reinspection of newer presentation code or a new gameplay execution. The original source/asset audit and its hashes above remain unchanged.

| Revision | Actual command ID | Native selected roll / AC | `Attack.Hit` | `Attack.Critical` | Native damage |
|---|---|---|---|---|---|
| 129 | `camp.option.128.35` | 5 + 5 / 11 | false | false | 0; no damage dice |
| 159 | `camp.option.158.41` | 2 + 5 / 11 (dice 13, 2) | false | false | 0; no damage dice |
| 186 | `camp.option.185.41` | 4 + 5 / 11 (dice 11, 4) | false | false | 0; no damage dice |
| 213 | `camp.option.212.21` | 16 + 5 / 11 (dice 16, 16) | true | false | d12 result 2 + modifier 7 = 9; after defenses 9 |
| 235 | `camp.option.234.21` | 4 + 5 / 11 (dice 20, 4) | false | false | 0; no damage dice |

The report retains each complete attack/damage record, exact target, ammunition lot, originating command identity, receipt fingerprint and RNG fields. In particular, the first die of 20 at revision 235 was not the selected die and did not produce a critical hit. These records establish actual firing outcomes; they do not establish how clearly any animation or projectile was seen.

Bindings:

- Readback report SHA256: `f2e7a648f2aeed1b60e71de0c696d4eda6a4b31d827045f399f705120021c3be`.
- Final snapshot and codec roundtrip SHA256: `96a57a571ea9e328036a8ee047b8e9fe32ec78557d4f7bd63635fac9ab616583`.
- [Executed read-only helper](Read-SoldierAttacks.ps1), SHA256 `2d616ec8b837e55605fff689e47838ebd33e5685e106cbfcc5b121df71885f73`; [successful terminal output](CLI_SOLDIER_ATTACKS_RETAINED.json), observed terminal `a3c238`, exit 0.
- The earlier [Unity eval text](SOLDIER_READ.cs.txt) did **not** execute: its [CLI result](CLI_SOLDIER_ATTACKS.json) reported `EDITOR_NOT_RUNNING` (terminal `c73687`, exit 1). The successful helper instead inspected retained bytes outside Unity, without changing the live session.
- [Copy verification manifest](SOLDIER_READBACK_RETENTION.json) binds all retained source copies. No additional replay, native commands, save-slot writes, or code changes were performed for this readback.

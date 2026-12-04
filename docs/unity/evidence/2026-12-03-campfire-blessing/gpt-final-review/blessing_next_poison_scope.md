# Source-only next dependency: actual Thief poison preparation and Cleric cure

Inspected candidate: `4fff0699c3826b78ee124cefe38765091a9d7a89`, exact supplied `campfire_blessing_review/source/com.decennium.foundation` and `authority` packet. This is a dependency/source review, not execution, runtime acceptance, or a claim that a poison producer already exists. Canonical class/rule authority remains `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`; the packet's encounter selections and explicit operational mass binding remain distinct from recovered class rules.

## Recommended next bounded increment

Implement the actual Campfire Thief-4/Rake's **pre-encounter long-rest preparation → physical prepared doses → paid coating → genuine weapon hit and poison save → retained poison effect → actual Cleric cure**. Keep the existing four builds and six creatures. Do not create prepared doses at genesis or when opening/restoring the scene. Do not substitute Basic Poison, Soldier ammunition Bleed, an injected condition, a new enemy poison attack, or an ingestion rule.

The current source has real issued kit/vials, known-formula declarations and zero prepared doses, but no selected poison-preparation/delivery producer. `CampfireSourceRosterContent.cs:309,335–339` records capacity three, four known Tier-I formulas, and zero prepared doses. `CampfireSourceScenario.cs:95–110` selects no long-rest/preparation/poison command. Old `SharedClericLongRest.cs:48–75,87–102,191–233` is bound to its old Cleric, earned profile, berth, rest/cadence and settlement records; it is not a lawful substitute for Thief preparation.

## Settled selected content

| Prepared recipe | Actual source effect after failed save | Important distinction |
|---|---|---|
| Bloodleech: one dose | Bleed `1d4` at the next two target turn starts; on a critical hit, poisoner additionally regains `1d4` once per dose | Its rider is not the Poisoned condition and is not Soldier's fixed-one ammunition Bleed. |
| Crippler: one dose | `−1` to the next attack before the end of the target's next turn; on a critical, also half Speed for that duration | It is not Poisoned. |
| Venombite: one dose | Poisoned until the end of the target's next turn; on a critical, also `−1` to its next save | This supplies the required actual Poisoned-to-cure witness. Do not silently treat the separate critical save penalty as the Poisoned condition. |

The exact selections are in `authority/input-1/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md:256–270`; recipe rules are `authority/thief/thief.md:22–26`. Mindburn remains known but unprepared. This Thief's class DC is **14**; Venombite uses `max(12, Thief DC)`, therefore 14. Failed **CON** saves gate these selected recipes, including their critical riders; weapon damage remains independent. Poisoned disadvantages attack rolls and ability checks, not saving throws. Reapplication refreshes one ongoing instance of the same recipe per target; it does not stack. At most two distinct recipes from one source may be ongoing on a target (`thief.md:24`).

## Preparation and physical lifecycle

The source grants ordinary Tier-I preparation with the actual poison kit **during a long rest**, refilling to the level-4 cap of three, never stockpiling or selling; a destroyed/confiscated kit prevents preparation. There is no ordinary preparation RP charge, gold charge, or DC15 check: the DC15/specimen rule is for a new exotic approved recipe, not these known selections (`thief.md:22`). Reagents are described only as coming from ordinary adventuring supplies. **No quantified reagent recipe, new price, or unlimited anonymous reagent lot is established by that sentence.** Bind availability truthfully to the actual admitted supplies/provisioning context; retain any missing concrete quantity binding explicitly rather than fabricating it.

The handoff authors the kit and three actual empty one-dose glass vials, not a purchase from the Thief's ten gp (`builds.md:256`). Genesis has zero doses. The operational mass binding is 0.02 lb contents per prepared dose in an existing 0.1 lb vial; total carried mass changes from 23.5 lb to **23.56 lb after real preparation**, not at genesis (`builds.md:268–270`). These contents are separate from kit mass and empty-vial mass. Preparation should retain exact kit, vessel, recipe, actor and completed-rest provenance, including capacity, interruption/no-duplicate and restore/retry behavior.

The bounded pre-encounter producer must admit a real rest for this Thief in the shared Campfire state, with actual elapsed rest/work, safe location, pressure/supplies and cadence conditions. `CLASS_PLAYTEST_RULES.md:19` requires a completed eight-hour Rest Watch for a long rest and preserves supplies/safety/rest debt. `SharedRestDebt.cs:34–35,62,85,90–111,191–198` shows existing selected rest/provisioning machinery is itself profile-bound. Do not manufacture an old Cleric factory, new rest receipt, favorable clock, or benefit settlement to bypass it. The exact point at which preparation commits within that actual rest and its interruption treatment needs an explicit operational binding; the class sentence alone does not prove that every interrupted rest awards doses or that every complete rest ignores beneficial-rest cadence. A conservative source-bound completion at a genuinely eligible completed long rest is the proposed first producer, with no unrelated resource refill.

Selected Apply Poison is **Bonus Action + one actual prepared dose**, coating one melee weapon or two projectiles, lasting one minute or two attack attempts; a miss spends an attempt (`thief.md:156–168`, worked example `67–72`). Baseline coating is an Action, but this Thief owns the Bonus Action upgrade. No Double Poison is selected: no second dose on the same weapon. The minute applies to the **coating**; no uncoated stored-dose expiry is specified in the recovered source. Preserve both actual ammunition/weapon identity and original dose/rest source. Do not apply the Basic Poison item rule: that separate item coats up to three projectiles, causes DC10 damage and no Poisoned, and treats misses differently (`EQUIPMENT_ITEM_PROCEDURES.md:17–19`). Neither source supplies contact/ingestion delivery for these Thief recipes or permission for a free willing self-injury.

## Genuine adverse-condition qualification path

There is a source-permitted **candidate route using the existing paid melee command**; no new ally-target UI, enemy recipe, or free-friendly-fire mechanic is needed. This is an adverse-condition qualification scenario, not a recommended player camp strategy or a claim that the final route has executed.

1. Obtain actual prepared Venombite through the new legitimate rest producer; lawfully ready the Thief's real dagger or shortsword and coat it using Apply Poison.
2. In an actual existing Campfire encounter, submit a normal fully paid `AttackMeleeWeapon` from Thief to the **Cleric**, with actual hand/readiness, turn, stance, range, perception, hit and damage rules. Preserve misses, successful saves and all real outcomes; do not force the required result or edit random/condition/save state.
3. An actual hit and failed CON save can apply Venombite to the injured living Cleric. Advance through actual regular turns to the Cleric's next start, then execute its actual self-targeted Rite or, on a separately retained route, Invocation before the relevant next-future-turn-end expiry. Resolve any native pending reaction/knockout first; a killed/dead target is not a successful cure witness.

The full caller/authority chain permits investigating this without widening admission: `CampfireSourceScenario.cs:33` grants the actual player party actor/inventory rights; `:106` selects `AttackMeleeWeapon`; Core `Simulation.cs:1408–1413` validates source melee payload, `:1526–1530` actor control, `:1615–1621` actual weapon-owner inventory permission. `SharedWorldCombatPolicy.cs:409–425` requires actual turn/encounter target membership and calls the ordinary melee guard. `TestOnlyClubAttackPolicy.cs:328–330,345–378` enforces ordinary paid attack/stance, physical weapon, self/dead/geometry/location exclusions; it does **not** exclude allied targets. `SourceMeleeWeaponRules.cs:79–95` requires actual owned/custodied held physical equipment and a legal ability/grip. `SourceMeleeDiscovery.cs:68–69` omits allies from suggestions; this is not the attack admission predicate. The route therefore need not add ally examples to public discovery.

Use actual saving-throw facts and defenses. The Cleric is Nomadic Human, CON16, WIS/CHA save proficiency—not dwarf poison resistance or CON proficiency (`CampfireSourceRosterContent.cs:73–78`). `SharedCharacterAdvancement.cs:328–338` derives save proficiency from actual source build. Current Aura of Faith can add **+1** to the save, with its actual consciousness/perception/range qualification, not a bare CON-only save (`cleric.md:366`; `SourceMeleeClassRules.cs:86–106`). Current source Aura-save events are Wound-bound (`:118–137`); the native poison producer therefore needs an exact poison-save consumer/evidence binding, not a fabricated Wound event. Preserve actual wounds/Strain and other applicable save modifiers and poison defenses. In particular, a public target lane that supports Paladin/Soldier must honor their actual dwarf poison-save advantage and poison-damage resistance; resistance to poison damage does not by itself remove Poisoned. No ally/staged attack generates encounter-farming rewards contrary to `CLASS_PLAYTEST_RULES.md:19`.

## Existing real cure boundary

Self is an ally (`SoldierTacticalFeatures.cs:22–23`). Current source Rite and Invocation allow the actual living Cleric itself; their sight tests deliberately distinguish other targets (`SourceCampfireHealing.cs:46–56`; `SourceCampfireInvocation.cs:67–78`). The player already controls that recipient for cure authority (`Simulation.cs:1427,1453–1455`).

**Rite/Radiance:** pay the real Action and 2 RP, on the Cleric's own regular turn, within current permissions. The original Healing Rite must restore **positive actual HP** to the creature; a full-HP/blocked-zero base result is not a qualifying trigger. Radiance is once per own turn, restores its separate `S=1` HP, and may end the selected Poisoned condition. The source-native chain explicitly checks the original paid receipt and HP gain (`cleric.md:178,296–300`; `SourceHealingClassRules.cs:63–123`). A zero *additional Radiance* gain does not defeat a genuinely positive original Rite gain. Preserve separate Ground/Radiance/Aura/Mercy stages and their actual conditions.

**Invocation/Radiance:** pay Action, 2 Conviction and 3 RP; actual recharge3 and actual living allied recipient list. Choose the poisoned Cleric as the named cure recipient. Its cure does **not** require positive HP gain (`cleric.md:476–478`; `SourceInvocationRules.cs:18–80`, especially `54–60`). Test the difference explicitly instead of making both cures share the Rite gain gate.

Both use current original Poisoned applications with `GenericCureAllowed` and retain the exact actual-ended application IDs (`SourceQualifiedConditionCure.cs:95–110`). Poisoned cure is not a blanket delete of the recipe/coating, Bloodleech, Crippler, or independent Venombite critical save penalty. Current Rite/Invocation reject present non-ammunition periodic riders (`SourceCampfireHealing.cs:57–59`; `SourceCampfireInvocation.cs:79–81`): Bloodleech support requires a source-qualified compatibility completion; do not whitelist it by pretending it is the ammunition rider.

## Concrete acceptance for this dependency

- Exact old-profile preservation and current Campfire genesis zero doses; real pre-encounter shared-state rest/preparation produces precisely one each Bloodleech/Crippler/Venombite in the three real vials, cap3, truthful mass and provenance, no invented refill on open/restore or manufacture by retries.
- Actual paid coating, physical held weapon, finite attempts, miss consumption, one-minute expiry, same-recipe refresh and dose/weapon/target ownership. New API/codec/results must bind genuine state and current authority; no synthetic history, arbitrary recipe payload or hidden unauthorized disclosure.
- Actual hit and failed correctly qualified DC14 CON save produces Venombite Poisoned, original next-future-turn endpoint and native attack/check disadvantage. Saved states before preparation completion, after preparation, while coated, while Poisoned and after cure restore/replay identically.
- A genuine paid Cleric self-Rite with positive original HP gain cures the actual Poisoned source; a separately recorded genuine paid Invocation cures even where its actual HP gain is zero. Preserve no-cure/zero-gain Rite control, real payment/recharge, exact retries, expired/absent condition and current recipient/actor/inventory-authority controls. No detached injected condition substitutes for these two positive producers.
- Bloodleech/Crippler effects and source-specific critical riders get their own correctly labeled native execution/compatibility evidence when implemented; do not describe mere preparation of their doses as execution of those branches. Keep unsupported selected branches explicit until they are actually qualified.
- No blanket new all-poison, all-rest, all-class, Unity or full-fight acceptance follows. These are the finite source-bound prerequisites for the already selected Campfire poison/cure dependency.

## Key byte pins

| Packet file | SHA256 |
|---|---|
| `authority/thief/thief.md` | `e5e6d7ee2f3daf7219365aad56f4c824fcfed8f35344d6f9f290df3f7b459d35` |
| `authority/cleric/cleric.md` | `c64b2ca4db24a79d4f6e65f131cd99f8fb33a69d7b3e4008c51e32b014b249d9` |
| `authority/input-1/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md` | `4bf42dd703098c4586a8c7a98f669d992152c1b42f0bb33b4af830fb843e194f` |
| `authority/class-rules/CLASS_PLAYTEST_RULES.md` | `adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81` |
| `authority/combat-actions/COMBAT_ACTION_PLAYTEST.md` | `f90d039142145fbd31c37992ebece70d7926dc4b6081e340f9a2fd9dc7237bc6` |
| `authority/equipment-procedures/EQUIPMENT_ITEM_PROCEDURES.md` | `ea0b6c89191160c9e56a97563d55e9f1022bd1b7b732c648fd0c3882aab2a050` |
| `source/.../Laboratory/Model/CampfireSourceScenario.cs` | `73e8b485c1c631d63df0861f0e9777639ac4d4e14bbce9bc187f8e8137650537` |
| `source/.../Laboratory/Model/SharedClericLongRest.cs` | `2ae8915626b590f30b2cd0d8a315ed2f6af5b5eed89a31d34416cf313f3ddd8f` |
| `source/.../Laboratory/Model/SourceHealingClassRules.cs` | `32db51b338d74f073ac11366e29c0ebec3230bd2a5e3791a22e0755a36b8da11` |
| `source/.../Laboratory/Model/SourceInvocationRules.cs` | `1e54cd09e240951c55178916e95b833aff8dcdf67a4afb5b11fd3d242108f8a0` |
| `source/.../Laboratory/Model/SourceCampfireHealing.cs` | `cff2e550adb8cec2de187456c5ba6c772e4ab285565a9701e88989065208d2fa` |
| `source/.../Laboratory/Model/SourceCampfireInvocation.cs` | `3c3c6febd0853d19c72224b08c6401c3ae5e1cd952b0fd8f0181b0749588dedb` |
| `source/.../Laboratory/Model/TestOnlyClubAttackPolicy.cs` | `25ac7ac66872d3b73ff500b4aee85fafa06d6d74eead7156e83094d54a4e9e0e` |
| `source/.../Laboratory/Model/SharedWorldCombatPolicy.cs` | `96b7bf081df99713fb738883d81f846b47a2d92877da86bc9eb076bad32f5d95` |

The abbreviated runtime paths above have the common exact prefix `source/com.decennium.foundation`. Line references are current packet line numbers, not original native diagnostic-origin coordinates. No tests or simulations were run for this report.

#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Exact TEST_ONLY Campfire creation. It records authored origins, never earned history or permission to execute a named ability.</summary>
    public static class CampfireSourceRosterContent
    {
        public const string Paladin="camp.party.paladin";
        public const string Cleric="camp.party.cleric";
        public const string Soldier="camp.party.soldier";
        public const string Thief="camp.party.thief";
        public const string SoldierWeaponId="camp.party.soldier.crossbow";
        public const string SoldierAmmoLotId="camp.party.soldier.standard-bolts";
        public static IReadOnlyList<string> Party { get; }=Array.AsReadOnly(new[] { Paladin,Cleric,Soldier,Thief });
        public static IReadOnlyList<string> Enemies { get; }=Array.AsReadOnly(Enumerable.Range(1,6).Select(i=>"camp.deep-dwarf."+i.ToString("00",System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        public const string ContentBinding="076f78f1e6264acb5b36fba5900106108182941eccae6aff4045ab5395ad4ec4";
        private static readonly CampfireSourceBinding[] Sources=new[] {
            new CampfireSourceBinding("character-creation","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/CHARACTER_CREATION_PLAYTEST.md","5c9f9ab4c9b485546a249637a335f56193dd3d58e58c451f9561c4e330c09a84"),
            new CampfireSourceBinding("character-foundations","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/CHARACTER_FOUNDATION_TABLES.md","8ce30a927b550d31bc981fc9537fccd178507c6b5e671fe9c6d82b987476f871"),
            new CampfireSourceBinding("ancestry-background","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_PLAYTEST.md","2bb46707d22caee6e669f6d5978db0ef30211d61049c7a88818f92cf7461e384"),
            new CampfireSourceBinding("ancestry-source-bindings","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md","6ddd6127c67ff3b4e98dfefbb54858ddacd2c49be78d1b50e36e444e93684bc0"),
            new CampfireSourceBinding("class-rules","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md","adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81"),
            new CampfireSourceBinding("spell-integration","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/SPELL_INTEGRATION_RULES.md","55f486de8d38a6734f8f0f2f62066401504f5b1311ebe66693175876b3f7aa6d"),
            new CampfireSourceBinding("paladin","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md","8a38c2bcbf982575ea7e7464794b7fcd8be5caa3b732f56d7cda4b8b2ed3825c"),
            new CampfireSourceBinding("paladin-oaths","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/PALADIN_OATHS_AND_OATHBREAKERS.md","9fcb83a9d7845ca8e6baddde03a82bdf0584a1493c6fb1434a1922a7e254b65a"),
            new CampfireSourceBinding("cleric","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md","c64b2ca4db24a79d4f6e65f131cd99f8fb33a69d7b3e4008c51e32b014b249d9"),
            new CampfireSourceBinding("soldier","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/classes/soldier.md","d9790b1d7a60afd9aca16dad0408b73e7e053a7f40492a73b5c314ef0d1fa91d"),
            new CampfireSourceBinding("thief","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/classes/thief.md","e5e6d7ee2f3daf7219365aad56f4c824fcfed8f35344d6f9f290df3f7b459d35"),
            new CampfireSourceBinding("equipment-packages","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_STARTING_PACKAGES.md","a6e2ad93e5fabc0a28b475bcffc74952a6b5c4d70139f11251f0d74cc14b9b62"),
            new CampfireSourceBinding("equipment-acquisition","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_ACQUISITION_PLAYTEST.md","406c68622102b444c6afb005e2d50cfd75171fe8d90db36a06d02df2d67bf27d"),
            new CampfireSourceBinding("equipment-procedures","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_ITEM_PROCEDURES.md","ea0b6c89191160c9e56a97563d55e9f1022bd1b7b732c648fd0c3882aab2a050"),
            new CampfireSourceBinding("body-equipment","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/BODY_EQUIPMENT_PLAYTEST.md","d93f9cb0ec8a8398560511f23029d38d9b9a8b901e816373579c8f72b0bec1f3"),
            new CampfireSourceBinding("equipment-catalog","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/data/playtest/equipment_acquisition_candidate.json","4037e188edb890c971acb39e8679cfd5a142b0042508af30c95d4703d2a2745b"),
            new CampfireSourceBinding("spell-catalog","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/data/public/spell_playtests/catalog.json","f52cf6a4a4673897615a74c7c67dcba798c431362d4357e71ee552cc7c5d31f8"),
            new CampfireSourceBinding("combat-actions","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md","f90d039142145fbd31c37992ebece70d7926dc4b6081e340f9a2fd9dc7237bc6"),
            new CampfireSourceBinding("canon-manifest","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","docs/canon/CANON_MANIFEST.json","c10eefe60f4ccbe2f98788afe0fe495016b448a52fa32d41eb99b9273952803f"),
            new CampfireSourceBinding("deep-dwarf","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","docs/bestiary/Decennium_Descent_Monster_Manual_Canon_Rewrite_Source_Pack/Monster_Manual_of_the_Known_Descent_Source/entries/deep-dwarf.md","01f3ae8bbcfeae0236379957627e99429bff3e2d7fc39824950f1956c3bcd4e0"),
            new CampfireSourceBinding("bestiary-candidate-status","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","DescentReviewChanges/ReviewBible/docs/mechanics/BESTIARY_SOURCE_CANDIDATE.md","7a4c93162edcfe67639060c01f4142b129469363f28a50d95aee958daea4348e"),
            new CampfireSourceBinding("bestiary-108-review","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","docs/audit/2026-10-08/full-game/bestiary-reconciliation-108/derived/REVIEW.md","617870cc42469db7a7982f18f1c8404d2219bd18d131494b18b39189e0c72a32"),
            new CampfireSourceBinding("bestiary-108-procedures","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","docs/audit/2026-10-08/full-game/bestiary-reconciliation-108/derived/PROCEDURES.json","85508bddbc4b130d86bb3e28e553b9441b9c1f547298c3cf4d05d797e584ff30"),
            new CampfireSourceBinding("bestiary-109-review","46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4","docs/audit/2026-10-08/full-game/bestiary-schedule-confirmed-109/decision/REVIEW.md","4f1fb15f1f25661ab7fa486a78e4b7fd0643b7c46e8a94c886e3c98dffab779a"),
            new CampfireSourceBinding("input-0","1cf42894bb48cf39acaf8a6553c6ca612b65387e","docs/unity/evidence/2026-12-03-campfire-content-handoff/packet/Campfire_Build_Manifest.json","a5f58ef774330d83eacafcf5bc7399004182bf2303b134ef3e1d6f9273e0a1c6"),
            new CampfireSourceBinding("input-1","1cf42894bb48cf39acaf8a6553c6ca612b65387e","docs/unity/evidence/2026-12-03-campfire-content-handoff/packet/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md","4bf42dd703098c4586a8c7a98f669d992152c1b42f0bb33b4af830fb843e194f"),
            new CampfireSourceBinding("input-2","1cf42894bb48cf39acaf8a6553c6ca612b65387e","docs/unity/evidence/2026-12-03-campfire-content-handoff/packet/Campfire_Source_Index.json","72e059368914bd6d579e2200ee5216f531dee54365fe5811042c70e6f33943f9"),
            new CampfireSourceBinding("input-3","1cf42894bb48cf39acaf8a6553c6ca612b65387e","docs/unity/SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md","347fd25579c40b792cb18e32314f13c1225158f2fa0d7f22c349bbeebf2b000d"),
            new CampfireSourceBinding("input-4","1cf42894bb48cf39acaf8a6553c6ca612b65387e","docs/unity/evidence/2026-12-03-campfire-content-handoff/GPT_ENEMY_PROCEDURE_BINDINGS.json","f0f2f975129df410072cfc12abae468a7adb9e59f24bbaa4737b6b8c83d5b0b3"),
            new CampfireSourceBinding("input-7","1cf42894bb48cf39acaf8a6553c6ca612b65387e","DescentReviewChanges/ReviewBible/data/public/class_playtests/paladin.json","f028a253a1a08dd17e42a2abbcd3d7f7a484ea9d8255c934339bdf1739ae8e09"),
            new CampfireSourceBinding("input-8","1cf42894bb48cf39acaf8a6553c6ca612b65387e","DescentReviewChanges/ReviewBible/data/public/class_playtests/cleric.json","25387b0dcfae0d53d689486d4b05d8ef5b24bed1b70f0baab970a82dbd370f89"),
            new CampfireSourceBinding("input-9","1cf42894bb48cf39acaf8a6553c6ca612b65387e","DescentReviewChanges/ReviewBible/data/public/class_playtests/soldier.json","b8a5125290d7bfa59a9e9f3bb4953b08aa953ba67f9bb5f271c5b3cd566461a0"),
            new CampfireSourceBinding("input-10","1cf42894bb48cf39acaf8a6553c6ca612b65387e","DescentReviewChanges/ReviewBible/data/public/class_playtests/thief.json","9c2896fbf19bd3f1138707db2545b19156341c0a6e9be6a15192b19582068400"),
            new CampfireSourceBinding("genesis-concurrence","3d340e792492b8d4963215f0798e877d4c8dbddf","docs/unity/evidence/2026-12-03-campfire-source-roster/GPT_GENESIS_CONCURRENCE.json","efee696081b1b485304e6a7b55d01b217220c0a6b8ff913e3b5430a8c4ffc7b5"),
        };
        private static readonly CampfireCharacterGenesis[] Builds=CreateBuilds();
        public static int WalkingSpeed(string actor)=>actor==Paladin||actor==Soldier?25:Party.Contains(actor)?30:Enemies.Contains(actor)?40:throw new ArgumentException("Unknown Campfire actor.");
        public static string Size(string actor)=>actor==Thief?"Small":Party.Contains(actor)||Enemies.Contains(actor)?"Medium":throw new ArgumentException("Unknown Campfire actor.");
        public static int Strength(string actor)=>actor==Paladin?18:actor==Cleric?13:actor==Soldier?15:actor==Thief?8:Enemies.Contains(actor)?12:throw new ArgumentException("Unknown Campfire actor.");
        // Initial equipment arithmetic only; later gear changes require the owning projection.
        public static int ArmorClass(string actor)=>actor==Paladin?19:actor==Cleric||actor==Soldier?18:actor==Thief?15:Enemies.Contains(actor)?13:throw new ArgumentException("Unknown Campfire actor.");
        // Base source initiative; no Prepared Ground or encounter roll is implied.
        public static int Initiative(string actor)=>actor==Paladin?0:actor==Cleric?2:actor==Soldier?5:actor==Thief?9:Enemies.Contains(actor)?2:throw new ArgumentException("Unknown Campfire actor.");
        private static CampfireCharacterGenesis[] CreateBuilds()
        {
            return new[] {
                new CampfireCharacterGenesis(Paladin,"campfire.paladin.level4","mountain-dwarf","aethel-city-guard-veteran","mercy-oath","Medium",25,new[] { 17,10,15,8,12,14 },new[] {
                    new CampfireBuildLevel(1,"Paladin",1,10,new[] { 17,10,15,8,12,14 },new[] { 17,10,15,8,12,14 },Array.Empty<string>(),new[] { "paladin.base.lay-on-hands","paladin.base.divine-sense","paladin.base.martial-proficiency","paladin.base.divine-strike","paladin.base.protective-stance","paladin.base.sacred-touch" }),
                    new CampfireBuildLevel(2,"Paladin",2,6,new[] { 17,10,15,8,12,14 },new[] { 17,10,15,8,12,14 },Array.Empty<string>(),new[] { "paladin.base.righteous-challenge","paladin.base.bolstering-presence","paladin.supplement.fighting-style" }),
                    new CampfireBuildLevel(3,"Paladin",3,6,new[] { 17,10,15,8,12,14 },new[] { 17,10,15,8,12,14 },Array.Empty<string>(),new[] { "paladin.supplement.oath-of-mercy.merciful-smite","paladin.supplement.oath-of-mercy.aura-of-mercy","paladin.supplement.oath-of-mercy.blessing-of-the-meek","paladin.supplement.divine-health","paladin.arch.aura-scaling" }),
                    new CampfireBuildLevel(4,"Paladin",4,6,new[] { 17,10,15,8,12,14 },new[] { 18,10,16,8,12,14 },Array.Empty<string>(),Array.Empty<string>()),
                },new[] { "paladin","paladin-oaths","character-creation","character-foundations","ancestry-background","equipment-packages","spell-catalog","input-0","genesis-concurrence" },new[] { "armor.heavy","armor.light","armor.medium","armor.shields","language.common","language.dwarvish","save.cha","save.wis","skill.athletics","skill.insight","skill.intimidation","skill.persuasion","tool.dice-set","tool.land-vehicles","tool.smith-s-tools","weapons.martial","weapons.simple" }),
                new CampfireCharacterGenesis(Cleric,"campfire.cleric.level4","nomadic-human","battlefield-medic","bishop","Medium",30,new[] { 13,14,16,9,17,11 },new[] {
                    new CampfireBuildLevel(1,"Cleric",1,8,new[] { 13,14,16,9,17,11 },new[] { 13,14,16,9,17,11 },new[] { "cleric.base.consecrate","cleric.base.healing-rite","cleric.base.divine-smite","cleric.base.conviction-pool" },new[] { "cleric.engine.divine-favor" }),
                    new CampfireBuildLevel(2,"Cleric",2,5,new[] { 13,14,16,9,17,11 },new[] { 13,14,16,9,17,11 },new[] { "cleric.base.consecrated-ground","cleric.base.sacred-chant" },new[] { "cleric.base.invocation-attunement","cleric.base.radiance.radiance" }),
                    new CampfireBuildLevel(3,"Cleric",3,5,new[] { 13,14,16,9,17,11 },new[] { 13,14,16,9,17,11 },new[] { "cleric.arch.divine-invocation","cleric.arch.aura-of-faith" },Array.Empty<string>()),
                    new CampfireBuildLevel(4,"Cleric",4,5,new[] { 13,14,16,9,17,11 },new[] { 13,14,16,9,18,12 },new[] { "cleric.arch.sermon-of-purpose" },Array.Empty<string>()),
                },new[] { "cleric","class-rules","character-creation","character-foundations","ancestry-background","equipment-packages","spell-catalog","input-0","genesis-concurrence" },new[] { "armor.light","armor.medium","armor.shields","favored-weapon.simple-melee-weapons.mace","language.common","language.dwarvish","save.cha","save.wis","skill.insight","skill.medicine","skill.perception","skill.persuasion","skill.religion","skill.survival","tool.healer-s-kit","tool.herbalism-kit","tool.religious-implements","weapons.simple" }),
                new CampfireCharacterGenesis(Soldier,"campfire.soldier.level4","mountain-dwarf","aethel-city-guard-veteran","commander","Medium",25,new[] { 15,15,16,10,12,8 },new[] {
                    new CampfireBuildLevel(1,"Soldier",1,10,new[] { 15,15,16,10,12,8 },new[] { 15,15,16,10,12,8 },new[] { "soldier.base.covering-fire","soldier.base.warning-shot","soldier.base.shield-trained","soldier.base.tactical-awareness" },new[] { "soldier.base.sniper-shot","soldier.engine.overwatch" }),
                    new CampfireBuildLevel(2,"Soldier",2,6,new[] { 15,15,16,10,12,8 },new[] { 15,15,16,10,12,8 },new[] { "soldier.base.tactical-reposition","soldier.base.steady-aim" },Array.Empty<string>()),
                    new CampfireBuildLevel(3,"Soldier",3,6,new[] { 15,15,16,10,12,8 },new[] { 15,15,16,10,12,8 },new[] { "soldier.arch.tactical-assessment","soldier.arch.suppression-fire" },Array.Empty<string>()),
                    new CampfireBuildLevel(4,"Soldier",4,6,new[] { 15,15,16,10,12,8 },new[] { 15,16,16,10,13,8 },new[] { "soldier.arch.command-step" },Array.Empty<string>()),
                },new[] { "soldier","class-rules","character-creation","character-foundations","ancestry-background","equipment-packages","equipment-catalog","body-equipment","input-0","input-3","input-9","genesis-concurrence" },new[] { "armor.heavy","armor.light","armor.medium","armor.shields","language.common","language.dwarvish","save.con","save.str","skill.athletics","skill.insight","skill.perception","skill.survival","tool.carpenter-s-tools","tool.dice-set","tool.land-vehicles","tool.mason-s-tools","tool.siege-engineer-s-kit","weapons.actual-sidearm-tagged-equipment","weapons.ancestry-battleaxe-handaxe-light-hammer-warhammer","weapons.repeating-heavy-crossbow" }),
                new CampfireCharacterGenesis(Thief,"campfire.thief.level4","shadow-goblin","underworld-escapee","rake","Small",30,new[] { 8,17,15,13,12,11 },new[] {
                    new CampfireBuildLevel(1,"Thief",1,8,new[] { 8,17,15,13,12,11 },new[] { 8,17,15,13,12,11 },new[] { "thief.base.disable-device","thief.base.feint","thief.base.lockpick-mastery","thief.base.apply-poison" },new[] { "thief.engine.sneak-attack","thief.engine.poisoncraft" }),
                    new CampfireBuildLevel(2,"Thief",2,5,new[] { 8,17,15,13,12,11 },new[] { 8,17,15,13,12,11 },new[] { "thief.base.trap-intuition","thief.base.sneak-attack" },Array.Empty<string>()),
                    new CampfireBuildLevel(3,"Thief",3,5,new[] { 8,17,15,13,12,11 },new[] { 8,17,15,13,12,11 },new[] { "thief.arch.vanish","thief.arch.combat-opener" },Array.Empty<string>()),
                    new CampfireBuildLevel(4,"Thief",4,5,new[] { 8,17,15,13,12,11 },new[] { 8,18,16,13,12,11 },new[] { "thief.base.cunning-movement" },Array.Empty<string>()),
                },new[] { "thief","class-rules","character-creation","character-foundations","ancestry-background","equipment-packages","equipment-catalog","equipment-acquisition","spell-catalog","input-0","genesis-concurrence" },new[] { "armor.light","language.common","language.goblin","save.dex","save.int","skill.acrobatics","skill.deception","skill.insight","skill.investigation","skill.perception","skill.sleight-of-hand","skill.stealth","tool.dice-set","tool.disguise-kit","tool.poisoner-s-kit","tool.thieves-tools","weapons.actual-thrown-property-weapons","weapons.daggers","weapons.hand-crossbows","weapons.shortswords" }),
            };
        }
        private sealed class Item
        {
            internal readonly string Owner,Id,Profile,Placement; internal readonly int Count; internal readonly RuleQuantity? SourceMass; internal readonly RuleQuantity Mass;
            internal Item(string owner,string id,string profile,int count,string placement,RuleQuantity? sourceMass,RuleQuantity mass)
            {Owner=owner;Id=id;Profile=profile;Count=count;Placement=placement;SourceMass=sourceMass;Mass=mass;}
        }
        private static readonly Item[] Items=new[] {
            new Item(Paladin,"camp.party.paladin.chain-mail.1","armor-and-shields.chain-mail",1,"Worn",new RuleQuantity(55,1),new RuleQuantity(55,1)),
            new Item(Paladin,"camp.party.paladin.longsword.1","martial-melee-weapons.longsword",1,"HeldOneHand",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Paladin,"camp.party.paladin.shield.1","armor-and-shields.shield",1,"Worn",new RuleQuantity(6,1),new RuleQuantity(6,1)),
            new Item(Paladin,"camp.party.paladin.javelin.1","simple-melee-weapons.javelin",1,"Stowed",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Paladin,"camp.party.paladin.javelin.2","simple-melee-weapons.javelin",1,"Stowed",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Paladin,"camp.party.paladin.javelin.3","simple-melee-weapons.javelin",1,"Stowed",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Paladin,"camp.party.paladin.javelin.4","simple-melee-weapons.javelin",1,"Stowed",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Paladin,"camp.party.paladin.javelin.5","simple-melee-weapons.javelin",1,"Stowed",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Paladin,"camp.party.paladin.amulet.1","holy-symbols.amulet",1,"Worn",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Paladin,"camp.party.paladin.clothes-common.1","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Paladin,"camp.party.paladin.small-narrative-token.1","new.small-narrative-token",1,"Ground",null,new RuleQuantity(1,10)),
            new Item(Paladin,"camp.party.paladin.small-document.1","new.small-document",1,"Ground",null,new RuleQuantity(1,50)),
            new Item(Paladin,"camp.party.paladin.manacles.1","adventuring-gear.manacles",1,"Ground",new RuleQuantity(6,1),new RuleQuantity(6,1)),
            new Item(Paladin,"camp.party.paladin.pouch.1","adventuring-gear.pouch",1,"Ground",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Paladin,"camp.party.paladin.backpack.1","adventuring-gear.backpack",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Paladin,"camp.party.paladin.blanket.1","adventuring-gear.blanket",1,"Ground",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Paladin,"camp.party.paladin.candle.1","adventuring-gear.candle",10,"Ground",null,new RuleQuantity(1,1)),
            new Item(Paladin,"camp.party.paladin.tinderbox.1","adventuring-gear.tinderbox",1,"Ground",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Paladin,"camp.party.paladin.alms-box.1","new.alms-box",1,"Ground",null,new RuleQuantity(1,1)),
            new Item(Paladin,"camp.party.paladin.incense-block.1","new.incense-block",2,"Ground",null,new RuleQuantity(1,25)),
            new Item(Paladin,"camp.party.paladin.censer.1","new.censer",1,"Ground",null,new RuleQuantity(1,1)),
            new Item(Paladin,"camp.party.paladin.vestments.1","new.vestments",1,"Ground",null,new RuleQuantity(4,1)),
            new Item(Paladin,"camp.party.paladin.rations-1-day.1","adventuring-gear.rations-1-day",2,"Ground",new RuleQuantity(4,1),new RuleQuantity(4,1)),
            new Item(Paladin,"camp.party.paladin.waterskin.1","adventuring-gear.waterskin",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Cleric,"camp.party.cleric.scale-mail.1","armor-and-shields.scale-mail",1,"Worn",new RuleQuantity(45,1),new RuleQuantity(45,1)),
            new Item(Cleric,"camp.party.cleric.mace.1","simple-melee-weapons.mace",1,"Stowed",new RuleQuantity(4,1),new RuleQuantity(4,1)),
            new Item(Cleric,"camp.party.cleric.shield.1","armor-and-shields.shield",1,"Worn",new RuleQuantity(6,1),new RuleQuantity(6,1)),
            new Item(Cleric,"camp.party.cleric.amulet.1","holy-symbols.amulet",1,"Worn",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.clothes-common.1","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Cleric,"camp.party.cleric.healer-s-kit.1","adventuring-gear.healer-s-kit",1,"Carried",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Cleric,"camp.party.cleric.small-narrative-token.1","new.small-narrative-token",1,"Ground",null,new RuleQuantity(1,10)),
            new Item(Cleric,"camp.party.cleric.journal.1","new.journal",1,"Ground",null,new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.pouch.1","adventuring-gear.pouch",1,"Ground",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.backpack.1","adventuring-gear.backpack",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Cleric,"camp.party.cleric.blanket.1","adventuring-gear.blanket",1,"Ground",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Cleric,"camp.party.cleric.candle.1","adventuring-gear.candle",10,"Ground",null,new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.tinderbox.1","adventuring-gear.tinderbox",1,"Ground",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.alms-box.1","new.alms-box",1,"Ground",null,new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.incense-block.1","new.incense-block",2,"Ground",null,new RuleQuantity(1,25)),
            new Item(Cleric,"camp.party.cleric.censer.1","new.censer",1,"Ground",null,new RuleQuantity(1,1)),
            new Item(Cleric,"camp.party.cleric.vestments.1","new.vestments",1,"Ground",null,new RuleQuantity(4,1)),
            new Item(Cleric,"camp.party.cleric.rations-1-day.1","adventuring-gear.rations-1-day",2,"Ground",new RuleQuantity(4,1),new RuleQuantity(4,1)),
            new Item(Cleric,"camp.party.cleric.waterskin.1","adventuring-gear.waterskin",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Soldier,"camp.party.soldier.chain-mail.1","armor-and-shields.chain-mail",1,"Worn",new RuleQuantity(55,1),new RuleQuantity(55,1)),
            new Item(Soldier,"camp.party.soldier.dagger.1","simple-melee-weapons.dagger",1,"Stowed",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Soldier,"camp.party.soldier.shield.1","armor-and-shields.shield",1,"Worn",new RuleQuantity(6,1),new RuleQuantity(6,1)),
            new Item(Soldier,"camp.party.soldier.case-crossbow-bolt.1","adventuring-gear.case-crossbow-bolt",1,"Carried",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Soldier,"camp.party.soldier.clothes-common.1","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Soldier,"camp.party.soldier.small-narrative-token.1","new.small-narrative-token",1,"Carried",null,new RuleQuantity(1,10)),
            new Item(Soldier,"camp.party.soldier.pouch.1","adventuring-gear.pouch",1,"Carried",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Soldier,"camp.party.soldier.manacles.1","adventuring-gear.manacles",1,"Ground",new RuleQuantity(6,1),new RuleQuantity(6,1)),
            new Item(Soldier,"camp.party.soldier.small-document.1","new.small-document",1,"Ground",null,new RuleQuantity(1,50)),
            new Item(Soldier,"camp.party.soldier.backpack.1","adventuring-gear.backpack",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Soldier,"camp.party.soldier.crowbar.1","adventuring-gear.crowbar",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Soldier,"camp.party.soldier.hammer.1","adventuring-gear.hammer",1,"Ground",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Soldier,"camp.party.soldier.piton.1","adventuring-gear.piton",10,"Ground",new RuleQuantity(5,2),new RuleQuantity(5,2)),
            new Item(Soldier,"camp.party.soldier.torch.1","adventuring-gear.torch",10,"Ground",new RuleQuantity(10,1),new RuleQuantity(10,1)),
            new Item(Soldier,"camp.party.soldier.tinderbox.1","adventuring-gear.tinderbox",1,"Ground",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Soldier,"camp.party.soldier.rations-1-day.1","adventuring-gear.rations-1-day",10,"Ground",new RuleQuantity(20,1),new RuleQuantity(20,1)),
            new Item(Soldier,"camp.party.soldier.waterskin.1","adventuring-gear.waterskin",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Soldier,"camp.party.soldier.rope-hempen-50-feet.1","adventuring-gear.rope-hempen-50-feet",1,"Ground",new RuleQuantity(10,1),new RuleQuantity(10,1)),
            new Item(Thief,"camp.party.thief.leather.1","armor-and-shields.leather",1,"Worn",new RuleQuantity(10,1),new RuleQuantity(10,1)),
            new Item(Thief,"camp.party.thief.shortsword.1","martial-melee-weapons.shortsword",1,"HeldOneHand",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Thief,"camp.party.thief.dagger.1","simple-melee-weapons.dagger",1,"Stowed",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Thief,"camp.party.thief.dagger.2","simple-melee-weapons.dagger",1,"Stowed",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Thief,"camp.party.thief.thieves-tools.1","tools.thieves-tools",1,"Carried",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Thief,"camp.party.thief.class-token.1","new.class-token",1,"Carried",null,new RuleQuantity(1,10)),
            new Item(Thief,"camp.party.thief.small-narrative-token.1","new.small-narrative-token",1,"Carried",null,new RuleQuantity(1,10)),
            new Item(Thief,"camp.party.thief.clothes-common.1","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Thief,"camp.party.thief.hooded-cloak.1","new.hooded-cloak",1,"Worn",null,new RuleQuantity(2,1)),
            new Item(Thief,"camp.party.thief.pouch.1","adventuring-gear.pouch",1,"Carried",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Thief,"camp.party.thief.poisoner-s-kit.1","tools.poisoner-s-kit",1,"Carried",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Thief,"camp.party.thief.glass-vial.1","alchemical-containers.glass-vial",1,"Carried",null,new RuleQuantity(1,10)),
            new Item(Thief,"camp.party.thief.glass-vial.2","alchemical-containers.glass-vial",1,"Carried",null,new RuleQuantity(1,10)),
            new Item(Thief,"camp.party.thief.glass-vial.3","alchemical-containers.glass-vial",1,"Carried",null,new RuleQuantity(1,10)),
            new Item(Thief,"camp.party.thief.disguise-kit.1","tools.disguise-kit",1,"Ground",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Thief,"camp.party.thief.backpack.1","adventuring-gear.backpack",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Thief,"camp.party.thief.ball-bearings-bag-of-1-000.1","adventuring-gear.ball-bearings-bag-of-1-000",1,"Ground",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Thief,"camp.party.thief.string-10-feet.1","new.string-10-feet",1,"Ground",null,new RuleQuantity(1,50)),
            new Item(Thief,"camp.party.thief.bell.1","adventuring-gear.bell",1,"Ground",null,new RuleQuantity(1,50)),
            new Item(Thief,"camp.party.thief.candle.1","adventuring-gear.candle",5,"Ground",null,new RuleQuantity(1,2)),
            new Item(Thief,"camp.party.thief.crowbar.1","adventuring-gear.crowbar",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Thief,"camp.party.thief.hammer.1","adventuring-gear.hammer",1,"Ground",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item(Thief,"camp.party.thief.piton.1","adventuring-gear.piton",10,"Ground",new RuleQuantity(5,2),new RuleQuantity(5,2)),
            new Item(Thief,"camp.party.thief.lantern-hooded.1","adventuring-gear.lantern-hooded",1,"Ground",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Thief,"camp.party.thief.oil-flask.1","adventuring-gear.oil-flask",2,"Ground",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item(Thief,"camp.party.thief.rations-1-day.1","adventuring-gear.rations-1-day",5,"Ground",new RuleQuantity(10,1),new RuleQuantity(10,1)),
            new Item(Thief,"camp.party.thief.tinderbox.1","adventuring-gear.tinderbox",1,"Ground",new RuleQuantity(1,1),new RuleQuantity(1,1)),
            new Item(Thief,"camp.party.thief.waterskin.1","adventuring-gear.waterskin",1,"Ground",new RuleQuantity(5,1),new RuleQuantity(5,1)),
            new Item(Thief,"camp.party.thief.rope-hempen-50-feet.1","adventuring-gear.rope-hempen-50-feet",1,"Ground",new RuleQuantity(10,1),new RuleQuantity(10,1)),
            new Item("camp.deep-dwarf.01","camp.deep-dwarf.01.warhammer","martial-melee-weapons.warhammer",1,"HeldTwoHands",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item("camp.deep-dwarf.01","camp.deep-dwarf.01.clothes-common","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item("camp.deep-dwarf.02","camp.deep-dwarf.02.warhammer","martial-melee-weapons.warhammer",1,"HeldTwoHands",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item("camp.deep-dwarf.02","camp.deep-dwarf.02.clothes-common","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item("camp.deep-dwarf.03","camp.deep-dwarf.03.warhammer","martial-melee-weapons.warhammer",1,"HeldTwoHands",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item("camp.deep-dwarf.03","camp.deep-dwarf.03.clothes-common","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item("camp.deep-dwarf.04","camp.deep-dwarf.04.warhammer","martial-melee-weapons.warhammer",1,"HeldTwoHands",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item("camp.deep-dwarf.04","camp.deep-dwarf.04.clothes-common","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item("camp.deep-dwarf.05","camp.deep-dwarf.05.warhammer","martial-melee-weapons.warhammer",1,"HeldTwoHands",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item("camp.deep-dwarf.05","camp.deep-dwarf.05.clothes-common","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
            new Item("camp.deep-dwarf.06","camp.deep-dwarf.06.warhammer","martial-melee-weapons.warhammer",1,"HeldTwoHands",new RuleQuantity(2,1),new RuleQuantity(2,1)),
            new Item("camp.deep-dwarf.06","camp.deep-dwarf.06.clothes-common","adventuring-gear.clothes-common",1,"Worn",new RuleQuantity(3,1),new RuleQuantity(3,1)),
        };
        private static List<CampfireInitialAllocation> DeclaredAllocations(RepeatingCrossbowRecord weapon,AmmunitionLotRecord ammunition)
        {
            var rows=new List<CampfireInitialAllocation>();
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.1",Paladin,"CurrentHp","life.hp",new RuleQuantity(40),"hp","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.2",Paladin,"AvailableHitDice","hit-dice.d10",new RuleQuantity(4),"die","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.3",Paladin,"InitialResource","resonance",new RuleQuantity(4),"point","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.4",Paladin,"InitialResource","paladin.lay-on-hands",new RuleQuantity(20),"point","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.5",Paladin,"NamedClassCapability","class.paladin.lay-on-hands",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.6",Paladin,"NamedClassCapability","class.paladin.divine-sense",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.7",Paladin,"NamedClassCapability","class.paladin.martial-proficiency",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.8",Paladin,"NamedClassCapability","class.paladin.divine-strike",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.9",Paladin,"NamedClassCapability","class.paladin.protective-stance",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.10",Paladin,"NamedClassCapability","class.paladin.sacred-touch",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.11",Paladin,"NamedClassCapability","class.paladin.righteous-challenge",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.12",Paladin,"NamedClassCapability","class.paladin.bolstering-presence",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.13",Paladin,"NamedClassCapability","class.paladin.defense",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.14",Paladin,"NamedClassCapability","class.paladin.divine-smite-pricing",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.15",Paladin,"NamedClassCapability","class.paladin.mercy-oath",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.16",Paladin,"NamedClassCapability","class.paladin.merciful-smite",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.17",Paladin,"NamedClassCapability","class.paladin.aura-of-mercy",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.18",Paladin,"NamedClassCapability","class.paladin.blessing-of-the-meek",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.19",Paladin,"NamedClassCapability","class.paladin.divine-health",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.20",Paladin,"NamedClassCapability","class.paladin.str-1",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.21",Paladin,"NamedClassCapability","class.paladin.con-1",new RuleQuantity(1),"declaration","input-0","camp.party.paladin.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.22",Paladin,"KnownSpell","arcane-ward",new RuleQuantity(1),"spell","spell-catalog","camp.party.paladin.level.2","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.23",Paladin,"KnownSpell","guidance",new RuleQuantity(1),"spell","spell-catalog","camp.party.paladin.level.2","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.24",Paladin,"KnownSpell","sanctuary",new RuleQuantity(1),"spell","spell-catalog","camp.party.paladin.level.2","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.25",Paladin,"KnownSpell","detect-magic",new RuleQuantity(1),"spell","spell-catalog","camp.party.paladin.level.2","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.26",Paladin,"KnownSpell","paladin.supplement.oath-of-mercy.blessing-of-the-meek",new RuleQuantity(1),"spell","paladin-oaths","camp.party.paladin.level.3","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.27",Paladin,"KnownSpell","purify-food-and-drink",new RuleQuantity(1),"spell","spell-catalog","camp.party.paladin.level.4","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.28",Paladin,"AncestryCapability","dwarven-resilience-poison-save-advantage-and-poison-damage-resistance",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.29",Paladin,"AncestryCapability","battleaxe-handaxe-light-hammer-warhammer-training",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.30",Paladin,"AncestryCapability","one-actual-smith-brewer-mason-tool-choice",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.31",Paladin,"AncestryCapability","stonecunning-int-history-stonework-origin-check-uses-scoped-double-pb",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.32",Paladin,"AncestryCapability","heavy-armor-does-not-reduce-speed-no-load-exemption",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.33",Paladin,"AncestryCapability","light-and-medium-armor-training",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.34",Paladin,"AncestryCapability","mountain-born-high-altitude-cold-climate-adaptation-within-source-scope",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.35",Paladin,"AncestryCapability","mountaineer-advantage-on-str-athletics-rocky-terrain-climbing",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.allocation.36",Paladin,"BackgroundCapability","watchman-s-eye",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.paladin.coins",Paladin,"Coins","coin.gp",new RuleQuantity(10),"coin","input-0","","Ground"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.1",Cleric,"CurrentHp","life.hp",new RuleQuantity(35),"hp","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.2",Cleric,"AvailableHitDice","hit-dice.d8",new RuleQuantity(4),"die","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.3",Cleric,"InitialResource","resonance",new RuleQuantity(9),"point","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.4",Cleric,"InitialResource","cleric.conviction",new RuleQuantity(5),"point","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.5",Cleric,"NamedClassCapability","class.cleric.consecrate",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.6",Cleric,"NamedClassCapability","class.cleric.healing-rite",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.7",Cleric,"NamedClassCapability","class.cleric.divine-smite",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.8",Cleric,"NamedClassCapability","class.cleric.conviction-pool",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.9",Cleric,"NamedClassCapability","class.cleric.consecrated-ground",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.10",Cleric,"NamedClassCapability","class.cleric.sacred-chant",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.11",Cleric,"NamedClassCapability","class.cleric.invocation-attunement-radiance",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.12",Cleric,"NamedClassCapability","class.cleric.bishop",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.13",Cleric,"NamedClassCapability","class.cleric.divine-invocation",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.14",Cleric,"NamedClassCapability","class.cleric.aura-of-faith",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.15",Cleric,"NamedClassCapability","class.cleric.sermon-of-purpose",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.16",Cleric,"NamedClassCapability","class.cleric.wis-1",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.17",Cleric,"NamedClassCapability","class.cleric.cha-1",new RuleQuantity(1),"declaration","input-0","camp.party.cleric.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.18",Cleric,"KnownSpell","arcane-ward",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.1","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.19",Cleric,"KnownSpell","guidance",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.1","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.20",Cleric,"KnownSpell","spare-the-dying",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.1","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.21",Cleric,"KnownSpell","sanctuary",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.1","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.22",Cleric,"KnownSpell","purify-food-and-drink",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.1","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.23",Cleric,"KnownSpell","detect-magic",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.2","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.24",Cleric,"KnownSpell","dispel-magic-lesser",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.3","rank.2"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.25",Cleric,"KnownSpell","sense-magic",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.4","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.26",Cleric,"KnownSpell","shield",new RuleQuantity(1),"spell","spell-catalog","camp.party.cleric.level.4","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.27",Cleric,"AncestryCapability","human-versatility-perception",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.28",Cleric,"AncestryCapability","extra-language-dwarvish",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.29",Cleric,"AncestryCapability","environmental-adaptation-extreme-heat-cold-saving-throw-advantage",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.30",Cleric,"AncestryCapability","survival-instinct-survival",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.31",Cleric,"AncestryCapability","wayfinder-knows-north-and-advantage-on-survival-to-avoid-getting-lost",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.32",Cleric,"BackgroundCapability","trauma-response",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.allocation.33",Cleric,"FixedFavoredWeapon","simple-melee-weapons.mace",new RuleQuantity(1),"choice","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.cleric.coins",Cleric,"Coins","coin.gp",new RuleQuantity(10),"coin","input-0","","Ground"));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.1",Soldier,"CurrentHp","life.hp",new RuleQuantity(40),"hp","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.2",Soldier,"AvailableHitDice","hit-dice.d10",new RuleQuantity(4),"die","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.5",Soldier,"NamedClassCapability","class.soldier.automatic-overwatch-engine",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.6",Soldier,"NamedClassCapability","class.soldier.covering-fire",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.7",Soldier,"NamedClassCapability","class.soldier.warning-shot",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.8",Soldier,"NamedClassCapability","class.soldier.shield-trained",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.9",Soldier,"NamedClassCapability","class.soldier.tactical-awareness",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.10",Soldier,"NamedClassCapability","class.soldier.automatic-sniper-shot-soldier-base-sniper-shot",new RuleQuantity(1),"declaration","input-3","camp.party.soldier.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.11",Soldier,"NamedClassCapability","class.soldier.tactical-reposition",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.12",Soldier,"NamedClassCapability","class.soldier.steady-aim",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.13",Soldier,"NamedClassCapability","class.soldier.commander",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.14",Soldier,"NamedClassCapability","class.soldier.tactical-assessment",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.15",Soldier,"NamedClassCapability","class.soldier.suppression-fire",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.16",Soldier,"NamedClassCapability","class.soldier.command-step",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.17",Soldier,"NamedClassCapability","class.soldier.dex-1",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.18",Soldier,"NamedClassCapability","class.soldier.wis-1",new RuleQuantity(1),"declaration","input-0","camp.party.soldier.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.19",Soldier,"AncestryCapability","dwarven-resilience-poison-save-advantage-and-poison-damage-resistance",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.20",Soldier,"AncestryCapability","battleaxe-handaxe-light-hammer-warhammer-training",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.21",Soldier,"AncestryCapability","one-actual-smith-brewer-mason-tool-choice",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.22",Soldier,"AncestryCapability","stonecunning-int-history-stonework-origin-check-uses-scoped-double-pb",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.23",Soldier,"AncestryCapability","heavy-armor-does-not-reduce-speed-no-load-exemption",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.24",Soldier,"AncestryCapability","light-and-medium-armor-training",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.25",Soldier,"AncestryCapability","mountain-born-high-altitude-cold-climate-adaptation-within-source-scope",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.26",Soldier,"AncestryCapability","mountaineer-advantage-on-str-athletics-rocky-terrain-climbing",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.27",Soldier,"BackgroundCapability","watchman-s-eye",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            // input-0 and input-3 identify the underlying weapon and finite stock.
            // Only the selected TEST_ONLY profile supplies the alternate issue and split.
            bool tenShot=weapon.ProfileId==CampfireTenShotProfile.WeaponProfileId;
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.28",Soldier,"PhysicalItem",weapon.ProfileId,
                new RuleQuantity(1),"item","input-0",tenShot?weapon.Id:"",weapon.GripHands==2?"HeldTwoHands":"HeldOneHand"));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.29",Soldier,"Ammunition",ammunition.ProfileId,
                new RuleQuantity(ammunition.AvailableQuantity),"bolt","input-3",tenShot?ammunition.Id:"","Reserve"));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.allocation.30",Soldier,"Magazine",weapon.ProfileId,
                new RuleQuantity(weapon.LoadedBoltLots.Count),"bolt",tenShot?"input-3":"genesis-concurrence",tenShot?ammunition.Id:"",tenShot?"Loaded":""));
            rows.Add(new CampfireInitialAllocation("camp.party.soldier.coins",Soldier,"Coins","coin.gp",new RuleQuantity(9),"coin","input-0","","Ground"));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.1",Thief,"CurrentHp","life.hp",new RuleQuantity(35),"hp","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.2",Thief,"AvailableHitDice","hit-dice.d8",new RuleQuantity(4),"die","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.3",Thief,"InitialResource","resonance",new RuleQuantity(3),"point","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.4",Thief,"PreparationCapacity","prepared-poison-doses",new RuleQuantity(3),"dose","thief","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.5",Thief,"NamedClassCapability","class.thief.automatic-sneak-attack",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.6",Thief,"NamedClassCapability","class.thief.automatic-tier-i-recipe-knowledge",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.7",Thief,"NamedClassCapability","class.thief.disable-device",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.8",Thief,"NamedClassCapability","class.thief.feint",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.9",Thief,"NamedClassCapability","class.thief.lockpick-mastery",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.10",Thief,"NamedClassCapability","class.thief.apply-poison",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.1",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.11",Thief,"NamedClassCapability","class.thief.trap-intuition",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.12",Thief,"NamedClassCapability","class.thief.sneak-attack-upgrade",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.2",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.13",Thief,"NamedClassCapability","class.thief.rake",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.14",Thief,"NamedClassCapability","class.thief.vanish",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.15",Thief,"NamedClassCapability","class.thief.combat-opener",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.3",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.16",Thief,"NamedClassCapability","class.thief.cunning-movement",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.17",Thief,"NamedClassCapability","class.thief.dex-1",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.18",Thief,"NamedClassCapability","class.thief.con-1",new RuleQuantity(1),"declaration","input-0","camp.party.thief.level.4",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.19",Thief,"KnownSpell","minor-illusion",new RuleQuantity(1),"spell","spell-catalog","camp.party.thief.level.1","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.20",Thief,"KnownSpell","spare-the-dying",new RuleQuantity(1),"spell","spell-catalog","camp.party.thief.level.1","rank.0"));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.21",Thief,"KnownSpell","disguise-self",new RuleQuantity(1),"spell","spell-catalog","camp.party.thief.level.3","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.22",Thief,"KnownSpell","mirror-image",new RuleQuantity(1),"spell","spell-catalog","camp.party.thief.level.3","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.23",Thief,"KnownSpell","silent-image",new RuleQuantity(1),"spell","spell-catalog","camp.party.thief.level.4","rank.1"));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.24",Thief,"AncestryCapability","nimble-escape-bonus-action-hide-disengage-uses-actual-allowance",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.25",Thief,"AncestryCapability","fury-of-small-4-one-eligible-damage-packet-vs-larger-creature-1-sr-or-lr",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.26",Thief,"AncestryCapability","shadow-stealth-stealth-proficiency-and-dim-dark-bonus-action-hide",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.27",Thief,"AncestryCapability","superior-darkvision-replaces60-with120ft",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.28",Thief,"AncestryCapability","shadow-goblin.shadow-blend",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.29",Thief,"BackgroundCapability","criminal-network",new RuleQuantity(1),"declaration","ancestry-source-bindings","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.30",Thief,"KnownPoisonFormula","poison.bloodleech",new RuleQuantity(1),"formula","thief","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.31",Thief,"KnownPoisonFormula","poison.crippler",new RuleQuantity(1),"formula","thief","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.32",Thief,"KnownPoisonFormula","poison.venombite",new RuleQuantity(1),"formula","thief","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.33",Thief,"KnownPoisonFormula","poison.mindburn",new RuleQuantity(1),"formula","thief","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.allocation.34",Thief,"PreparedPoison","all-poison-doses",new RuleQuantity(0),"dose","genesis-concurrence","",""));
            rows.Add(new CampfireInitialAllocation("camp.party.thief.coins",Thief,"Coins","coin.gp",new RuleQuantity(10),"coin","input-0","","Ground"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.hp","camp.deep-dwarf.01","CurrentHp","life.hp",new RuleQuantity(68),"hp","genesis-concurrence"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.common.understand","camp.deep-dwarf.01","Language","Common",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.common.speak","camp.deep-dwarf.01","Language","Common",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.common.read","camp.deep-dwarf.01","Language","Common",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.common.write","camp.deep-dwarf.01","Language","Common",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.dwarvish.understand","camp.deep-dwarf.01","Language","Dwarvish",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.dwarvish.speak","camp.deep-dwarf.01","Language","Dwarvish",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.dwarvish.read","camp.deep-dwarf.01","Language","Dwarvish",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.language.dwarvish.write","camp.deep-dwarf.01","Language","Dwarvish",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.01.prepared-ground","camp.deep-dwarf.01","NamedCreatureCapability","deep-dwarf.prepared-ground",new RuleQuantity(1),"declaration","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.hp","camp.deep-dwarf.02","CurrentHp","life.hp",new RuleQuantity(68),"hp","genesis-concurrence"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.common.understand","camp.deep-dwarf.02","Language","Common",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.common.speak","camp.deep-dwarf.02","Language","Common",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.common.read","camp.deep-dwarf.02","Language","Common",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.common.write","camp.deep-dwarf.02","Language","Common",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.dwarvish.understand","camp.deep-dwarf.02","Language","Dwarvish",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.dwarvish.speak","camp.deep-dwarf.02","Language","Dwarvish",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.dwarvish.read","camp.deep-dwarf.02","Language","Dwarvish",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.language.dwarvish.write","camp.deep-dwarf.02","Language","Dwarvish",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.02.prepared-ground","camp.deep-dwarf.02","NamedCreatureCapability","deep-dwarf.prepared-ground",new RuleQuantity(1),"declaration","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.hp","camp.deep-dwarf.03","CurrentHp","life.hp",new RuleQuantity(68),"hp","genesis-concurrence"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.common.understand","camp.deep-dwarf.03","Language","Common",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.common.speak","camp.deep-dwarf.03","Language","Common",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.common.read","camp.deep-dwarf.03","Language","Common",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.common.write","camp.deep-dwarf.03","Language","Common",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.dwarvish.understand","camp.deep-dwarf.03","Language","Dwarvish",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.dwarvish.speak","camp.deep-dwarf.03","Language","Dwarvish",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.dwarvish.read","camp.deep-dwarf.03","Language","Dwarvish",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.language.dwarvish.write","camp.deep-dwarf.03","Language","Dwarvish",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.03.prepared-ground","camp.deep-dwarf.03","NamedCreatureCapability","deep-dwarf.prepared-ground",new RuleQuantity(1),"declaration","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.hp","camp.deep-dwarf.04","CurrentHp","life.hp",new RuleQuantity(68),"hp","genesis-concurrence"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.common.understand","camp.deep-dwarf.04","Language","Common",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.common.speak","camp.deep-dwarf.04","Language","Common",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.common.read","camp.deep-dwarf.04","Language","Common",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.common.write","camp.deep-dwarf.04","Language","Common",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.dwarvish.understand","camp.deep-dwarf.04","Language","Dwarvish",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.dwarvish.speak","camp.deep-dwarf.04","Language","Dwarvish",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.dwarvish.read","camp.deep-dwarf.04","Language","Dwarvish",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.language.dwarvish.write","camp.deep-dwarf.04","Language","Dwarvish",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.04.prepared-ground","camp.deep-dwarf.04","NamedCreatureCapability","deep-dwarf.prepared-ground",new RuleQuantity(1),"declaration","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.hp","camp.deep-dwarf.05","CurrentHp","life.hp",new RuleQuantity(68),"hp","genesis-concurrence"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.common.understand","camp.deep-dwarf.05","Language","Common",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.common.speak","camp.deep-dwarf.05","Language","Common",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.common.read","camp.deep-dwarf.05","Language","Common",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.common.write","camp.deep-dwarf.05","Language","Common",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.dwarvish.understand","camp.deep-dwarf.05","Language","Dwarvish",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.dwarvish.speak","camp.deep-dwarf.05","Language","Dwarvish",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.dwarvish.read","camp.deep-dwarf.05","Language","Dwarvish",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.language.dwarvish.write","camp.deep-dwarf.05","Language","Dwarvish",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.05.prepared-ground","camp.deep-dwarf.05","NamedCreatureCapability","deep-dwarf.prepared-ground",new RuleQuantity(1),"declaration","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.hp","camp.deep-dwarf.06","CurrentHp","life.hp",new RuleQuantity(68),"hp","genesis-concurrence"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.common.understand","camp.deep-dwarf.06","Language","Common",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.common.speak","camp.deep-dwarf.06","Language","Common",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.common.read","camp.deep-dwarf.06","Language","Common",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.common.write","camp.deep-dwarf.06","Language","Common",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.dwarvish.understand","camp.deep-dwarf.06","Language","Dwarvish",new RuleQuantity(1),"understand","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.dwarvish.speak","camp.deep-dwarf.06","Language","Dwarvish",new RuleQuantity(1),"speak","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.dwarvish.read","camp.deep-dwarf.06","Language","Dwarvish",new RuleQuantity(1),"read","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.language.dwarvish.write","camp.deep-dwarf.06","Language","Dwarvish",new RuleQuantity(1),"write","input-4"));
            rows.Add(new CampfireInitialAllocation("camp.deep-dwarf.06.prepared-ground","camp.deep-dwarf.06","NamedCreatureCapability","deep-dwarf.prepared-ground",new RuleQuantity(1),"declaration","input-4"));
            // Packet initial-state clause: these uses have not been expended. Capacity and
            // source reset declarations remain distinct; no rest or active effect is created.
            foreach(var use in InitialUses) {
                rows.Add(new CampfireInitialAllocation(use.FundingId,use.ActorId,"InitialLimitedUse",use.ResourceId,
                    new RuleQuantity(use.InitialAmount),"use","input-0"));
                string reset=use.ResourceId=="paladin.base.divine-sense"?"long-rest"
                    :use.ResourceId.StartsWith("ancestry.",StringComparison.Ordinal)?"short-or-long-rest":"short-rest";
                string binding=use.ActorId==Paladin?"paladin":use.ResourceId.StartsWith("ancestry.",StringComparison.Ordinal)?"ancestry-source-bindings":"thief";
                rows.Add(new CampfireInitialAllocation(use.FundingId+".reset",use.ActorId,"UseResetDeclaration",use.ResourceId,
                    new RuleQuantity(1),"declaration",binding,"",reset));
            }
            rows.Add(new CampfireInitialAllocation(Paladin+".challenge-capacity",Paladin,"EncounterUseCapacity","paladin.base.righteous-challenge",
                new RuleQuantity(1),"use","paladin"));
            foreach(var actor in Party.Concat(Enemies)) {
                rows.Add(new CampfireInitialAllocation(actor+".body-hands",actor,"BodyFact","usable-hands",new RuleQuantity(2),"hand",Party.Contains(actor)?"input-0":"input-4"));
                int range=actor==Paladin||actor==Soldier?60:actor==Thief?120:0;
                rows.Add(new CampfireInitialAllocation(actor+".darkvision",actor,"SenseRange","darkvision",new RuleQuantity(range),"foot",Party.Contains(actor)?"ancestry-source-bindings":"input-4"));
            }
            return rows;
        }
        private static readonly CampfireResourcePoolRecord[] InitialUses=new[] {
            new CampfireResourcePoolRecord(Paladin,"paladin.base.divine-sense",2,2,Paladin+".initial-divine-sense",2),
            new CampfireResourcePoolRecord(Paladin,"paladin.base.protective-stance",1,1,Paladin+".initial-protective-stance",1),
            new CampfireResourcePoolRecord(Paladin,"paladin.base.bolstering-presence",1,1,Paladin+".initial-bolstering-presence",1),
            new CampfireResourcePoolRecord(Thief,"thief.arch.vanish",1,1,Thief+".initial-vanish",1),
            new CampfireResourcePoolRecord(Thief,"ancestry.goblin.fury-of-the-small",1,1,Thief+".initial-fury-of-small",1),
            new CampfireResourcePoolRecord(Thief,"ancestry.shadow-goblin.shadow-blend",1,1,Thief+".initial-shadow-blend",1)
        };
        /// <summary>Genesis is legal only for a fresh selected snapshot. No reload, rest, level-up or preparation receipt is synthesized.</summary>
        public static void PopulateGenesis(Snapshot s)
        {
            if(s==null||s.Revision!=0||s.CampfireGenesis!=null||s.Receipts.Length!=0
                ||!s.Actors.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(Party.Concat(Enemies).OrderBy(x=>x,StringComparer.Ordinal)))
                throw new ArgumentException("Campfire genesis requires the exact fresh ten-actor snapshot.");
            // Genesis does not exist yet, so select by the policy's fingerprint.
            // Never remove equipment or transfer ammunition on a restored actor.
            bool tenShot=CampfireTenShotProfile.SelectedFingerprint(s.ContentFingerprint);
            var issued=tenShot?Items.Where(x=>x.Id!="camp.party.soldier.shield.1").ToArray():Items;
            var soldier=s.Actors.Single(x=>x.Id==Soldier);
            var weapon=new RepeatingCrossbowRecord(SoldierWeaponId,tenShot?CampfireTenShotProfile.WeaponProfileId:"new.repeating-heavy-crossbow",
                Soldier,Soldier,Soldier,tenShot?2:1,soldier.X,soldier.Y,Enumerable.Repeat(SoldierAmmoLotId,tenShot?10:0).ToArray());
            var ammunition=new AmmunitionLotRecord(SoldierAmmoLotId,"ammunition.bolt.standard.v1",Soldier,Soldier,
                30,30-weapon.LoadedBoltLots.Count,true);
            var allocations=DeclaredAllocations(weapon,ammunition);
            var portable=new List<PortableEquipmentRecord>();var lots=new List<ResourceLot>();
            var inventory=new List<InventoryLotRecord>();var vessels=new List<WaterVesselRecord>();var contents=new List<VesselContentRecord>();
            string ground="ground.0.0";
            void Lot(string id,string owner,string unit,RuleQuantity quantity,string location,NutritionKind nutrition,InventoryAccess access)
            {
                lots.Add(new ResourceLot(id,unit,quantity,location,owner));
                inventory.Add(new InventoryLotRecord(id,"",owner,quantity,s.RuleClock,nutrition,null,access));
            }
            foreach(var item in issued) {
                bool cached=item.Placement=="Ground",worn=item.Placement=="Worn";
                var place=cached?PortablePlacement.Ground:worn?PortablePlacement.Worn:PortablePlacement.Carried;
                string location=cached?ground:item.Owner;
                allocations.Add(new CampfireInitialAllocation(item.Id+".allocation",item.Owner,"PhysicalItem",item.Profile,
                    new RuleQuantity(item.Count),"item","equipment-catalog",item.Id,item.Placement));
                if(item.Profile=="adventuring-gear.waterskin") {
                    vessels.Add(new WaterVesselRecord(item.Id,WaterVesselProfile.Waterskin,item.Owner,location,item.Owner));
                    string water=item.Id+".water";
                    Lot(water,item.Owner,"water-pint",new RuleQuantity(4),item.Id,NutritionKind.WaterPints,InventoryAccess.Stowed);
                    contents.Add(new VesselContentRecord(water,item.Id));
                    portable.Add(new PortableEquipmentRecord(item.Id,item.Profile,item.Owner,item.Owner,"",place,
                        PortableLinkKind.WaterVessel,item.Id,PortableMassBasis.Fixed,new RuleQuantity(1),new RuleQuantity(1)));
                    portable.Add(new PortableEquipmentRecord(water+".portable","water",item.Owner,item.Owner,item.Id,PortablePlacement.Contained,
                        PortableLinkKind.InventoryLot,water,PortableMassBasis.WaterPints,new RuleQuantity(4),null));
                    allocations.Add(new CampfireInitialAllocation(water+".allocation",item.Owner,"Water","water",new RuleQuantity(4),"pint","equipment-catalog",item.Id,"Contained"));
                } else if(item.Profile=="adventuring-gear.rations-1-day") {
                    string food=item.Id+".food";
                    Lot(food,item.Owner,"food-pound",item.Mass,location,NutritionKind.FoodPounds,cached?InventoryAccess.Ground:InventoryAccess.Stowed);
                    portable.Add(new PortableEquipmentRecord(item.Id,item.Profile,item.Owner,item.Owner,"",place,
                        PortableLinkKind.InventoryLot,food,PortableMassBasis.FoodPounds,item.SourceMass,null));
                } else {
                    // Grouped equipment retains an explicit count and aggregate mass. Its profile
                    // is deliberately distinct from a single item; no split/consumption producer
                    // is admitted by this composition increment.
                    string profile=item.Count>1?"campfire.bundle."+item.Profile:item.Profile;
                    if(item.Count>1)Lot(item.Id+".stock",item.Owner,"item",new RuleQuantity(item.Count),location,NutritionKind.None,cached?InventoryAccess.Ground:InventoryAccess.Stowed);
                    RuleQuantity? pounds=null,volume=null;
                    if(item.Profile=="adventuring-gear.backpack"){pounds=new RuleQuantity(30);volume=new RuleQuantity(1);}
                    if(item.Profile=="adventuring-gear.pouch"){pounds=new RuleQuantity(6);volume=new RuleQuantity(1,5);}
                    portable.Add(new PortableEquipmentRecord(item.Id,profile,item.Owner,item.Owner,"",place,
                        PortableLinkKind.None,"",PortableMassBasis.Fixed,item.SourceMass,item.Mass,
                        capacityPounds:pounds,capacityCubicFeet:volume,wearable:worn||item.Profile=="adventuring-gear.backpack"));
                }
            }
            foreach(var actor in Party) {
                int count=actor==Soldier?9:10;string id=actor+".coins";
                Lot(id,actor,"coin-gp",new RuleQuantity(count),ground,NutritionKind.None,InventoryAccess.Ground);
                portable.Add(new PortableEquipmentRecord(id+".portable","campfire.bundle.coin-gp",actor,actor,"",PortablePlacement.Ground,
                    PortableLinkKind.None,"",PortableMassBasis.Fixed,new RuleQuantity(count,50),new RuleQuantity(count,50)));
            }
            // Fresh issue, not an inferred consumable refill. The kit keeps its constant three-pound mass.
            Lot(Cleric+".healer-kit.charges",Cleric,"healer-kit-charge",new RuleQuantity(10),Cleric,NutritionKind.None,InventoryAccess.Ready);
            allocations.Add(new CampfireInitialAllocation(Cleric+".healer-kit.allocation",Cleric,"KitCharges","adventuring-gear.healer-s-kit",new RuleQuantity(10),"charge","input-0"));
            s.Work=new WorkLedger(lots);s.InventoryLots=inventory.ToArray();s.PortableEquipment=portable.ToArray();
            s.Vessels=vessels.ToArray();s.VesselContents=contents.ToArray();
            var enemySource=Sources.Single(x=>x.Id=="deep-dwarf");
            s.Creatures=Enemies.Select(actor=>new CreatureActorRecord(actor,"deep-dwarf",enemySource.Revision,enemySource.Path,enemySource.Sha256,
                new[]{12,14,13,12,12,11},13,68,40,true,new[]{"Humanoid"},LivingRecipientQualification.Living,
                Array.Empty<string>(),Array.Empty<string>(),Array.Empty<string>())).ToArray();
            s.CampfireGenesis=new CampfireGenesisRecord(Sources,Builds,s.Creatures,allocations);
            s.Characters=Builds.Select(b=>new ActorCharacterRecord(b.ActorId,b.ProfileId,b.Levels.Last().AbilitiesAfter,
                b.Levels.Select(l=>new CharacterLevelFact(l.ClassName,l.BaseHp)))).ToArray();
            s.CharacterHitDice=Builds.SelectMany(b=>b.Levels.Select(l=>new CharacterHitDieRecord(b.ActorId,l.Ordinal,l.ClassName,
                l.ClassName=="Paladin"||l.ClassName=="Soldier"?10:8,false))).ToArray();
            s.CharacterFeatureGrants=Builds.SelectMany(b=>b.Levels.SelectMany(l=>l.SelectedGrantIds.Select(id=>new CharacterFeatureGrantRecord(
                    b.ActorId,id,l.ClassName,l.ClassLevel,"",0,CharacterFeatureGrantOrigin.SourceBuildSelection))
                .Concat(l.AutomaticGrantIds.Select(id=>new CharacterFeatureGrantRecord(b.ActorId,id,l.ClassName,l.ClassLevel,"",0,CharacterFeatureGrantOrigin.SourceBuildAutomatic))))).ToArray();
            s.SkillTraining=Builds.SelectMany(b=>b.TrainingIds.Where(x=>x.StartsWith("skill.",StringComparison.Ordinal))
                .Select(x=>new SkillTrainingRecord(b.ActorId,x.Substring(6),1))).ToArray();
            s.Lives=Party.Concat(Enemies).Select(actor=>{
                int hp=actor==Paladin||actor==Soldier?40:Party.Contains(actor)?35:68;
                var held=issued.Where(x=>x.Owner==actor&&(x.Placement=="HeldOneHand"||x.Placement=="HeldTwoHands"||x.Profile=="armor-and-shields.shield"&&x.Placement=="Worn")).Select(x=>x.Id);
                if(actor==Soldier)held=held.Concat(new[]{SoldierWeaponId});
                return new ActorLifeRecord(actor,hp,hp,0,Array.Empty<int>(),false,false,Party.Contains(actor),0,0,null,0,false,held);
            }).ToArray();
            s.RepeatingCrossbows=new[]{weapon};
            s.AmmunitionLots=new[]{ammunition};
            s.RangedCombatants=Party.Select(actor=>new RangedCombatantRecord(actor,
                s.Characters.Single(x=>x.ActorId==actor).Abilities[1],2,actor==Soldier||actor==Paladin,
                actor==Soldier?"campfire.soldier.martial-training":actor==Paladin?"campfire.paladin.martial-training":"")).ToArray();
            s.CharacterFeatureRuntime=new[]{new CharacterFeatureRuntimeRecord(Soldier,-1)};
            s.ResonancePools=new[]{InitialRp(Paladin,4),InitialRp(Cleric,9),InitialRp(Thief,3)};
            s.CampfireResources=new[]{
                new CampfireResourcePoolRecord(Paladin,"paladin.lay-on-hands",20,20,Paladin+".initial-lay-on-hands",20),
                new CampfireResourcePoolRecord(Cleric,"cleric.conviction",5,5,Cleric+".initial-conviction",5)}.Concat(InitialUses).ToArray();
        }
        private static ResonancePoolRecord InitialRp(string actor,int amount)=>new ResonancePoolRecord(actor,amount,amount,
            new ResonanceFundingRecord(actor+".initial-rp",actor,"campfire.source-genesis.v1",amount,0));
    }
}
#endif

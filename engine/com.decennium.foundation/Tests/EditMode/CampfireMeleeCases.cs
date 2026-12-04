#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static Command CampMeleeAttack(Simulation simulation,string actor,string target,string weapon="",CharacterAbility ability=CharacterAbility.Strength,int hands=1,
            AttackKnockoutMode knockout=AttackKnockoutMode.OrdinaryOutcome)
        {
            var s=simulation.Capture();bool creature=s.Creatures.Any(x=>x.ActorId==actor);
            return new Command("camp.melee."+(s.Revision+1),actor,s.Revision,creature?CommandKind.AttackCreatureFeature:CommandKind.AttackMeleeWeapon,target,
                combat:creature?new CombatRequest(s.Encounter.CurrentTurnId,featureId:"deep-dwarf.heavy-blow",knockout:knockout)
                    :new CombatRequest(s.Encounter.CurrentTurnId,weapon,weaponAbility:ability,weaponGripHands:hands,knockout:knockout));
        }
        private static Command CampMeleeHandle(Simulation simulation,string actor,string item,HandlingKind handling)
        {
            var s=simulation.Capture();return new Command("camp.handle."+(s.Revision+1),actor,s.Revision,CommandKind.HandleMeleeWeapon,item,
                inventory:new InventoryRequest(new RuleQuantity(1),handling:handling));
        }
        private static void AddCampfireMeleeCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_melee_actual_javelin_keeps_melee_properties_and_training",()=>{
                var simulation=World(CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(18)));
                string paladin=CampfireSourceRosterContent.Paladin;CampSourceBegin(simulation);SourceClassStance(simulation);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                CampSourceCommit(simulation,CampMeleeHandle(simulation,paladin,paladin+".longsword.1",HandlingKind.Stow));
                CampSourceCommit(simulation,CampMeleeHandle(simulation,paladin,paladin+".javelin.1",HandlingKind.Retrieve));
                SourceClassAdvance(simulation,paladin,true);
                var unlawful=CampMeleeAttack(simulation,paladin,CampfireSourceScenario.Enemies[5],paladin+".javelin.1",CharacterAbility.Dexterity);
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),unlawful,"SourceMeleeWeaponPropertyMismatch");
                var lawful=CampMeleeAttack(simulation,paladin,CampfireSourceScenario.Enemies[5],paladin+".javelin.1");
                CampSourceCommit(simulation,lawful);var attack=simulation.Capture().MeleeAttacks.Single();var source=attack.Damage.Provenance.Source;
                Require(attack.Attack.Hit&&source.BaseAttackModifier==4&&source.ProficiencyModifier==2&&source.BaseDamageModifier==4
                    &&source.DamageType=="piercing"&&source.ReachFeet==5&&attack.Damage.Provenance.Groups.Single().DieSides==6,
                    "Actual javelin melee invented finesse, range or different source dice/training.");
            });
            cases.Add("campfire_melee_heavy_blow_uses_active_stance_separately_from_printed_base",()=>{
                var simulation=World(CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(20)));
                string enemy=CampfireSourceScenario.Enemies[5],paladin=CampfireSourceRosterContent.Paladin;
                CampSourceBegin(simulation);
                while(simulation.Capture().Encounter.CurrentActor!=enemy){SourceClassStance(simulation);CampSourceCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn));}
                CampSourceCommit(simulation,Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                CampSourceCommit(simulation,CampMeleeAttack(simulation,enemy,paladin));
                var heavy=simulation.Capture().MeleeAttacks.Single();var source=heavy.Damage.Provenance.Source;
                Require(heavy.Attack.Critical&&source.BaseAttackModifier==5&&source.ProficiencyModifier==0&&source.BaseDamageModifier==2
                    &&source.OtherDamageModifier==2&&heavy.Damage.Dice.Count==2
                    &&heavy.Damage.Provenance.RawDamage==heavy.Damage.Dice.Sum()+4&&!simulation.Capture().Presses.Any(x=>x.ActorId==enemy),
                    "Aggressive Heavy Blow changed printed base, doubled a flat modifier or invented Press.");
                SourceClassAdvance(simulation,paladin);
                CampSourceCommit(simulation,CampMeleeAttack(simulation,paladin,enemy,paladin+".longsword.1"));
                Require(simulation.Capture().MeleeAttacks.Last().Attack.ArmorClass==11,"The same active enemy Aggressive stance omitted its AC penalty.");
            });
            cases.Add("campfire_melee_ten_actual_attackers_and_five_complete_execution_paths",()=>{
                var policy=CampfireSourceScenario.CreateMeleePolicy(1);var simulation=World(policy);var commands=new List<Command>();
                var initial=Bytes(simulation);var codec=new SnapshotCodec();
                Action<Command> record=command=>{
                    var frozen=Bytes(simulation);var authority=CampSourceAuthority(command.Actor);
                    var query=simulation.QueryCommand(authority,command);
                    var assessment=simulation.AssessCommandFactsV1(authority,command,simulation.Capture().Revision);
                    Require(query.Supported&&query.Admissible&&assessment.Admissible&&frozen.SequenceEqual(Bytes(simulation)),
                        "Actual source route read failed or mutated state for "+command.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
                    CampSourceCommit(simulation,command);commands.Add(command);
                };
                Action stance=()=>record(Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Guarded));
                Action end=()=>record(Tac(simulation,CommandKind.EndRegularTurn));
                Action<int,int> move=(x,y)=>record(Tac(simulation,CommandKind.TacticalStep,x:x,y:y));
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric,
                    soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
                var enemies=CampfireSourceScenario.Enemies;
                record(new Command("camp.melee.begin",paladin,0,CommandKind.BeginFixedEncounter));
                stance();move(1,1);record(CampMeleeAttack(simulation,paladin,enemies[5],paladin+".longsword.1"));end();
                stance();record(CampMeleeHandle(simulation,cleric,cleric+".mace.1",HandlingKind.Retrieve));
                move(0,1);move(0,2);move(1,2);record(CampMeleeAttack(simulation,cleric,enemies[5],cleric+".mace.1"));end();
                stance();record(CampMeleeHandle(simulation,soldier,CampfireSourceRosterContent.SoldierWeaponId,HandlingKind.Drop));
                record(CampMeleeHandle(simulation,soldier,soldier+".dagger.1",HandlingKind.Retrieve));
                int checkpointCount=commands.Count;var checkpoint=Bytes(simulation);end();
                stance();move(3,1);record(CampMeleeAttack(simulation,thief,enemies[1],thief+".shortsword.1",CharacterAbility.Dexterity));end();
                stance();move(4,1);record(CampMeleeAttack(simulation,enemies[0],thief));end();
                stance();record(CampMeleeAttack(simulation,enemies[1],thief));end();
                stance();move(2,4);move(1,3);record(CampMeleeAttack(simulation,enemies[2],cleric));end();
                stance();move(4,2);record(CampMeleeAttack(simulation,enemies[3],thief));end();
                stance();record(CampMeleeAttack(simulation,enemies[4],cleric));end();
                stance();record(CampMeleeAttack(simulation,enemies[5],paladin));end();
                stance();end();stance();end();stance();move(3,0);
                record(CampMeleeAttack(simulation,soldier,enemies[0],soldier+".dagger.1",CharacterAbility.Dexterity));
                var final=simulation.Capture();var expected=Bytes(simulation);
                Require(final.MeleeAttacks.Length==10&&final.MeleeAttacks.Select(x=>x.AttackerId).Distinct().Count()==10
                    &&final.MeleeAttacks.All(x=>x.Damage.Provenance!=null),"Actual ten-actor route substituted a source or skipped an attacker.");
                foreach(var attack in final.MeleeAttacks.Where(x=>enemies.Contains(x.AttackerId))) {
                    var source=attack.Damage.Provenance.Source;
                    Require(source.FeatureId=="deep-dwarf.heavy-blow"&&source.BaseAttackModifier==5&&source.ProficiencyModifier==0
                        &&source.BaseDamageModifier==2&&source.GripHands==2&&source.DamageType=="bludgeoning"
                        &&source.PhysicalWeaponId==attack.AttackerId+".warhammer"
                        &&(!attack.Attack.Hit||attack.Damage.Provenance.Groups.Single().DieSides==10),"Heavy Blow lost its printed source or actual unique hammer.");
                }
                Require(!final.Presses.Any(x=>enemies.Contains(x.ActorId)),"Heavy Blow invented a Press entitlement.");
                for(int mode=0;mode<5;mode++) {
                    var path=mode==0?World(CampfireSourceScenario.CreateMeleePolicy(1))
                        :new Simulation(CampfireSourceScenario.CreateMeleePolicy(1),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var command in commands.Skip(mode==2?checkpointCount:0)) {
                        CampSourceCommit(path,command);
                        if(mode==3) {
                            var frozen=Bytes(path);
                            Require(path.Execute(CampSourceAuthority(command.Actor),command).Outcome==Outcome.Duplicate&&frozen.SequenceEqual(Bytes(path)),
                                "Exact route retry changed source melee, handling, life, clock or RNG.");
                        }
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreateMeleePolicy(1),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Source melee complete path "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-melee-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-melee-five-paths.txt"),new[]{
                    "Fresh; restored genesis; restored paid Soldier handling; exact retry after every command; restore after every command.",
                    "Commands="+commands.Count+"; actual distinct attackers=10; final bytes="+expected.Length+"; all five paths match.",
                    "This is a connected melee/handling qualification route, not a full fight or Unity acceptance."});
            });
            cases.Add("campfire_melee_versioned_genesis_and_accepted_roster_save",()=>{
                var policy=CampfireSourceScenario.CreateMeleePolicy();var simulation=World(policy);var s=simulation.Capture();
                Require(CampfireMeleeProfile.IsSelected(s)&&s.MeleeWeaponReadiness.Length==s.CampfireGenesis.Allocations.Count(x=>x.Kind=="PhysicalItem"
                    &&CampfireMeleeProfile.IsOrdinaryMeleeProfile(x.ProfileId)),"New melee profile did not retain every actual issued melee readiness.");
                var bytes=Bytes(simulation);var codec=new SnapshotCodec();
                Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"New melee genesis restore changed bytes.");
                var old=World(CampfireSourceScenario.CreatePolicy());var oldBytes=Bytes(old);
                Require(oldBytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreatePolicy(),codec.Decode(oldBytes),ExecutionProfile.Laboratory)))
                    &&old.Capture().MeleeWeaponReadiness.Length==0,"Accepted source roster profile changed or acquired melee state.");
                CampSourceBegin(simulation);CampSourceStance(simulation);
                var before=Bytes(simulation);var unknown=new Command("camp.unsupported",CampfireSourceScenario.Party[0],simulation.Capture().Revision,CommandKind.AttackClub,
                    CampfireSourceScenario.Enemies[0],combat:new CombatRequest(simulation.Capture().Encounter.CurrentTurnId,"fake.club"));
                Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),unknown).Outcome==Outcome.Rejected&&before.SequenceEqual(Bytes(simulation)),"Melee profile accepted a substituted Club.");
            });
        }
    }
}
#endif

#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void SourceClassStance(Simulation simulation)
        {
            var s=simulation.Capture();
            if(!s.Stances.Any(x=>x.ActorId==s.Encounter.CurrentActor&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
                CampSourceCommit(simulation,Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Guarded));
        }
        private static void SourceClassAdvance(Simulation simulation,string actor,bool next=false)
        {
            int guard=0;
            while(next||simulation.Capture().Encounter.CurrentActor!=actor) {
                SourceClassStance(simulation);CampSourceCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn));
                next=false;Require(++guard<=10,"Source class route exceeded one actual roster cycle.");
            }
            SourceClassStance(simulation);
        }
        private static Command SourceClassAttack(Simulation simulation,string target,string profile=null,
            CharacterAbility ability=CharacterAbility.Strength,bool opportunity=false,string moveId="")
        {
            var s=simulation.Capture();string actor=opportunity?CampfireSourceRosterContent.Paladin:s.Encounter.CurrentActor;
            bool creature=s.Creatures.Any(x=>x.ActorId==actor);
            string weapon=creature?"":s.PortableEquipment.Single(x=>x.OwnerId==actor&&x.ProfileId==profile).Id;
            var request=new CombatRequest(s.Encounter.CurrentTurnId,weapon,
                choice:opportunity,pressInstruction:PressHitInstruction.KeepExisting,
                featureId:creature?"deep-dwarf.heavy-blow":"",weaponAbility:creature?(CharacterAbility?)null:ability,
                weaponGripHands:creature?0:1);
            return new Command("source.class.attack."+(s.Revision+1),actor,s.Revision,
                opportunity?CommandKind.RespondOpportunityAttack:creature?CommandKind.AttackCreatureFeature:CommandKind.AttackMeleeWeapon,
                opportunity?moveId:target,combat:request);
        }
        private static uint SourceClassRepeatedHitSeed(int dieSides,int count,int maximumDie)
        {
            for(uint seed=1;seed<1000000;seed++) {
                uint state=seed;bool fits=true;
                for(int i=0;i<count;i++) {
                    var attack=PlaytestDice.RollD20(state);
                    if(attack.Natural<15||attack.Natural==20){fits=false;break;}
                    var damage=DiceStream.Draw(attack.NextRandomState,dieSides);
                    if(damage.Value+1>maximumDie){fits=false;break;}
                    state=damage.NextState;
                }
                if(fits)return seed;
            }
            throw new InvalidOperationException("No bounded ordinary-hit sequence for the native class route.");
        }
        private static void SourceClassClericThreat(Simulation simulation)
        {
            SourceClassAdvance(simulation,CampfireSourceRosterContent.Cleric);
            string mace=simulation.Capture().PortableEquipment.Single(x=>x.OwnerId==CampfireSourceRosterContent.Cleric
                &&x.ProfileId=="simple-melee-weapons.mace").Id;
            CampSourceCommit(simulation,CampMeleeHandle(simulation,CampfireSourceRosterContent.Cleric,mace,HandlingKind.Retrieve));
            CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
            SourceClassAdvance(simulation,CampfireSourceRosterContent.Thief);
            CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:3,y:1));
        }

        private static void AddSourceMeleeClassCases(Dictionary<string,Action> cases,string directory)
        {
            var codec=new SnapshotCodec();
            cases.Add("campfire_melee_thief_uses_actual_ally_threat_and_source_sneak_dice",()=> {
                foreach(int natural in new[]{18,20}) {
                    var policy=CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(natural));var simulation=World(policy);
                    CampSourceBegin(simulation);SourceClassClericThreat(simulation);
                    var command=SourceClassAttack(simulation,CampfireSourceScenario.Enemies[5],"martial-melee-weapons.shortsword",CharacterAbility.Dexterity);
                    var before=Bytes(simulation);var restored=new Simulation(policy,codec.Decode(before),ExecutionProfile.Laboratory);
                    CampSourceCommit(simulation,command);CampSourceCommit(restored,command);
                    var attack=simulation.Capture().MeleeAttacks.Single();var provenance=attack.Damage.Provenance;
                    var sneak=provenance.Groups.Single(x=>x.SourceId=="thief.engine.sneak-attack");
                    Require(attack.Attack.Hit&&attack.Attack.Critical==(natural==20)&&sneak.DieSides==6&&sneak.BaseDiceCount==2
                        &&sneak.RolledDice.Count==(natural==20?4:2)&&provenance.IgnoredFlatReduction==1
                        &&provenance.AppliedFeatureIds.Contains("thief.base.sneak-attack")
                        &&Bytes(simulation).SequenceEqual(Bytes(restored)),
                        "Actual source Thief lost its selected Sneak upgrade, critical dice, or deterministic restore.");
                    Require(simulation.Capture().MeleeAttacks.Count(x=>x.AttackerId==CampfireSourceRosterContent.Thief
                        &&x.TurnOrdinal==simulation.Capture().Encounter.TurnOrdinal
                        &&x.Damage.Provenance.Groups.Any(g=>g.SourceId=="thief.engine.sneak-attack"))==1,
                        "Actual own-turn Sneak hit did not retain its unique source dice evidence.");
                    var frozen=Bytes(simulation);
                    Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),command).Outcome==Outcome.Duplicate
                        &&frozen.SequenceEqual(Bytes(simulation)),"Exact source Sneak retry changed its allowance or dice.");
                }
            });
            cases.Add("campfire_melee_canceled_disadvantage_still_prevents_sneak",()=> {
                var simulation=World(CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(18)));
                CampSourceBegin(simulation);SourceClassClericThreat(simulation);
                SourceClassAdvance(simulation,CampfireSourceScenario.Enemies[5]);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.DropProne));
                SourceClassAdvance(simulation,CampfireSourceRosterContent.Thief);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.DropProne));
                CampSourceCommit(simulation,SourceClassAttack(simulation,CampfireSourceScenario.Enemies[5],
                    "martial-melee-weapons.shortsword",CharacterAbility.Dexterity));
                var attack=simulation.Capture().MeleeAttacks.Single();
                Require(attack.Attack.Hit&&attack.Attack.Second==0&&attack.Damage.Provenance.Groups.Count==1
                    &&attack.Damage.Provenance.IgnoredFlatReduction==0,
                    "Real attacker Prone plus adjacent target Prone canceled the raw-disadvantage Sneak veto.");
            });
            cases.Add("campfire_melee_shield_dr_follows_actual_movement_start_and_doff",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy(SourceClassRepeatedHitSeed(10,4,4));var simulation=World(policy);
                string soldier=CampfireSourceRosterContent.Soldier,enemy=CampfireSourceScenario.Enemies[1];
                Require(simulation.Capture().ShieldStationarity.Single().SourceBootstrap
                    &&simulation.Capture().ShieldStationarity.Single().LastRegularStart==-1,
                    "Source Soldier stationarity fabricated an already occurred start.");
                CampSourceBegin(simulation);SourceClassAdvance(simulation,CampfireSourceRosterContent.Thief);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:4,y:0));
                SourceClassAdvance(simulation,enemy);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:3,y:1));
                Action<int> strike=expectedReduction=> {
                    CampSourceCommit(simulation,SourceClassAttack(simulation,soldier));
                    var attack=simulation.Capture().MeleeAttacks.Last();
                    Require(attack.Attack.Hit&&attack.Damage.Total==attack.Damage.Provenance.RawDamage-expectedReduction,
                        "Shield Trained did not use actual stationary worn-shield state before defenses.");
                };
                strike(1);
                SourceClassAdvance(simulation,soldier);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:3,y:0));
                SourceClassAdvance(simulation,enemy);strike(0);
                SourceClassAdvance(simulation,soldier);
                Require(!simulation.Capture().ShieldStationarity.Single().MovedSinceRegularStart,
                    "Actual Soldier start failed to reset stationarity.");
                SourceClassAdvance(simulation,enemy);strike(1);
                SourceClassAdvance(simulation,soldier);
                string shield=simulation.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
                CampSourceCommit(simulation,Portable(simulation,CommandKind.DoffPortableShield,shield,actor:soldier));
                SourceClassAdvance(simulation,enemy);strike(0);
                var bytes=Bytes(simulation);
                Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                    "Source shield stationarity or doff state changed across strict restore.");
            });
            cases.Add("campfire_melee_aura_records_actual_source_owner_wound_save",()=> {
                foreach(bool self in new[]{true,false}) {
                    uint chosen=0;int natural=self?6:4;
                    for(uint seed=1;seed<1000000&&chosen==0;seed++) {
                        var attack=PlaytestDice.RollD20(seed);if(attack.Natural!=20)continue;
                        var first=DiceStream.Draw(attack.NextRandomState,10);var second=DiceStream.Draw(first.NextState,10);
                        int raw=first.Value+second.Value+4;
                        if(self?(raw<18||raw>21):raw<21)continue;
                        var wound=PlaytestDice.RollD20(second.NextState);if(wound.Natural==natural)chosen=seed;
                    }
                    Require(chosen!=0,"No bounded source Aura threshold seed.");
                    var policy=CampfireSourceScenario.CreateMeleePolicy(chosen);var simulation=World(policy);
                    string target=self?CampfireSourceRosterContent.Cleric:CampfireSourceRosterContent.Soldier;
                    CampSourceBegin(simulation);SourceClassAdvance(simulation,CampfireSourceScenario.Enemies[self?5:1]);
                    CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:self?1:3,y:1));
                    CampSourceCommit(simulation,SourceClassAttack(simulation,target));
                    var state=simulation.Capture();var save=state.SourceAuraSaves.Single();
                    Require(state.BishopEntry==null&&save.Qualification.OwnerId==CampfireSourceRosterContent.Cleric
                        &&save.Qualification.TargetId==target&&save.Qualification.AcquiredRevision==0
                        &&save.Qualification.SourceBindingId=="cleric"&&save.Qualification.Qualified&&save.Natural==natural
                        &&save.BaseModifier==(self?3:5)&&save.Modifier==(self?4:6)&&save.OutcomeChangedByAura&&save.Success,
                        "Actual conscious source Cleric Aura did not supply its event-time Wound contribution to "+target);
                    var bytes=Bytes(simulation);
                    Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                        "Source Aura evidence did not strictly restore.");
                }
            });
            cases.Add("campfire_melee_paladin_oath_entitlement_uses_next_actual_turn_after_oa",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy(SourceClassRepeatedHitSeed(8,2,5));var simulation=World(policy);
                string paladin=CampfireSourceRosterContent.Paladin,enemy=CampfireSourceScenario.Enemies[5];
                CampSourceBegin(simulation);SourceClassStance(simulation);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                CampSourceCommit(simulation,SourceClassAttack(simulation,enemy,"martial-melee-weapons.longsword"));
                Require(SourceMeleeClassRules.OathEntitlementAvailable(simulation.Capture(),paladin),
                    "Successful direct Paladin melee hit did not retain the source entitlement.");
                SourceClassAdvance(simulation,paladin,true);
                Require(SourceMeleeClassRules.OathEntitlementAvailable(simulation.Capture(),paladin),
                    "Oath entitlement ended before the end of the Paladin's next actual turn.");
                SourceClassAdvance(simulation,CampfireSourceRosterContent.Cleric);
                Require(!SourceMeleeClassRules.OathEntitlementAvailable(simulation.Capture(),paladin),
                    "Oath entitlement outlived the end of the Paladin's next turn.");
                SourceClassAdvance(simulation,enemy);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:3,y:3));
                var pending=TestOnlyClubAttackPolicy.PendingMove(simulation.Capture());
                Require(pending!=null&&pending.Reactors[pending.ResponseIndex]==paladin,"Departure did not offer the actual Paladin OA.");
                var pendingBytes=Bytes(simulation);
                var restored=new Simulation(policy,codec.Decode(pendingBytes),ExecutionProfile.Laboratory);
                var response=SourceClassAttack(simulation,enemy,"martial-melee-weapons.longsword",opportunity:true,moveId:pending.Id);
                CampSourceCommit(simulation,response);CampSourceCommit(restored,response);
                var after=simulation.Capture();var oa=after.MeleeAttacks.Last();
                var expected=Bytes(simulation);
                Require(expected.SequenceEqual(Bytes(restored))
                    &&simulation.Execute(CampfireSourceScenario.PlayerAuthority(),response).Outcome==Outcome.Duplicate
                    &&expected.SequenceEqual(Bytes(simulation)),
                    "Actual pending opportunity response changed across restore or spent another Reaction on exact retry.");
                Require(oa.Opportunity&&oa.Attack.Hit&&oa.Damage.Provenance.AppliedFeatureIds.Contains("paladin.engine.oath-melee-entitlement")
                    &&SourceMeleeClassRules.OathEntitlementExpiresAt(after,paladin)==after.WorldSchedule.Start(21),
                    "OA entitlement used the triggering enemy's next turn instead of the Paladin's next actual turn.");
            });
            cases.Add("campfire_melee_source_level_four_command_step_is_an_explicit_optional_offer",()=> {
                var simulation=World(CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(18)));
                string soldier=CampfireSourceRosterContent.Soldier,cleric=CampfireSourceRosterContent.Cleric;
                CampSourceBegin(simulation);SourceClassAdvance(simulation,soldier);
                Action<string,HandlingKind> handle=(item,kind)=> {
                    var s=simulation.Capture();
                    CampSourceCommit(simulation,new Command("source.class.handle."+(s.Revision+1),soldier,s.Revision,CommandKind.HandleMeleeWeapon,item,
                        inventory:new InventoryRequest(new RuleQuantity(1),handling:kind)));
                };
                handle(CampfireSourceRosterContent.SoldierWeaponId,HandlingKind.Drop);
                string dagger=simulation.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="simple-melee-weapons.dagger").Id;
                handle(dagger,HandlingKind.Retrieve);
                SourceClassAdvance(simulation,soldier,true);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                var attack=SourceClassAttack(simulation,CampfireSourceScenario.Enemies[5],"simple-melee-weapons.dagger",CharacterAbility.Dexterity);
                CampSourceCommit(simulation,attack);
                Require(simulation.Capture().CommandStepOffers.Length==0,"Source Action invented a forced Command Step offer.");
                CampSourceCommit(simulation,Tac(simulation,CommandKind.DropProne));
                var current=simulation.Capture();
                CampSourceCommit(simulation,new Command("source.class.step.offer",soldier,current.Revision,CommandKind.OfferCommandStep,cleric,
                    combat:new CombatRequest(current.Encounter.CurrentTurnId,attack.Id)));
                current=simulation.Capture();var offer=current.CommandStepOffers.Single();var frozen=Bytes(simulation);
                Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),Tac(simulation,CommandKind.EndRegularTurn)).Outcome==Outcome.Rejected
                    &&frozen.SequenceEqual(Bytes(simulation)),"Actual pending explicit Command Step failed to gate turn ending.");
                CampSourceCommit(simulation,new Command("source.class.step.decline",cleric,current.Revision,CommandKind.RespondCommandStep,offer.Id,
                    combat:new CombatRequest(current.Encounter.CurrentTurnId,choice:false)));
                Require(simulation.Capture().CommandStepOffers.Single().Status==CommandStepOfferStatus.Declined,
                    "Source-selected level-four Command Step could not be explicitly declined.");
            });
        }
    }
}
#endif

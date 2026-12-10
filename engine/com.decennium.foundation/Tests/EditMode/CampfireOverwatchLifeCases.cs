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
        private static uint CampOwLifeSeed(bool melee)
        {
            for(uint seed=1;seed<1000000;seed++){
                uint random=seed;int dealt=0;bool valid=true;
                for(int shot=0;shot<4;shot++){
                    var attack=PlaytestDice.RollD20(random);if(attack.Natural<15){valid=false;break;}
                    random=attack.NextRandomState;int damage=5;
                    for(int die=0;die<(attack.Natural==20?2:1);die++){var draw=DiceStream.Draw(random,12);damage+=draw.Value+1;random=draw.NextState;}
                    dealt+=damage;if(dealt>=68){valid=false;break;}
                }
                if(!valid)continue;
                var final=PlaytestDice.RollD20(random);if(final.Natural<15)continue;random=final.NextRandomState;int last=melee?4:5;
                for(int die=0;die<(final.Natural==20?2:1);die++){var draw=DiceStream.Draw(random,8);last+=draw.Value+1;random=draw.NextState;}
                if(dealt+last>=68&&PlaytestDice.RollD20(random).Natural+1>=Math.Max(10,last/2))return seed;
            }throw new InvalidOperationException("No bounded genuine four-Sniper/terminal-hit input.");
        }
        private static Simulation CampOwDamagedTarget(uint seed,bool paladin)
        {
            string owner=CampfireSourceRosterContent.Soldier,target=CampfireSourceScenario.Enemies[paladin?5:0];
            var s=CampOwLoaded(seed,afterDoff:v=>{
                if(paladin){CampHealingAdvance(v,CampfireSourceRosterContent.Paladin,beneficiarySelection:CampOwBeneficiaries());
                    CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:1,y:1));}
            });
            for(int shot=0;shot<4;shot++){
                CampHealingAdvance(s,owner,true,beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(s,CampSourceRanged(s,CommandKind.SniperShot,target));
                Require(s.Capture().RangedAttacks.Last().Attack.Hit&&s.Capture().Lives.Single(x=>x.ActorId==target).Hp>0
                    &&s.Capture().SourceAuraSaves.Length==0,"Genuine injury route diverged before its final Wound threshold.");
            }
            CampHealingAdvance(s,owner,true,beneficiarySelection:CampOwBeneficiaries());CampOwCommit(s,CampOwDesignation(s));return s;
        }
        private static void AddCampfireOverwatchLifeCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_overwatch_actual_wound_cause_and_pending_continuation",()=>{
                uint seed=CampOwLifeSeed(false);var s=CampOwDamagedTarget(seed,false);CampOwTrigger(s,0,3,3);
                var before=Bytes(s);var restored=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),new SnapshotCodec().Decode(before),ExecutionProfile.Laboratory);
                var response=OverwatchResponse(s,true);CampOwCommit(s,response);CampOwCommit(restored,response);
                var state=s.Capture();var attack=state.RangedAttacks.Last();var save=state.SourceAuraSaves.Single(x=>x.Consumer==AuraSaveConsumer.Wound);
                Require(state.Lives.Single(x=>x.ActorId==attack.TargetId).Hp==0&&save.CauseId==attack.Id&&save.CauseId!=response.Id
                    &&save.Qualification.OwnerId==CampfireSourceRosterContent.Cleric&&!save.Qualification.Allied&&save.AuraContribution==0
                    &&save.BaseModifier==1&&save.Success&&save.Natural==attack.Damage.WoundNatural
                    &&state.RepeatingCrossbows.Single().LoadedBoltLots.Count==0&&state.AmmunitionLots.Single().AvailableQuantity==25
                    &&state.MeleeAttacks.Length==0&&Bytes(s).SequenceEqual(Bytes(restored)),
                    "Actual terminal ranged Overwatch lost its attack-ID Wound/Aura cause, ordinary life handling or finite fifth bolt.");
                if(s.Capture().OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending))CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Snare));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-genuine-ranged-wound.ddsave"),s.Capture());
                uint koSeed=CampOwLifeSeed(true);var ko=CampOwDamagedTarget(koSeed,true);string target=CampfireSourceScenario.Enemies[5],paladin=CampfireSourceRosterContent.Paladin;
                CampHealingAdvance(ko,target,beneficiarySelection:CampOwBeneficiaries());var original=ko.Capture();
                CampOwCommit(ko,Tac(ko,CommandKind.TacticalStep,x:3,y:3));var move=TestOnlyClubAttackPolicy.PendingMove(ko.Capture());
                Require(move!=null&&move.Reactors[move.ResponseIndex]==paladin&&ko.Capture().OverwatchOffers.Length==0,
                    "Actual predeparture Paladin OA was skipped or movement Overwatch fired before departure.");
                var c=new Command("camp.ow.predeparture.ko",paladin,ko.Capture().Revision,CommandKind.RespondOpportunityAttack,move.Id,
                    combat:new CombatRequest(ko.Capture().Encounter.CurrentTurnId,paladin+".longsword.1",choice:true,
                        knockout:AttackKnockoutMode.AskIfEligible,pressInstruction:PressHitInstruction.KeepExisting,
                        weaponAbility:CharacterAbility.Strength,weaponGripHands:1));
                CampOwCommit(ko,c);var pending=ko.Capture().MeleeAttacks.Single(x=>x.Pending);var pendingBytes=Bytes(ko);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-predeparture-pending-ko.ddsave"),ko.Capture());
                var recovered=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(koSeed),new SnapshotCodec().Decode(pendingBytes),ExecutionProfile.Laboratory);
                var answer=CampfireKnockoutChoice(ko,paladin,pending.Id,true,"camp.ow.predeparture.ko.answer");
                CampOwCommit(ko,answer);CampOwCommit(recovered,answer);var ended=ko.Capture();var interrupted=ended.TacticalMoves.Single(x=>x.Id==move.Id);
                Require(interrupted.Status==TacticalMoveStatus.Interrupted&&interrupted.CostPaid==0&&ended.OverwatchOffers.Length==0
                    &&ended.Actors.Single(x=>x.Id==target).X==2&&ended.Actors.Single(x=>x.Id==target).Y==2
                    &&ended.Lives.Single(x=>x.ActorId==target).Hp==0&&ended.Lives.Single(x=>x.ActorId==target).Stable
                    &&ended.WorldIntervals.Single(x=>x.ActorId==target).MovementSpent==original.WorldIntervals.Single(x=>x.ActorId==target).MovementSpent
                    &&ended.RepeatingCrossbows.Single().LoadedBoltLots.Count==1&&Bytes(ko).SequenceEqual(Bytes(recovered)),
                    "Genuine predeparture KO lost strict continuation, paid movement despite prevention, or fired an unearned Overwatch occurrence.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-prevented-departure.ddsave"),ended);
            });
            cases.Add("campfire_overwatch_reaction_priority_and_real_dagger_conflict",()=>{
                var s=CampOwLoaded(SeedForNatural(18),afterDoff:v=>{
                    CampHealingAdvance(v,CampfireSourceRosterContent.Paladin,beneficiarySelection:CampOwBeneficiaries());CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:1,y:1));
                });
                CampOwCommit(s,CampOwDesignation(s));CampHealingAdvance(s,CampfireSourceScenario.Enemies[5],beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));var move=TestOnlyClubAttackPolicy.PendingMove(s.Capture());
                Require(move!=null&&move.Reactors[move.ResponseIndex]==CampfireSourceRosterContent.Paladin&&s.Capture().OverwatchOffers.Length==0,
                    "Movement Overwatch displaced an actual earlier Paladin OA.");
                var checkpoint=Bytes(s);var restored=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(SeedForNatural(18)),new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory);
                CampOwDeclineOas(s);CampOwDeclineOas(restored);Require(Bytes(s).SequenceEqual(Bytes(restored)),"Declined actual OA diverged on pending-movement restore.");
                CampOwCommit(s,OverwatchResponse(s,true));CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Snare));
                Require(s.Capture().WorldIntervals.Single(x=>x.ActorId==CampfireSourceRosterContent.Paladin).ReactionAvailable
                    &&!s.Capture().WorldIntervals.Single(x=>x.ActorId==CampfireSourceRosterContent.Soldier).ReactionAvailable,
                    "Declined other-PC OA spent its Reaction or failed to pay the actual Soldier Reaction.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-after-real-paladin-oa.ddsave"),s.Capture());
                string soldier=CampfireSourceRosterContent.Soldier;var dagger=CampOwLoaded(SeedForNatural(18));
                CampHealingAdvance(dagger,soldier,true,beneficiarySelection:CampOwBeneficiaries());CampOwCommit(dagger,Tac(dagger,CommandKind.TacticalStep,x:3,y:1));
                CampOwCommit(dagger,CampMeleeHandle(dagger,soldier,CampfireSourceRosterContent.SoldierWeaponId,HandlingKind.Drop));
                string knife=dagger.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="simple-melee-weapons.dagger").Id;
                CampOwCommit(dagger,CampMeleeHandle(dagger,soldier,knife,HandlingKind.Retrieve));
                CampHealingAdvance(dagger,soldier,true,beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(dagger,CampMeleeHandle(dagger,soldier,CampfireSourceRosterContent.SoldierWeaponId,HandlingKind.Pickup));
                CampOwCommit(dagger,CampOwDesignation(dagger));CampHealingAdvance(dagger,CampfireSourceScenario.Enemies[1],beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(dagger,Tac(dagger,CommandKind.TacticalStep,x:3,y:3));var departure=TestOnlyClubAttackPolicy.PendingMove(dagger.Capture());
                Require(departure!=null&&departure.Reactors[departure.ResponseIndex]==soldier,"Actual held Soldier dagger did not create the departure OA.");
                var oa=new Command("camp.ow.dagger.oa",soldier,dagger.Capture().Revision,CommandKind.RespondOpportunityAttack,departure.Id,
                    combat:new CombatRequest(dagger.Capture().Encounter.CurrentTurnId,knife,choice:true,pressInstruction:PressHitInstruction.KeepExisting,
                        weaponAbility:CharacterAbility.Dexterity,weaponGripHands:1));CampOwCommit(dagger,oa);var final=dagger.Capture();
                Require(final.MeleeAttacks.Single().Opportunity&&final.MeleeAttacks.Single().WeaponId==knife
                    &&!final.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable&&!final.TacticalActors.Single(x=>x.ActorId==soldier).ReactionAvailable
                    &&final.RepeatingCrossbows.Single().GripHands==1&&final.RepeatingCrossbows.Single().LoadedBoltLots.Count==5
                    &&final.MeleeWeaponReadiness.Single(x=>x.ItemId==knife).GripHands==1
                    &&final.OverwatchOffers.Length==1&&final.OverwatchOffers.Single().Status==OverwatchOfferStatus.Invalidated
                    &&final.OverwatchOffers.Single().AttackId==""&&final.RangedAttacks.Length==0,
                    "Real dagger OA invented unarmed readiness, failed shared Reaction payment or fired a two-hand crossbow while both hands were occupied.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-real-dagger-reaction-conflict.ddsave"),final);
                File.WriteAllText(Path.Combine(directory,"campfire-overwatch-reaction-limit.txt"),
                    "Actual Soldier dagger OA spends the shared Reaction; the actual dagger plus one-hand crossbow also leaves no supporting hand. The movement occurrence is retained as Invalidated. Both predicates prohibit firing. This route does not isolate the first diagnostic or create a second paid reaction without legitimate refresh.\n");
            });
        }
    }
}
#endif

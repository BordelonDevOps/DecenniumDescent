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
        private static uint CampTechConsumerSeed()
        {
            // Select RNG input only. Damage, positions, turns and effects are earned by commands.
            for(uint seed=1;seed<1000000;seed++){
                var covering=PlaytestDice.RollD20(seed);if(covering.Natural<15||covering.Natural==20)continue;
                var cd=DiceStream.Draw(covering.NextRandomState,10);var heavy=PlaytestDice.RollD20(cd.NextState);
                if(heavy.Natural<18||heavy.Natural==20)continue;var hd=DiceStream.Draw(heavy.NextRandomState,10);
                var oa=PlaytestDice.RollD20(hd.NextState);if(oa.Natural!=1)continue;
                var warning=PlaytestDice.RollD20(oa.NextRandomState);if(warning.Natural<15||warning.Natural==20)continue;
                var wd=DiceStream.Draw(warning.NextRandomState,10);if(PlaytestDice.RollD20(wd.NextState).Natural==1)return seed;
            }throw new InvalidOperationException("No bounded technique/Heavy Blow/OA/Warning consumer seed.");
        }
        private static void CampTechReplay(uint seed,byte[] initial,List<Command> commands,int checkpointCount,byte[] checkpoint,byte[] expected,string directory)
        {
            var codec=new SnapshotCodec();
            for(int mode=0;mode<5;mode++){
                var s=mode==0?World(CampfireSourceScenario.CreateTechniquesPolicy(seed)):
                    new Simulation(CampfireSourceScenario.CreateTechniquesPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                    var authority=CampPoisonAuthority(c);var result=s.Execute(authority,c);
                    Require(result.Outcome==Outcome.Committed,"Technique complete mode "+mode+" rejected "+c.Kind+": "+result.Code);
                    if(mode==3){var before=Bytes(s);Require(s.Execute(authority,c).Outcome==Outcome.Duplicate&&before.SequenceEqual(Bytes(s)),"Technique retry repeated a consequence.");}
                    if(mode==4)s=new Simulation(CampfireSourceScenario.CreateTechniquesPolicy(seed),codec.Decode(Bytes(s)),ExecutionProfile.Laboratory);
                }
                Require(expected.SequenceEqual(Bytes(s)),"Complete source technique mode "+mode+" diverged.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-path-"+mode+".ddsave"),s.Capture());
            }
            File.WriteAllLines(Path.Combine(directory,"campfire-techniques-five-paths.txt"),new[]{
                "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                "Fresh; restored genesis; restored actual pending OA with active Covering/recharge; exact retry each command; restore each command.",
                "Real preparation/handling/reload; two actual enemy subjects; nonqualifying Soldier victim; declined then missed qualifying Cleric OA; actual Prone melee advantage cancels Warning; real expiry/recharge continuation."});
        }
        private static void AddCampfireTechniquesContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_techniques_two_enemies_native_consumers_and_five_paths",()=>{
                uint seed=CampTechConsumerSeed();var initial=Bytes(World(CampfireSourceScenario.CreateTechniquesPolicy(seed)));var commands=new List<Command>();
                string soldier=CampfireSourceRosterContent.Soldier,cleric=CampfireSourceRosterContent.Cleric,thief=CampfireSourceRosterContent.Thief;
                string covered=CampfireSourceScenario.Enemies[5],warned=CampfireSourceScenario.Enemies[0];
                var s=CampTechLoaded(seed,commands,afterDoff:v=>{
                    CampTechAdvance(v,cleric,commands:commands);CampTechCommit(v,Tac(v,CommandKind.TacticalStep,x:0,y:1),commands);
                });
                CampTechCommit(s,CampSourceRanged(s,CommandKind.CoveringFire,covered),commands);var effect=s.Capture().SoldierTacticalEffects.Single();
                CampTechAdvance(s,thief,commands:commands);CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:0),commands);
                CampTechAdvance(s,covered,commands:commands);CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1),commands);
                CampTechCommit(s,CampMeleeAttack(s,covered,soldier),commands);var nonqualifying=s.Capture().MeleeAttacks.Last();
                Require(nonqualifying.Attack.Modifier==5&&s.Capture().SoldierTacticalEffects.Single().Status==SoldierTacticalEffectStatus.Active
                    &&s.Capture().TacticalAttackAudits.Single(x=>x.AttackId==nonqualifying.Id).ConsumedEffectIds.Length==0,
                    "Covering Fire penalized/consumed against its applying Soldier.");
                CampTechAdvance(s,cleric,commands:commands);CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:2),commands);
                CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:3),commands);var pending=TestOnlyClubAttackPolicy.PendingMove(s.Capture());
                Require(pending!=null&&pending.Reactors.SequenceEqual(new[]{covered}),"Real Cleric departure failed to capture the marked enemy OA.");
                var checkpoint=Bytes(s);int checkpointCount=commands.Count;
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-pending-covered-oa.ddsave"),s.Capture());
                // A genuine declined offer preserves the rider and Reaction. Return to its threat, then depart again.
                CampTechCommit(s,Tac(s,CommandKind.RespondOpportunityAttack,pending.Id,actor:covered,choice:false),commands);
                Require(s.Capture().SoldierTacticalEffects.Single().Status==SoldierTacticalEffectStatus.Active
                    &&s.Capture().WorldIntervals.Single(x=>x.ActorId==covered).ReactionAvailable,"Declined OA consumed Covering or Reaction.");
                CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:2),commands);CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:3),commands);
                pending=TestOnlyClubAttackPolicy.PendingMove(s.Capture());Require(pending!=null,"Actual second departure did not offer OA.");
                var oa=new Command("camp.tech.covered-oa",covered,s.Capture().Revision,CommandKind.RespondOpportunityAttack,pending.Id,
                    combat:new CombatRequest(s.Capture().Encounter.CurrentTurnId,choice:true,pressInstruction:PressHitInstruction.KeepExisting,featureId:"deep-dwarf.heavy-blow"));
                CampTechCommit(s,oa,commands);var consumed=s.Capture().MeleeAttacks.Last();
                Require(consumed.Opportunity&&consumed.TargetId==cleric&&consumed.Attack.Modifier==3&&consumed.Attack.Selected==1&&!consumed.Attack.Hit
                    &&s.Capture().SoldierTacticalEffects.Single().Status==SoldierTacticalEffectStatus.Consumed
                    &&s.Capture().SoldierTacticalEffects.Single().ResolutionId==consumed.Id
                    &&s.Capture().TacticalAttackAudits.Single(x=>x.AttackId==consumed.Id).ConsumedEffectIds.SequenceEqual(new[]{effect.Id}),
                    "Actual missed Heavy Blow OA lost Covering's -2 or attack-time consumption/audit.");
                CampTechAdvance(s,soldier,commands:commands);CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:0),commands);
                CampTechCommit(s,CampSourceRanged(s,CommandKind.WarningShot,warned),commands);
                var warning=s.Capture().SoldierTacticalEffects.Last();Require(warning.Kind==SoldierTacticalEffectKind.WarningShot,"Second real enemy was not hit by Warning.");
                CampTechAdvance(s,thief,commands:commands);CampTechCommit(s,Tac(s,CommandKind.DropProne),commands);
                CampTechAdvance(s,warned,commands:commands);CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:1),commands);
                var cancelInput=s.Capture();var attackerCell=cancelInput.Actors.Single(x=>x.Id==warned);var targetCell=cancelInput.Actors.Single(x=>x.Id==thief);
                Require(attackerCell.X==4&&attackerCell.Y==1&&targetCell.X==4&&targetCell.Y==0
                    &&TestOnlyClubAttackPolicy.ConditionsFor(cancelInput,thief).View().Has(ConditionKind.Prone)
                    &&cancelInput.SoldierTacticalEffects.Single(x=>x.Id==warning.Id).Status==SoldierTacticalEffectStatus.Active,
                    "Cancellation input lacked actual adjacent Prone recipient or active Warning.");
                var raw=PlaytestConditions.Attack(TestOnlyClubAttackPolicy.ConditionsFor(cancelInput,warned).View().Clauses,
                    TestOnlyClubAttackPolicy.ConditionsFor(cancelInput,thief).View().Clauses,distanceFeet:5,otherDisadvantage:true);
                Require(raw.AdvantagePresent&&raw.DisadvantagePresent,"Owning condition projection did not retain both cancellation sources.");
                CampTechCommit(s,CampMeleeAttack(s,warned,thief),commands);var canceled=s.Capture().MeleeAttacks.Last();
                Require(canceled.Attack.Selected==1&&canceled.Attack.Second==0&&!canceled.Attack.Hit
                    &&s.Capture().SoldierTacticalEffects.Single(x=>x.Id==warning.Id).Status==SoldierTacticalEffectStatus.Consumed
                    &&s.Capture().TacticalAttackAudits.Single(x=>x.AttackId==canceled.Id).ConsumedEffectIds.SequenceEqual(new[]{warning.Id}),
                    "Actual adjacent Prone advantage did not cancel Warning, or the canceled/missed roll failed to consume it.");
                CampTechAdvance(s,soldier,commands:commands);CampTechAdvance(s,soldier,true,commands);
                var end=s.Capture();Require(end.RangedAttacks.Select(x=>x.TargetId).Distinct().Count()==2
                    &&end.RepeatingCrossbows.Single().LoadedBoltLots.Count==3&&end.AmmunitionLots.Single().AvailableQuantity==25
                    &&end.CharacterFeatureRuntime.Single(x=>x.ActorId==soldier).WarningShotRechargeRemaining==0
                    &&end.CharacterFeatureRuntime.Single(x=>x.ActorId==soldier).CoveringFireRechargeRemaining==0,
                    "Connected consumers changed finite ammunition or separate elapsed recharge.");
                CampTechReplay(seed,initial,commands,checkpointCount,checkpoint,Bytes(s),directory);
            });
            cases.Add("campfire_techniques_live_overwatch_guard_and_actual_ranged_wound",()=>{
                uint seed=SeedForNatural(18);string soldier=CampfireSourceRosterContent.Soldier,paladin=CampfireSourceRosterContent.Paladin;
                string target=CampfireSourceScenario.Enemies[5];var s=CampTechLoaded(seed,afterDoff:v=>{
                    CampTechAdvance(v,paladin);CampTechCommit(v,Tac(v,CommandKind.TacticalStep,x:1,y:1));});
                CampTechCommit(s,CampSourceRanged(s,CommandKind.CoveringFire,target));CampTechCommit(s,CampOwDesignation(s));
                CampTechAdvance(s,target);var effect=s.Capture().SoldierTacticalEffects.Single();
                CampHealingReject(s,CampfireSourceScenario.EnemyAuthority(),CampMeleeAttack(s,target,paladin));
                Require(s.Capture().SoldierTacticalEffects.Single().Status==SoldierTacticalEffectStatus.Active,"Rejected live-OW attack consumed Covering.");
                CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));CampOwDeclineOas(s);CampTechCommit(s,OverwatchResponse(s,false));
                CampTechCommit(s,Tac(s,CommandKind.TacticalStep,x:2,y:2));CampTechCommit(s,CampMeleeAttack(s,target,paladin));
                var attack=s.Capture().MeleeAttacks.Last();Require(attack.Attack.Modifier==3
                    &&s.Capture().SoldierTacticalEffects.Single().ResolutionId==attack.Id&&s.Capture().OverwatchIntervals.Any(x=>x.ShotStatus==OverwatchShotStatus.Forfeited),
                    "Real OW decline did not permit the lawful consuming attack, or live guard was bypassed.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-after-real-overwatch-decline.ddsave"),s.Capture());
                uint lifeSeed=CampTechWoundSeed();var wound=CampTechLoaded(lifeSeed);string victim=CampfireSourceScenario.Enemies[0];
                for(int i=0;i<4;i++){
                    if(i>0)CampTechAdvance(wound,soldier,true);CampTechCommit(wound,CampSourceRanged(wound,CommandKind.SniperShot,victim));
                    Require(wound.Capture().RangedAttacks.Last().Attack.Hit&&wound.Capture().Lives.Single(x=>x.ActorId==victim).Hp>0&&wound.Capture().SourceAuraSaves.Length==0,
                        "Genuine four-Sniper injury route diverged before technique Wound.");
                }
                CampTechAdvance(wound,soldier,true);CampTechCommit(wound,CampSourceRanged(wound,CommandKind.CoveringFire,victim));
                var v=wound.Capture();var terminal=v.RangedAttacks.Last();var save=v.SourceAuraSaves.Single(x=>x.Consumer==AuraSaveConsumer.Wound);
                Require(v.Lives.Single(x=>x.ActorId==victim).Hp==0&&save.CauseId==terminal.Id&&save.Natural==terminal.Damage.WoundNatural
                    &&save.BaseModifier==1&&save.AuraContribution==0&&!save.Qualification.Allied
                    &&v.SoldierTacticalEffects.Single().OriginAttackId==terminal.Id&&v.RepeatingCrossbows.Single().LoadedBoltLots.Count==0,
                    "Terminal source technique lost actual attack-ID Wound/Aura, hit rider at0HP, or finite fifth projectile.");
                var bytes=Bytes(wound);Require(bytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateTechniquesPolicy(lifeSeed),new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory))),"Technique Wound save did not strictly restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-genuine-ranged-wound.ddsave"),v);
            });
        }
        private static uint CampTechWoundSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                uint random=seed;int dealt=0;bool valid=true;
                for(int shot=0;shot<4;shot++){
                    var attack=PlaytestDice.RollD20(random);if(attack.Natural<15){valid=false;break;}random=attack.NextRandomState;int damage=5;
                    for(int d=0;d<(attack.Natural==20?2:1);d++){var draw=DiceStream.Draw(random,12);damage+=draw.Value+1;random=draw.NextState;}
                    dealt+=damage;if(dealt>=68){valid=false;break;}
                }
                if(!valid)continue;var last=PlaytestDice.RollD20(random);if(last.Natural<15)continue;random=last.NextRandomState;int final=5;
                for(int d=0;d<(last.Natural==20?2:1);d++){var draw=DiceStream.Draw(random,10);final+=draw.Value+1;random=draw.NextState;}
                if(dealt+final>=68&&PlaytestDice.RollD20(random).Natural+1>=Math.Max(10,final/2))return seed;
            }throw new InvalidOperationException("No bounded genuine terminal Covering Fire Wound seed.");
        }
    }
}
#endif

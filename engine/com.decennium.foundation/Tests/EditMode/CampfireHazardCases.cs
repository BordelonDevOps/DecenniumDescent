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
        private static void CampFireCommit(Simulation s,Command c,List<Command> commands=null)
        {
            var before=Bytes(s);var authority=CampSourceAuthority(c.Actor);
            var query=s.QueryCommand(authority,c);var assessment=s.AssessCommandFactsV1(authority,c,s.Capture().Revision);
            Require(query.Supported&&query.Admissible&&assessment.Admissible&&before.SequenceEqual(Bytes(s)),
                "Campfire read rejected or mutated "+c.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
            var result=s.Execute(authority,c);Require(result.Outcome==Outcome.Committed,"Campfire "+c.Kind+" rejected: "+result.Code);
            commands?.Add(c);
        }
        private static void CampFireAdvance(Simulation s,string actor,bool next=false,List<Command> commands=null)
            =>CampHealingAdvance(s,actor,next,commands,Array.Empty<string>());
        private static Simulation CampFireBegin(uint seed=1,List<Command> commands=null)
        {
            var s=World(CampfireSourceScenario.CreateHazardPolicy(seed));CampHealingBegin(s,commands,Array.Empty<string>());return s;
        }
        private static void CampFireDeclineOas(Simulation s)
        {
            while(TestOnlyClubAttackPolicy.PendingMove(s.Capture())!=null){
                var move=TestOnlyClubAttackPolicy.PendingMove(s.Capture());
                CampFireCommit(s,Tac(s,CommandKind.RespondOpportunityAttack,move.Id,actor:move.Reactors[move.ResponseIndex],choice:false));
            }
        }
        private static void CampFireCheckOrdinary(SourceCampfireHazardOccurrence occurrence,uint before,long hp)
        {
            var draw=DiceStream.Draw(before,4);int damage=draw.Value+1;
            Require(occurrence.RandomBefore==before&&occurrence.Damage.Dice.Count==1&&occurrence.Damage.Dice[0]==damage
                &&occurrence.Defense.DamageType=="fire"&&occurrence.Defense.Raw==damage&&occurrence.Defense.Effective==damage
                &&!occurrence.Defense.SuccessfulSaveHalf&&occurrence.Damage.Total==damage
                &&occurrence.Damage.FinalRandom==draw.NextState&&occurrence.Damage.EffectsWords==0
                &&occurrence.Before.Hp==hp&&occurrence.After.Hp==hp-damage&&!occurrence.After.Dead,
                "Genuine fire lost its single d4, actual typed defense, life payment or RNG boundary.");
        }
        private static uint CampFirePushSeed()
        {
            // Select an input that works with either actual adjacent-threat disadvantage
            // or a single die; this does not create advantage or alter native rolls.
            for(uint seed=1;seed<1000000;seed++){
                bool matches=true;
                foreach(int disadvantage in new[]{0,1}){
                    var attack=PlaytestDice.RollD20(seed,disadvantageSources:disadvantage);
                    if(attack.Natural<15||attack.Natural==20){matches=false;break;}
                    var damage=DiceStream.Draw(attack.NextRandomState,8);var save=PlaytestDice.RollD20(damage.NextState);
                    if(save.Natural+1>=13){matches=false;break;}
                }
                if(matches)return seed;
            }
            throw new InvalidOperationException("No bounded genuine fire Push input.");
        }
        private static void AddCampfireHazardCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_hazard_entry_same_turn_start_and_five_paths",()=>{
                const uint seed=7;string target=CampfireSourceScenario.Enemies[0];var policy=CampfireSourceScenario.CreateHazardPolicy(seed);
                var s=World(policy);var initial=Bytes(s);var commands=new List<Command>();var codec=new SnapshotCodec();
                CampHealingBegin(s,commands,Array.Empty<string>());CampFireAdvance(s,target,commands:commands);
                Require(s.Capture().WireSchemaVersion==131&&s.Capture().SourceHazard.Occurrences.Count==0,"Fire was fabricated at genesis or before contact.");
                var entry=Tac(s,CommandKind.TacticalStep,x:3,y:3);var before=s.Capture();
                CampFireCommit(s,entry,commands);var first=s.Capture().SourceHazard.Occurrences.Single();
                CampFireCheckOrdinary(first,before.RandomState,68);
                Require(first.Trigger==SourceCampfireHazardTrigger.Movement&&first.ActorId==target
                    &&first.TurnOrdinal==before.Encounter.TurnOrdinal&&first.CauseId==s.Capture().TacticalMoves.Last().Id,
                    "Fire entry did not retain actual completed movement and current turn identity.");
                var checkpoint=Bytes(s);int checkpointCount=commands.Count;uint afterEntry=s.Capture().RandomState;
                Require(s.Execute(CampSourceAuthority(target),entry).Outcome==Outcome.Duplicate&&checkpoint.SequenceEqual(Bytes(s)),"Retry repeated fire damage.");
                CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:2),commands);
                CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3),commands);
                Require(s.Capture().SourceHazard.Occurrences.Count==1&&s.Capture().RandomState==afterEntry
                    &&s.Capture().Lives.Single(x=>x.ActorId==target).Hp==first.After.Hp,"Same-turn reentry rerolled or repaid fire.");
                CampFireAdvance(s,target,true,commands);var last=s.Capture().SourceHazard.Occurrences.Last();
                CampFireCheckOrdinary(last,afterEntry,first.After.Hp);
                Require(s.Capture().SourceHazard.Occurrences.Count==2&&last.Trigger==SourceCampfireHazardTrigger.RegularStart
                    &&last.TurnOrdinal==first.TurnOrdinal+10&&last.CauseId==s.Capture().Encounter.CurrentTurnId
                    &&s.Capture().RandomState==last.Damage.FinalRandom,"Fire did not recur at the actual next owner Start.");
                var expected=Bytes(s);
                for(int mode=0;mode<5;mode++){
                    var path=mode==0?World(CampfireSourceScenario.CreateHazardPolicy(seed)):
                        new Simulation(CampfireSourceScenario.CreateHazardPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                        var authority=CampSourceAuthority(c.Actor);var result=path.Execute(authority,c);
                        Require(result.Outcome==Outcome.Committed,"Fire complete path "+mode+" rejected "+c.Kind+": "+result.Code);
                        if(mode==3){var bytes=Bytes(path);Require(path.Execute(authority,c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),"Exact retry repeated fire.");}
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreateHazardPolicy(seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Complete fire path "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-hazard-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-hazard-five-paths.txt"),new[]{"Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                    "GENUINE: fresh, restored genesis, restored actual fire contact, exact retries, restore each command. Entry, exit, same-turn reentry, next-ownerStart; no forced HP or RNG state."});
                // The accepted predecessor retains its own nonhazard behavior.
                var old=World(CampfireSourceScenario.CreateRepositionPolicy(seed));CampHealingBegin(old,beneficiaries:Array.Empty<string>());
                CampFireAdvance(old,target);CampFireCommit(old,Tac(old,CommandKind.TacticalStep,x:3,y:3));
                Require(old.Capture().WireSchemaVersion==128&&old.Capture().SourceHazard==null&&old.Capture().RandomState==seed
                    &&old.Capture().Lives.Single(x=>x.ActorId==target).Hp==68,"Source131 silently changed the accepted128 profile.");
            });
            cases.Add("campfire_hazard_pending_opportunity_precedes_actual_arrival",()=>{
                const uint seed=11;var s=CampFireBegin(seed);string paladin=CampfireSourceRosterContent.Paladin,target=CampfireSourceScenario.Enemies[0];
                CampFireAdvance(s,CampfireSourceRosterContent.Cleric);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:1));
                CampFireAdvance(s,CampfireSourceRosterContent.Soldier);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1));
                CampFireAdvance(s,CampfireSourceRosterContent.Thief);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:0));
                CampFireAdvance(s,paladin);foreach(var cell in new[]{new[]{1,0},new[]{2,0},new[]{3,0},new[]{4,1}})
                    CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:cell[0],y:cell[1]));
                CampFireAdvance(s,target);uint random=s.Capture().RandomState;
                CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));var pending=TestOnlyClubAttackPolicy.PendingMove(s.Capture());
                Require(pending!=null&&pending.Reactors[pending.ResponseIndex]==paladin
                    &&s.Capture().Actors.Single(x=>x.Id==target).X==4&&s.Capture().Actors.Single(x=>x.Id==target).Y==2
                    &&s.Capture().SourceHazard.Occurrences.Count==0&&s.Capture().RandomState==random
                    &&s.Capture().Lives.Single(x=>x.ActorId==target).Hp==68,"Fire occurred before the genuine opportunity response and physical arrival.");
                var bytes=Bytes(s);var restored=new Simulation(CampfireSourceScenario.CreateHazardPolicy(seed),new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory);
                var decline=Tac(s,CommandKind.RespondOpportunityAttack,pending.Id,actor:paladin,choice:false);
                CampFireCommit(s,decline);CampFireCommit(restored,decline);var occurrence=s.Capture().SourceHazard.Occurrences.Single();
                CampFireCheckOrdinary(occurrence,random,68);
                Require(occurrence.CauseId==pending.Id&&occurrence.Trigger==SourceCampfireHazardTrigger.Movement
                    &&TestOnlyClubAttackPolicy.PendingMove(s.Capture())==null&&Bytes(s).SequenceEqual(Bytes(restored)),"Restored OA decline lost actual arrival/fire settlement.");
                var final=Bytes(s);Require(s.Execute(CampSourceAuthority(paladin),decline).Outcome==Outcome.Duplicate&&final.SequenceEqual(Bytes(s)),"Response retry repeated fire.");
                File.WriteAllBytes(Path.Combine(directory,"campfire-hazard-pending-opportunity.ddsave"),bytes);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-hazard-after-opportunity.ddsave"),s.Capture());
            });
            cases.Add("campfire_hazard_actual_overwatch_push_enters_fire",()=>{
                uint seed=CampFirePushSeed();var s=CampFireBegin(seed);string soldier=CampfireSourceRosterContent.Soldier,target=CampfireSourceScenario.Enemies[0];
                CampFireAdvance(s,soldier);string shield=s.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
                CampFireCommit(s,Portable(s,CommandKind.DoffPortableShield,shield,actor:soldier));
                CampFireCommit(s,Portable(s,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier));
                CampFireAdvance(s,CampfireSourceRosterContent.Thief);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:0));
                CampFireAdvance(s,CampfireSourceScenario.Enemies[1]);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:1));CampFireDeclineOas(s);
                CampFireAdvance(s,soldier);CampFireCommit(s,CampSourceRanged(s,CommandKind.ReloadRepeatingCrossbow,amount:5));
                CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:0));CampFireCommit(s,CampOwDesignation(s));
                CampFireAdvance(s,target);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:2));CampFireDeclineOas(s);
                CampFireCommit(s,OverwatchResponse(s,true));
                Require(s.Capture().SourceHazard.Occurrences.Count==0&&s.Capture().OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending),
                    "Actual shot did not reach its rider choice before any fire contact.");
                var bytes=Bytes(s);var restored=new Simulation(CampfireSourceScenario.CreateHazardPolicy(seed),new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory);
                long hp=s.Capture().Lives.Single(x=>x.ActorId==target).Hp;var choice=OverwatchRiderCommand(s,OverwatchRider.Push);
                CampFireCommit(s,choice);CampFireCommit(restored,choice);var push=s.Capture().OverwatchRiderChoices.Single();var fire=s.Capture().SourceHazard.Occurrences.Single();
                CampFireCheckOrdinary(fire,push.RandomAfter,hp);
                Require(!push.SaveSucceeded&&push.MovedFeet==5&&push.FromX==3&&push.FromY==2&&push.ToX==3&&push.ToY==3
                    &&fire.Trigger==SourceCampfireHazardTrigger.ForcedMovement&&fire.CauseId==push.Id&&fire.ActorId==target
                    &&s.Capture().RandomState==fire.Damage.FinalRandom&&Bytes(s).SequenceEqual(Bytes(restored)),
                    "Actual failed Push did not settle its save before fire or retain the forced movement identity.");
                var final=Bytes(s);Require(s.Execute(CampSourceAuthority(soldier),choice).Outcome==Outcome.Duplicate&&final.SequenceEqual(Bytes(s)),"Push retry repeated fire.");
                File.WriteAllBytes(Path.Combine(directory,"campfire-hazard-pending-push.ddsave"),bytes);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-hazard-after-push.ddsave"),s.Capture());
            });
            cases.Add("campfire_hazard_detached_living_zero_dead_and_omitted_history_controls",()=>{
                const uint seed=19;string target=CampfireSourceScenario.Enemies[0];var s=CampFireBegin(seed);
                CampFireAdvance(s,target);CampFireCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));var actual=Bytes(s);
                // Explicitly detached mechanism inputs, NOT earned life history or supported saves.
                // Only the private integration hook is invoked; no production bypass is added.
                var method=typeof(TestOnlySharedWorldPolicy).Assembly.GetType("Decennium.Foundation.Laboratory.SourceCampfireHazardRules")
                    ?.GetMethod("Apply",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                Require(method!=null,"Selected native fire mechanism was unavailable for its labeled control.");
                foreach(bool dead in new[]{false,true}){
                    var control=s.Capture();control.SourceHazard=control.SourceHazard.WithOccurrences(Array.Empty<SourceCampfireHazardOccurrence>());
                    control.Lives=control.Lives.Select(x=>x.ActorId==target?new ActorLifeRecord(x.ActorId,x.MaximumHp,0,0,x.LinkedInjuries,
                        !dead,dead,x.UsesDeathSaves,0,0,dead?(RuleTime?)null:new RuleTime(3600),x.LastDeathTurn,true,Array.Empty<string>()):x).ToArray();
                    uint random=control.RandomState;
                    method.Invoke(null,new object[]{control,target,SourceCampfireHazardTrigger.RegularStart,control.Encounter.CurrentTurnId});
                    if(dead)Require(control.SourceHazard.Occurrences.Count==0&&control.RandomState==random,"Dead body consumed fire/RNG in a detached mechanism input.");
                    else {
                        var fire=control.SourceHazard.Occurrences.Single();
                        Require(fire.Before.Hp==0&&!fire.Before.Dead&&fire.After.Hp==0&&fire.After.Dead
                            &&fire.RandomBefore==random&&control.RandomState==fire.Damage.FinalRandom&&fire.Defense.Effective>0,
                            "Living zero-HP body was ignored instead of taking ordinary fire through native life settlement.");
                    }
                    Require(actual.SequenceEqual(Bytes(s)),"Detached life control mutated the real campaign.");
                }
                var omitted=s.Capture();omitted.SourceHazard=omitted.SourceHazard.WithOccurrences(Array.Empty<SourceCampfireHazardOccurrence>());
                bool rejected=false;
                try{new Simulation(CampfireSourceScenario.CreateHazardPolicy(seed),new SnapshotCodec().Decode(new SnapshotCodec().Encode(omitted)),ExecutionProfile.Laboratory);}
                catch(ArgumentException){rejected=true;}
                catch(InvalidOperationException){rejected=true;}
                Require(rejected&&actual.SequenceEqual(Bytes(s)),"Strict restore accepted removed actual fire history or changed original bytes.");
                File.WriteAllText(Path.Combine(directory,"campfire-hazard-control-scope.txt"),
                    "DETACHED MECHANISM ONLY: living zero-HP Stable creature and dead creature fire guards; no claim those histories were earned or saved. Actual initial contact supplies genuine unchanged original bytes. Removed-occurrence input must fail strict native restoration.\n");
            });
        }
    }
}
#endif

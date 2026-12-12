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
        private static void CampDivineFivePaths(uint seed,byte[] initial,List<Command> commands,int checkpointCount,byte[] checkpoint,byte[] expected,string directory,string name)
        {
            var codec=new SnapshotCodec();
            for(int mode=0;mode<5;mode++){
                var s=mode==0?World(CampfireSourceScenario.CreateDivineSmitePolicy(seed)):
                    new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                foreach(var command in commands.Skip(mode==2?checkpointCount:0)){
                    var authority=CampSourceAuthority(command.Actor);var result=s.Execute(authority,command);
                    Require(result.Outcome==Outcome.Committed,"Divine Smite complete mode "+mode+" rejected "+command.Kind+": "+result.Code);
                    if(mode==3){var bytes=Bytes(s);Require(s.Execute(authority,command).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(s)),"Complete path retry repeated payment, healing, attack or RNG.");}
                    if(mode==4)s=new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(seed),codec.Decode(Bytes(s)),ExecutionProfile.Laboratory);
                }
                Require(expected.SequenceEqual(Bytes(s)),"Divine Smite complete mode "+mode+" diverged.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-divine-smite-"+name+"-path-"+mode+".ddsave"),s.Capture());
            }
            File.WriteAllLines(Path.Combine(directory,"campfire-divine-smite-"+name+"-five-paths.txt"),new[]{
                "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                "GENUINE: fresh, restored genesis, restored earned mixed-resource checkpoint, exact retry every command, restore every command. Real turn/stance/Mercy decisions; three Divine Smites and one Invocation exhaust actual Conviction5 without refills."});
        }
        private static void AddCampfireDivineSmiteContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_divine_smite_invocation_both_orders_shared_pool_and_five_paths",()=>{
                const uint seed=1;string cleric=CampfireSourceRosterContent.Cleric;var summaries=new List<string>();
                foreach(bool invocationFirst in new[]{false,true}){
                    var initial=Bytes(World(CampfireSourceScenario.CreateDivineSmitePolicy(seed)));var commands=new List<Command>();
                    var s=CampDivineAtCleric(seed,commands);var expectedBalances=invocationFirst?new[]{3,2,1,0}:new[]{4,2,1,0};
                    byte[] checkpoint=null;int checkpointCount=0;
                    for(int i=0;i<4;i++){
                        if(i>0)CampDivineAdvance(s,cleric,true,commands);
                        bool invocation=invocationFirst?i==0:i==1;
                        if(invocation)CampDivineCommit(s,CampInvocation(s,new[]{cleric}),commands);
                        else CampDivineCommit(s,CampDivine(s,CampfireSourceScenario.Enemies[i]),commands);
                        var current=s.Capture();
                        Require(CampDivineConviction(current)==expectedBalances[i],"Actual mixed Conviction chronology lost its intermediate balance.");
                        Require(CampfireDivineSmiteProfile.HasMagicalActivity(current,cleric,current.WorldSchedule.Id,current.Encounter.TurnOrdinal)==!invocation,
                            "Smite contribution predicate omitted its own use or falsely represented a different producer.");
                        if(i==1){checkpoint=Bytes(s);checkpointCount=commands.Count;}
                    }
                    var final=s.Capture();var invocationUse=final.SourceInvocation.Uses.Single();
                    Require(final.SourceDivineSmite.Uses.Count==3&&invocationUse.ConvictionBefore==(invocationFirst?5:4)
                        &&invocationUse.ConvictionAfter==(invocationFirst?3:2)&&final.ResonancePools.Single(x=>x.ActorId==cleric).Current==6
                        &&invocationUse.ActualVent==0&&final.SourceInvocation.Dissonance==0&&CampDivineConviction(final)==0,
                        "Actual mixed producers did not share finite Conviction, unchanged Smite RP and existing Invocation vent semantics.");
                    var chronological=final.SourceDivineSmite.Uses.Select(x=>new[]{x.Revision,(long)x.ConvictionBefore,x.ConvictionAfter})
                        .Concat(final.SourceInvocation.Uses.Select(x=>new[]{x.Revision,(long)x.ConvictionBefore,x.ConvictionAfter})).OrderBy(x=>x[0]).ToArray();
                    long balance=5;foreach(var debit in chronological){Require(debit[1]==balance,"Producer history lost actual previous shared balance.");balance=debit[2];}
                    Require(balance==0,"Chronological shared pool did not exhaust.");
                    CampDivineAdvance(s,cleric,true,commands);CampDivineReject(s,CampSourceAuthority(cleric),CampDivine(s));
                    Require(!s.Capture().WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent&&CampDivineConviction(s.Capture())==0,
                        "Next real turn refilled Conviction or paid a refused exhausted action.");
                    Require(s.Capture().SourceDivineSmite.Activities.Count==3&&s.Capture().SourceDivineSmite.Activities.Select(x=>x.CommandId)
                        .SequenceEqual(final.SourceDivineSmite.Activities.Select(x=>x.CommandId))&&s.Capture().SourceInvocation.Dissonance==0,
                        "Actual Cleric Ends erased or duplicated paid Smite activity or changed its zero-current Dissonance.");
                    // The actual source Invocation recharge continues independently of Smite.
                    var recharge=s.Capture().AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==BishopProfile.Invocation);
                    Require(recharge.Remaining==0,"Actual three owner starts did not finish Invocation recharge independently.");
                    string name=invocationFirst?"invocation-first":"smite-first";
                    CampDivineFivePaths(seed,initial,commands,checkpointCount,checkpoint,Bytes(s),directory,name);
                    summaries.Add(name+": actual Conviction "+string.Join("->",new[]{5}.Concat(expectedBalances))+"; RP9->6; no refills, no positive Dissonance producer.");
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-divine-smite-shared-chronology.txt"),summaries);
            });
            cases.Add("campfire_divine_smite_actual_five_uses_exhaustion_and_no_recharge",()=>{
                uint seed=CampDivineSeed(1);var s=CampDivineAtCleric(seed);string cleric=CampfireSourceRosterContent.Cleric;
                for(int i=0;i<5;i++){
                    if(i>0)CampDivineAdvance(s,cleric,true);
                    CampDivineCommit(s,CampDivine(s,CampfireSourceScenario.Enemies[i]));
                    Require(CampDivineConviction(s.Capture())==4-i,"Actual finite Divine Smite stock was not spent once per committed use.");
                }
                Require(!s.Capture().SourceDivineSmite.Uses.First().Attack.Hit,"Exhaustion route lost its committed paid miss.");
                CampDivineAdvance(s,cleric,true);var before=Bytes(s);
                CampDivineReject(s,CampSourceAuthority(cleric),CampDivine(s));
                CampDivineReject(s,CampSourceAuthority(cleric),CampInvocation(s,new[]{cleric}));
                Require(before.SequenceEqual(Bytes(s))&&s.Capture().SourceDivineSmite.Uses.Count==5&&s.Capture().ResonancePools.Single(x=>x.ActorId==cleric).Current==9
                    &&!s.Capture().AbilityRecharges.Any(x=>x.ActorId==cleric&&x.AbilityId==CampfireDivineSmiteProfile.FeatureId),
                    "Exhaustion silently added recharge, RP cost, automatic recovery or another use.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-divine-smite-exhausted.ddsave"),s.Capture());
                File.WriteAllText(Path.Combine(directory,"campfire-divine-smite-activity-limit.txt"),
                    "All actual paid uses, including the miss, retain magical activity for their own turns. No positive Cleric Dissonance/Refrain producer or recovery/rest was fabricated; only accepted zero-current state is exercised.\n");
            });
            cases.Add("campfire_divine_smite_genuine_earned_zero_hp_wound_and_new_cause",()=>{
                uint seed=CampOwLifeSeed(true);var s=CampDivineAtCleric(seed);string soldier=CampfireSourceRosterContent.Soldier,cleric=CampfireSourceRosterContent.Cleric;
                string target=CampfireSourceScenario.Enemies[5];CampDivineAdvance(s,soldier);
                string shield=s.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
                CampDivineCommit(s,Portable(s,CommandKind.DoffPortableShield,shield,actor:soldier));
                CampDivineCommit(s,Portable(s,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier));
                CampDivineAdvance(s,soldier,true);CampDivineCommit(s,CampSourceRanged(s,CommandKind.ReloadRepeatingCrossbow,amount:5));
                for(int i=0;i<4;i++){
                    CampDivineAdvance(s,soldier,true);CampDivineCommit(s,CampSourceRanged(s,CommandKind.SniperShot,target));
                    Require(s.Capture().RangedAttacks.Last().Attack.Hit&&s.Capture().Lives.Single(x=>x.ActorId==target).Hp>0&&s.Capture().SourceAuraSaves.Length==0,
                        "Real preparatory Sniper hit did not leave the intended living, pre-Wound target.");
                }
                CampDivineAdvance(s,cleric);var before=s.Capture();var checkpoint=Bytes(s);var command=CampDivine(s,target);
                var restored=new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(seed),new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory);
                CampDivineCommit(s,command);CampDivineCommit(restored,command);var after=s.Capture();var use=after.SourceDivineSmite.Uses.Single();
                Require(use.Attack.Hit&&use.Damage!=null&&use.Before.Hp==11&&use.After.Hp==0&&use.After.Dead
                    &&use.Damage.NormalHpLost==11&&use.ActualHpLost==11&&use.Damage.Total==12&&use.Damage.WoundNatural!=0&&use.Damage.StableD4==0,
                    "Actual Divine Smite did not resolve earned terminal damage through ordinary native life/Wound without a knockout election.");
                var wound=after.SourceAuraSaves.Single();
                Require(wound.CauseId==use.AttackId&&wound.Qualification.TargetId==target&&wound.Consumer==AuraSaveConsumer.Wound
                    &&wound.Natural==use.Damage.WoundNatural&&wound.RandomAfter==use.Damage.FinalRandom&&after.RandomState==use.Damage.FinalRandom
                    &&after.MeleeAttacks.Length==0&&after.SourceSmite.Offers.Count==0&&after.SourceHazard.Occurrences.Count==0
                    &&after.Lives.Single(x=>x.ActorId==target).HeldItems.Count==0,
                    "New radiant Wound cause lost its owning save, exact RNG, ordinary death/equipment settlement or forged another attack family.");
                Require(Bytes(s).SequenceEqual(Bytes(restored)),"Genuine pre-Smite restore diverged at terminal settlement.");
                var final=Bytes(s);Require(s.Execute(CampSourceAuthority(cleric),command).Outcome==Outcome.Duplicate&&final.SequenceEqual(Bytes(s)),"Terminal attack retry repeated payment, damage or Wound.");
                Require(final.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(seed),new SnapshotCodec().Decode(final),ExecutionProfile.Laboratory))),"Terminal radiant history failed strict restore.");
                File.WriteAllBytes(Path.Combine(directory,"campfire-divine-smite-before-terminal.ddsave"),checkpoint);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-divine-smite-terminal.ddsave"),after);
            });
        }
    }
}
#endif

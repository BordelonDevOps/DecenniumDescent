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
        private static void AddCampfireBlessingActivityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_blessing_actual_paid_activity_and_passive_end_settlement",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var rows=new List<string>();
                foreach(string mode in new[]{"idle","lay-on-hands","declined-smite","paid-smite"}){
                    var s=CampBlessStart(CampBlessThenHitSeed());CampBlessCommit(s,CampBlessing(s));
                    var first=s.Capture().SourceBlessing.Uses.Single();
                    CampHealingAdvance(s,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());
                    Require(s.Capture().SourceBlessing.Strain.Dissonance==1&&s.Capture().SourceBlessing.Activities.Count==1,
                        "Actual magical turn decayed early or passive Mercy selection fabricated activity.");
                    string magicId="";
                    if(mode=="lay-on-hands"){
                        var lay=CampLayCommand(s,paladin,1);CampLayCommit(s,lay);magicId=lay.Id;
                        Require(s.Capture().SourceLayOnHands.Uses.Single().ActualGain==0
                            &&s.Capture().CampfireResources.Single(x=>x.ResourceId=="paladin.lay-on-hands").Current==19,
                            "Zero-recovery magical-activity route did not really pay the finite Lay on Hands pool.");
                    }else if(mode.EndsWith("smite",StringComparison.Ordinal)){
                        CampHealingCommit(s,CampMeleeHandle(s,paladin,paladin+".longsword.1",HandlingKind.Retrieve));
                        CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1));
                        CampSmiteCommit(s,CampMeleeAttack(s,paladin,CampfireSourceScenario.Enemies[5],paladin+".longsword.1"));
                        var election=CampSmiteElection(s,mode=="paid-smite"?1:0);CampSmiteCommit(s,election);
                        if(mode=="paid-smite")magicId=election.Id;
                        CampSmiteFinishAllocation(s,paladin);
                    }
                    bool magical=magicId!="";var beforeEnd=s.Capture();
                    Require(beforeEnd.SourceBlessing.Activities.Count==(magical?2:1)
                        &&(!magical||beforeEnd.SourceBlessing.Activities.Last().CommandId==magicId
                            &&beforeEnd.SourceBlessing.Activities.Last().Kind==CastingActivityKind.MagicalClassAbility),
                        "Paid class activity was missing or decline/allocation/passive Mercy was counted as another magical event.");
                    CampHealingAdvance(s,cleric,beneficiarySelection:CampSmiteBeneficiaries());var after=s.Capture();var end=after.SourceBlessing.TurnEnds.Last();
                    Require(end.Turn.LocalStart==10&&end.Before==1&&end.After==(magical?1:0)&&end.MagicalActivity==magical&&!end.Grounding
                        &&after.SourceBlessing.Strain.Dissonance==(magical?1:0)&&after.SourceBlessing.Strain.Refrain==0
                        &&after.SourceBlessing.Strain.LastCastRevision==first.Revision
                        &&after.ResonancePools.Single(x=>x.ActorId==paladin).Current==(mode=="paid-smite"?1:2),
                        "Real outgoing regular End misclassified paid/declined/passive activity, reset Refrain or invented an RP refill.");
                    var bytes=Bytes(s);Require(bytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateBlessingPolicy(CampBlessThenHitSeed()),
                        new SnapshotCodec().Decode(bytes),ExecutionProfile.Laboratory))),"Settled actual activity/End failed strict restoration.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-blessing-activity-"+mode+".ddsave"),after);
                    rows.Add(mode+": actual End1->"+end.After+"; magical="+end.MagicalActivity+"; retained activity count="+after.SourceBlessing.Activities.Count);
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-blessing-activity.txt"),rows.Concat(new[]{
                    "Actual paid zero-gain Lay on Hands and paid Smite prevent decay. Actual declined hit, passive Mercy selections and idle turn do not. No Grounding, refill, invented Action or new condition producer."}));
            });
        }
    }
}
#endif
